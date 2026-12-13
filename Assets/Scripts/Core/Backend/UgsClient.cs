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
    /// ⚠️ 앱을 지우면 세션 토큰도 지워져 새 계정이 돼요. 기기를 바꿔도 이어 하려면 구글/애플 로그인 연결이 필요해요 (다음 단계).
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

        void Start() => EnsureSignedIn(null);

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
            if (auth == null && needNewAccount)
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

        // ---------- Cloud Code 호출 ----------

        /// <summary>
        /// Cloud Code 스크립트를 불러요. paramsJson 은 스크립트에 넘길 값 (JSON 객체, 없으면 null).
        /// done 은 응답이 왔을 때 (메인 스레드에서) 불려요.
        /// </summary>
        public void Call(string script, string paramsJson, Action<ServerResult> done)
        {
            EnsureSignedIn(ok =>
            {
                if (!ok) { done?.Invoke(new ServerResult { ok = false, error = "auth" }); return; }
                StartCoroutine(CallRoutine(script, paramsJson, done, true));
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
