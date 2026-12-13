using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace IdleGacha.Core
{
    /// <summary>서버 호출 결과. ok 가 false 면 error 에 이유 (network, auth, server ...).</summary>
    public struct ServerResult
    {
        public bool ok;
        public string error;
        public string output; // 서버가 돌려준 JSON (Cloud Code 스크립트의 return 값)
    }

    /// <summary>
    /// Unity Gaming Services 연결 (로그인 + Cloud Code 스크립트 호출).
    ///
    /// 유니티 패키지를 따로 설치하지 않고 UGS 의 공개 REST 주소로 바로 요청해요.
    ///   · 로그인: 익명 로그인 (기기마다 계정 1개). 다음에 켜면 저장해 둔 세션 토큰으로 같은 계정에 다시 들어가요.
    ///   · 호출: Cloud Code 스크립트 이름 + 넘길 값(JSON) → 스크립트가 돌려준 값(JSON)
    /// 토큰은 1시간마다 만료돼서, 만료되기 전에 알아서 다시 받아요.
    /// 첫 실행 동의(<see cref="Consent"/>)를 받기 전에는 서버 계정을 만들지 않아요.
    /// 계정 탈퇴 중에는(<see cref="Close"/>) 탈퇴 말고 다른 서버 요청을 보내지 않아요 (지운 데이터가 다시 올라가지 않게).
    /// 앱을 지우면 세션 토큰도 지워져 새 계정이 돼요. 그래서 설정 > 계정 연동에서 구글·애플 계정을 붙여 두면
    /// 다른 기기(또는 다시 설치)에서 같은 계정으로 들어와 이어 할 수 있어요 (<see cref="AccountService"/>).
    /// </summary>
    public class UgsClient : MonoBehaviour
    {
        const string AuthBase = "https://player-auth.services.api.unity.com/v1/authentication/";
        const string CloudCodeBase = "https://cloud-code.services.api.unity.com/v1/projects/";
        const string SessionKey = "idlegacha_ugs_session_token";
        const int TimeoutSeconds = 10;

        BackendSettings settings;
        string idToken;
        double tokenExpiresAt;
        bool signingIn;
        bool closed;  // 계정 탈퇴 중: 탈퇴 스크립트 말고는 보내지 않아요
        int inFlight; // 응답을 기다리는 Cloud Code 호출 수
        readonly List<Action<bool>> waiting = new List<Action<bool>>();

        /// <summary>서버에 로그인한 플레이어 id (로그인 전에는 빈 글자).</summary>
        public string PlayerId { get; private set; } = "";

        /// <summary>로그인에 성공하면 호출 (서버 시각 받기, 저장 확인 등).</summary>
        public event Action SignedIn;

        static double Realtime => Time.realtimeSinceStartupAsDouble;

        public bool IsSignedIn => !string.IsNullOrEmpty(idToken) && Realtime < tokenExpiresAt - 60;

        public void Init(BackendSettings settings)
        {
            this.settings = settings;
        }

        /// <summary>응답을 기다리는 서버 호출이 몇 개인지 (탈퇴 전에 다 끝나길 기다려요).</summary>
        public int InFlight => inFlight;

        void Start()
        {
            if (Consent.Accepted) EnsureSignedIn(null);
            else Consent.AcceptedNow += OnConsentAccepted; // 동의하면 그때 게스트 계정을 만들어요
        }

        void OnDestroy() => Consent.AcceptedNow -= OnConsentAccepted;

        void OnConsentAccepted()
        {
            Consent.AcceptedNow -= OnConsentAccepted;
            EnsureSignedIn(null);
        }

        /// <summary>계정 탈퇴를 시작해요: 이제부터 탈퇴 스크립트 말고는 서버에 보내지 않아요.</summary>
        public void Close() => closed = true;

        /// <summary>탈퇴가 서버에서 실패해서 그대로 계속할 때.</summary>
        public void Reopen() => closed = false;

        // ---------- 로그인 ----------

        [Serializable]
        class AuthResponse
        {
            public string userId;
            public string idToken;
            public string sessionToken;
            public int expiresIn;
        }

        [Serializable]
        class SessionTokenBody
        {
            public string sessionToken;
        }

        /// <summary>로그인돼 있으면 바로, 아니면 로그인한 뒤 done(성공 여부).</summary>
        public void EnsureSignedIn(Action<bool> done)
        {
            if (IsSignedIn) { done?.Invoke(true); return; }
            if (!Consent.Accepted) { done?.Invoke(false); return; } // 동의 전에는 계정을 만들지 않아요
            if (done != null) waiting.Add(done);
            if (signingIn) return;
            signingIn = true;
            StartCoroutine(SignInRoutine());
        }

        IEnumerator SignInRoutine()
        {
            AuthResponse auth = null;
            string session = PlayerPrefs.GetString(SessionKey, "");
            bool needNewAccount = string.IsNullOrEmpty(session);
            if (!needNewAccount)
            {
                string body = JsonUtility.ToJson(new SessionTokenBody { sessionToken = session });
                yield return Post(AuthBase + "session-token", body, AuthHeaders(), (code, text, ok) =>
                {
                    if (ok) { auth = ParseAuth(text); return; }
                    Debug.LogWarning("[UGS] 저장된 계정으로 다시 로그인하지 못했어요 (" + code + ")");
                    // 토큰이 완전히 무효일 때만(400대) 새 계정을 만들어요.
                    // 인터넷이 잠깐 끊긴 거(0, 500대)면 다음에 다시 시도해요 (진행이 다른 계정으로 갈라지지 않게).
                    if (code >= 400 && code < 500 && code != 429) needNewAccount = true;
                });
            }
            if (auth == null && needNewAccount && !closed) // 탈퇴 중에는 새 계정을 만들지 않아요
            {
                yield return Post(AuthBase + "anonymous", "{}", AuthHeaders(), (code, text, ok) =>
                {
                    if (ok) auth = ParseAuth(text);
                    else Debug.LogWarning("[UGS] 로그인 실패 (" + code + "): " + text);
                });
            }

            signingIn = false;
            bool success = auth != null && !string.IsNullOrEmpty(auth.idToken);
            if (success)
            {
                idToken = auth.idToken;
                tokenExpiresAt = Realtime + Mathf.Max(60, auth.expiresIn);
                PlayerId = auth.userId ?? "";
                if (!string.IsNullOrEmpty(auth.sessionToken))
                {
                    PlayerPrefs.SetString(SessionKey, auth.sessionToken);
                    PlayerPrefs.Save();
                }
            }
            var list = new List<Action<bool>>(waiting);
            waiting.Clear();
            foreach (var cb in list) cb?.Invoke(success);
            if (success) SignedIn?.Invoke();
        }

        static AuthResponse ParseAuth(string text)
        {
            try { return JsonUtility.FromJson<AuthResponse>(text); }
            catch (Exception e) { Debug.LogWarning("[UGS] 로그인 응답을 읽지 못했어요: " + e.Message); return null; }
        }

        Dictionary<string, string> AuthHeaders()
        {
            var h = new Dictionary<string, string> { { "ProjectId", settings.projectId } };
            if (!string.IsNullOrEmpty(settings.environment)) h["UnityEnvironment"] = settings.environment;
            return h;
        }

        /// <summary>개발용: 이 기기의 서버 계정을 잊어요 (다음 로그인 때 새 계정).</summary>
        public void ForgetSession()
        {
            PlayerPrefs.DeleteKey(SessionKey);
            PlayerPrefs.Save();
            idToken = null;
            PlayerId = "";
        }

        // ---------- 구글·애플 계정 연동 ----------

        public enum LinkResult { Linked, AlreadyLinkedElsewhere, Failed }

        [Serializable] class ExternalId { public string providerId; public string externalId; }
        [Serializable] class PlayerInfo { public string id; public List<ExternalId> externalIds = new List<ExternalId>(); }
        [Serializable] class LinkBody { public string token; public bool forceLink; }
        [Serializable] class ExternalSignInBody { public string token; public bool signInOnly; }

        /// <summary>이 계정에 연동된 로그인 종류 (google-play-games, apple.com …). 실패하면 null.</summary>
        public void GetLinkedProviders(Action<List<string>> done)
        {
            EnsureSignedIn(ok =>
            {
                if (!ok) { done?.Invoke(null); return; }
                StartCoroutine(Get("https://player-auth.services.api.unity.com/v1/users/" + PlayerId, BearerHeaders(), (code, text, success) =>
                {
                    if (!success) { done?.Invoke(null); return; }
                    PlayerInfo info = null;
                    try { info = JsonUtility.FromJson<PlayerInfo>(text); } catch (Exception) { }
                    var list = new List<string>();
                    if (info != null && info.externalIds != null)
                        foreach (var e in info.externalIds) if (e != null && !string.IsNullOrEmpty(e.providerId)) list.Add(e.providerId);
                    done?.Invoke(list);
                }));
            });
        }

        /// <summary>지금 (게스트) 계정에 구글·애플 계정을 붙여요. 그 구글·애플 계정이 이미 다른 게임 계정에 붙어 있으면 AlreadyLinkedElsewhere.</summary>
        public void LinkExternal(string provider, string token, Action<LinkResult> done)
        {
            EnsureSignedIn(ok =>
            {
                if (!ok) { done?.Invoke(LinkResult.Failed); return; }
                string body = JsonUtility.ToJson(new LinkBody { token = token, forceLink = false });
                StartCoroutine(Post(AuthBase + "link/" + provider, body, BearerHeaders(), (code, text, success) =>
                {
                    if (success) { done?.Invoke(LinkResult.Linked); return; }
                    Debug.LogWarning("[UGS] 계정 연동 실패 (" + code + "): " + text);
                    string lower = (text ?? "").ToLowerInvariant();
                    bool elsewhere = code == 409 || lower.Contains("already") || lower.Contains("exists");
                    done?.Invoke(elsewhere ? LinkResult.AlreadyLinkedElsewhere : LinkResult.Failed);
                }));
            });
        }

        /// <summary>구글·애플 계정으로 로그인해서 그 게임 계정으로 바꿔요 (다른 기기에서 이어 하기). 세션도 그 계정으로 저장돼요.</summary>
        public void SignInExternal(string provider, string token, Action<bool> done)
        {
            string body = JsonUtility.ToJson(new ExternalSignInBody { token = token, signInOnly = true });
            StartCoroutine(Post(AuthBase + "external-token/" + provider, body, AuthHeaders(), (code, text, success) =>
            {
                var auth = success ? ParseAuth(text) : null;
                if (auth == null || string.IsNullOrEmpty(auth.idToken))
                {
                    Debug.LogWarning("[UGS] 계정 로그인 실패 (" + code + "): " + text);
                    done?.Invoke(false);
                    return;
                }
                idToken = auth.idToken;
                tokenExpiresAt = Realtime + Mathf.Max(60, auth.expiresIn);
                PlayerId = auth.userId ?? "";
                PlayerPrefs.SetString(SessionKey, auth.sessionToken ?? "");
                PlayerPrefs.Save();
                done?.Invoke(true);
            }));
        }

        /// <summary>
        /// 지금 로그인한 서버 계정(Unity Authentication)을 지워요. 계정 탈퇴의 마지막 단계예요.
        /// 게임 데이터는 먼저 account-delete 스크립트로 지워야 해요 (계정만 지우면 데이터가 남아요).
        /// 이미 없는 계정(404)이면 지워진 것으로 봐요.
        /// </summary>
        public void DeletePlayer(Action<bool> done)
        {
            EnsureSignedIn(ok =>
            {
                if (!ok || string.IsNullOrEmpty(PlayerId)) { done?.Invoke(false); return; }
                StartCoroutine(Send(UnityWebRequest.kHttpVerbDELETE, "https://player-auth.services.api.unity.com/v1/users/" + PlayerId, BearerHeaders(), (code, text, success) =>
                {
                    if (!success && code != 404) Debug.LogWarning("[UGS] 계정 삭제 실패 (" + code + "): " + text);
                    done?.Invoke(success || code == 404);
                }));
            });
        }

        static IEnumerator Send(string method, string url, Dictionary<string, string> headers, Action<long, string, bool> done)
        {
            using (var req = new UnityWebRequest(url, method))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                if (headers != null)
                    foreach (var h in headers) req.SetRequestHeader(h.Key, h.Value);
                req.timeout = TimeoutSeconds;
                yield return req.SendWebRequest();
                done(req.responseCode, req.downloadHandler != null ? req.downloadHandler.text : null, req.result == UnityWebRequest.Result.Success);
            }
        }

        Dictionary<string, string> BearerHeaders()
        {
            var h = AuthHeaders();
            h["Authorization"] = "Bearer " + idToken;
            return h;
        }

        static IEnumerator Get(string url, Dictionary<string, string> headers, Action<long, string, bool> done)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                if (headers != null)
                    foreach (var h in headers) req.SetRequestHeader(h.Key, h.Value);
                req.timeout = TimeoutSeconds;
                yield return req.SendWebRequest();
                done(req.responseCode, req.downloadHandler != null ? req.downloadHandler.text : null, req.result == UnityWebRequest.Result.Success);
            }
        }

        // ---------- Cloud Code 호출 ----------

        /// <summary>
        /// Cloud Code 스크립트를 불러요. paramsJson 은 스크립트에 넘길 값 (JSON 객체, 없으면 null).
        /// done 은 응답이 왔을 때 (메인 스레드에서) 불려요.
        /// </summary>
        public void Call(string script, string paramsJson, Action<ServerResult> done)
        {
            if (closed && script != UgsScripts.AccountDelete) { done?.Invoke(new ServerResult { ok = false, error = "closed" }); return; }
            inFlight++; // 로그인을 기다리는 동안도 셈에 넣어요
            Action<ServerResult> finish = r => { inFlight--; done?.Invoke(r); };
            EnsureSignedIn(ok =>
            {
                if (!ok) { finish(new ServerResult { ok = false, error = "auth" }); return; }
                StartCoroutine(CallRoutine(script, paramsJson, finish, true));
            });
        }

        IEnumerator CallRoutine(string script, string paramsJson, Action<ServerResult> done, bool retryAuth)
        {
            string url = CloudCodeBase + settings.projectId + "/scripts/" + script;
            string body = "{\"params\":" + (string.IsNullOrEmpty(paramsJson) ? "{}" : paramsJson) + "}";
            var headers = new Dictionary<string, string> { { "Authorization", "Bearer " + idToken } };
            long status = 0;
            string text = null;
            bool success = false;
            yield return Post(url, body, headers, (code, t, ok) => { status = code; text = t; success = ok; });

            if (status == 401 && retryAuth)
            {
                // 토큰이 만료됐어요: 다시 로그인하고 한 번만 더 시도
                idToken = null;
                bool signedIn = false;
                bool finished = false;
                EnsureSignedIn(ok => { signedIn = ok; finished = true; });
                while (!finished) yield return null;
                if (signedIn) { yield return CallRoutine(script, paramsJson, done, false); yield break; }
                done?.Invoke(new ServerResult { ok = false, error = "auth" });
                yield break;
            }

            if (!success)
            {
                Debug.LogWarning("[UGS] " + script + " 실패 (" + status + "): " + text);
                done?.Invoke(new ServerResult { ok = false, error = status == 0 ? "network" : "server" });
                yield break;
            }
            done?.Invoke(new ServerResult { ok = true, output = ExtractOutput(text) });
        }

        /// <summary>응답 {"output": ...} 에서 ... 부분만 꺼내요.</summary>
        public static string ExtractOutput(string body)
        {
            if (string.IsNullOrEmpty(body)) return "{}";
            int key = body.IndexOf("\"output\"", StringComparison.Ordinal);
            if (key < 0) return body;
            int colon = body.IndexOf(':', key + 8);
            int end = body.LastIndexOf('}');
            if (colon < 0 || end <= colon) return "{}";
            string inner = body.Substring(colon + 1, end - colon - 1).Trim();
            return inner.Length == 0 || inner == "null" ? "{}" : inner;
        }

        static IEnumerator Post(string url, string body, Dictionary<string, string> headers, Action<long, string, bool> done)
        {
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body ?? "{}"));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (headers != null)
                    foreach (var h in headers) req.SetRequestHeader(h.Key, h.Value);
                req.timeout = TimeoutSeconds;
                yield return req.SendWebRequest();
                bool ok = req.result == UnityWebRequest.Result.Success;
                done(req.responseCode, req.downloadHandler != null ? req.downloadHandler.text : null, ok);
            }
        }
    }
}
