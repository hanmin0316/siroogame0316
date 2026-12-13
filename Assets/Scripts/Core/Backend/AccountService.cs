using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 설정 > 계정 연동. 지금 게스트(익명) 계정에 구글·애플 계정을 붙여 두면,
    /// 앱을 지우거나 기기를 바꿔도 같은 구글·애플 계정으로 들어와 서버에 백업된 진행을 이어 할 수 있어요.
    ///
    ///   연동하기: 로그인 창 → 토큰 → 지금 계정에 붙이기
    ///     · 그 구글·애플 계정이 이미 다른 게임 계정에 붙어 있으면(= 다른 기기에서 하던 계정) "불러오기" 를 물어봐요.
    ///   불러오기: 그 구글·애플 계정의 게임 계정으로 바꾸고, 서버 저장을 받아 게임을 다시 시작해요.
    ///     지금 기기의 게스트 진행은 사라져요 (다이아는 서버 지갑에 있어서 계정을 바꿔도 복사되지 않아요).
    ///   계정 탈퇴: 서버 데이터(account-delete) → 서버 로그인 계정 → 이 기기 데이터 순서로 지우고 처음 화면(동의)부터 다시 시작해요.
    /// </summary>
    public class AccountService
    {
        readonly UgsClient ugs;
        readonly GameManager game;

        public readonly List<IExternalLogin> Logins = new List<IExternalLogin> { new GooglePlayGamesLogin(), new AppleLogin() };

        public enum Outcome { Linked, NeedsSwitch, Failed }

        [Serializable] class SaveOutput { public bool exists; public string json; }
        [Serializable] class DeleteOutput { public bool ok; public string error; }

        public AccountService(UgsClient ugs, GameManager game)
        {
            this.ugs = ugs;
            this.game = game;
        }

        public bool ServerReady => ugs != null;

        /// <summary>연동된 로그인 이름들 (구글, 애플). 서버가 없거나 실패하면 null.</summary>
        public void LinkedNames(Action<List<string>> done)
        {
            if (ugs == null) { done?.Invoke(null); return; }
            ugs.GetLinkedProviders(ids =>
            {
                if (ids == null) { done?.Invoke(null); return; }
                var names = new List<string>();
                foreach (var login in Logins)
                    if (ids.Contains(login.ProviderId)) names.Add(login.DisplayName);
                done?.Invoke(names);
            });
        }

        /// <summary>지금 계정에 연동해요. done(결과, 오류 글).</summary>
        public void Link(IExternalLogin login, Action<Outcome, string> done)
        {
            if (ugs == null) { done?.Invoke(Outcome.Failed, "서버에 연결된 뒤에 쓸 수 있어요"); return; }
            if (!login.Available) { done?.Invoke(Outcome.Failed, login.UnavailableReason); return; }
            login.GetToken((token, error) =>
            {
                if (token == null) { done?.Invoke(Outcome.Failed, error); return; }
                ugs.LinkExternal(login.ProviderId, token, r =>
                {
                    switch (r)
                    {
                        case UgsClient.LinkResult.Linked:
                            game.SaveNow();
                            game.Backend.CloudSave.FlushNow(); // 연동한 계정에 지금 진행을 바로 백업
                            done?.Invoke(Outcome.Linked, null);
                            break;
                        case UgsClient.LinkResult.AlreadyLinkedElsewhere:
                            done?.Invoke(Outcome.NeedsSwitch, null);
                            break;
                        default:
                            done?.Invoke(Outcome.Failed, "연동하지 못했어요. 잠시 뒤 다시 해 주세요");
                            break;
                    }
                });
            });
        }

        /// <summary>그 구글·애플 계정의 게임 계정으로 바꾸고 서버 저장을 불러와 다시 시작해요. 실패하면 done(이유).</summary>
        public void SwitchAndLoad(IExternalLogin login, Action<string> done)
        {
            if (ugs == null) { done?.Invoke("서버에 연결된 뒤에 쓸 수 있어요"); return; }
            login.GetToken((token, error) =>
            {
                if (token == null) { done?.Invoke(error); return; }
                ugs.SignInExternal(login.ProviderId, token, ok =>
                {
                    if (!ok) { done?.Invoke("그 계정으로 들어가지 못했어요. 잠시 뒤 다시 해 주세요"); return; }
                    ugs.Call("save-get", null, r =>
                    {
                        SaveOutput o = null;
                        if (r.ok) { try { o = JsonUtility.FromJson<SaveOutput>(r.output); } catch (Exception) { } }
                        if (o != null && o.exists && !string.IsNullOrEmpty(o.json))
                        {
                            if (!SaveSystem.ReplaceWithJson(o.json)) { done?.Invoke("서버 저장을 읽지 못했어요"); return; }
                        }
                        else
                        {
                            // 그 계정에 백업이 아직 없으면 새로 시작해요 (게스트 진행을 다른 계정으로 옮기지 않아요)
                            SaveSystem.Delete();
                        }
                        done?.Invoke(null);
                        GameManager.Restart();
                    });
                });
            });
        }
            // ---------- 계정 탈퇴 ----------

        /// <summary>
        /// 계정 탈퇴. 성공하면 게임이 처음부터 다시 시작돼요 (done 은 불리지 않을 수 있어요).
        /// 실패하면 done(이유) 이고, 지운 게 없거나(서버 데이터 그대로) 다시 눌러 마저 지울 수 있어요.
        ///   1. 새 서버 요청을 막고, 보내 둔 요청(저장 백업 등)이 끝나길 기다려요 (지운 뒤에 다시 올라가지 않게)
        ///   2. account-delete: 서버의 저장·다이아 지갑·소환 기록·닉네임·랭킹 이름을 지워요
        ///   3. 서버 로그인 계정을 지워요
        ///   4. 이 기기의 저장·로그인 정보·동의 기록을 지우고 다시 시작해요
        /// 서버 없이(local) 돌 때는 4번만 해요.
        /// </summary>
        public void DeleteAccount(Action<string> done)
        {
            if (ugs == null) { WipeDeviceAndRestart(); return; }
            ugs.Close();
            game.StartCoroutine(DeleteRoutine(done));
        }

        IEnumerator DeleteRoutine(Action<string> done)
        {
            float waited = 0f;
            while (ugs.InFlight > 0 && waited < 15f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            bool finished = false;
            ServerResult result = default;
            ugs.Call(UgsScripts.AccountDelete, "{\"confirm\":\"DELETE\"}", r => { result = r; finished = true; });
            while (!finished) yield return null;
            DeleteOutput output = null;
            if (result.ok) { try { output = JsonUtility.FromJson<DeleteOutput>(result.output); } catch (Exception) { } }
            if (output == null || !output.ok)
            {
                ugs.Reopen(); // 아무것도 안 지워졌으니 그대로 계속해요
                done?.Invoke(result.error == "network" || result.error == "auth"
                    ? "인터넷 연결을 확인하고 다시 해 주세요"
                    : "탈퇴하지 못했어요. 잠시 뒤 다시 해 주세요");
                yield break;
            }

            finished = false;
            bool deleted = false;
            ugs.DeletePlayer(ok => { deleted = ok; finished = true; });
            while (!finished) yield return null;
            if (!deleted)
            {
                // 게임 데이터는 이미 지웠어요. 다시 올라가지 않게 서버 요청은 계속 막아 두고, 다시 누르면 마저 지워요.
                done?.Invoke("게임 데이터는 지웠지만 계정을 마저 지우지 못했어요.\n인터넷 연결을 확인하고 [탈퇴하기] 를 다시 눌러 주세요");
                yield break;
            }
            WipeDeviceAndRestart();
        }

        /// <summary>이 기기에 남은 게임 데이터(저장, 로그인 정보, 회원번호, 동의 기록, 설정)를 모두 지우고 처음부터 다시 시작해요.</summary>
        static void WipeDeviceAndRestart()
        {
            GameManager.Restart(); // 먼저: 지금 진행을 다시 저장하지 않게 막아요
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
