using System;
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
    /// </summary>
    public class AccountService
    {
        readonly UgsClient ugs;
        readonly GameManager game;

        public readonly List<IExternalLogin> Logins = new List<IExternalLogin> { new GooglePlayGamesLogin(), new AppleLogin() };

        public enum Outcome { Linked, NeedsSwitch, Failed }

        [Serializable] class SaveOutput { public bool exists; public string json; }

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
    }
}
