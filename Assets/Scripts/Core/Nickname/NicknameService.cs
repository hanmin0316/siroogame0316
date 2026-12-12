using System;
using System.Collections.Generic;

namespace IdleGacha.Core
{
    /// <summary>
    /// 닉네임 중복확인과 등록을 하는 곳.
    ///
    /// ⚠️ 진짜 "게임 전체에서 중복인지" 는 모든 사람의 닉네임을 가진 서버만 알 수 있어요.
    /// 지금은 서버가 없어서 <see cref="LocalNicknameService"/> 가 이 기기 안에서만 확인해요.
    ///
    /// 나중에 서버(Firebase, PlayFab, 직접 만든 서버 등)가 생기면 이 인터페이스를 서버 버전으로 하나 더 만들어
    /// GameManager 에서 바꿔 끼우면 돼요. 서버 버전이 할 일:
    ///  · CheckAvailable: 먼저 <see cref="NicknameFilter"/> 로 형식·금지어를 보고(빠른 안내용),
    ///    서버에 "이 이름 쓰는 사람 있어?" 를 물어봐요. 비교는 <see cref="NicknameFilter.DuplicateKey"/> 로 (대소문자 무시).
    ///  · Register: 서버가 "확인 + 등록" 을 한 번에(동시에 두 사람이 같은 이름을 못 받게) 해야 해요.
    ///    중복확인 뒤 등록 사이에 다른 사람이 먼저 가져갈 수 있으니 Taken 이 다시 올 수 있어요.
    ///  · 서버도 같은 금지어 검사를 꼭 다시 해야 해요 (앱을 고쳐서 검사를 건너뛸 수 있으니까요).
    ///  · 결과는 나중에 와도 돼요 (done 을 인터넷 응답이 왔을 때 부르면 돼요). 실패하면 ServiceError.
    /// </summary>
    public interface INicknameService
    {
        /// <summary>중복확인 버튼. 써도 되는 이름이면 Ok.</summary>
        void CheckAvailable(string nickname, Action<NicknameCheck> done);

        /// <summary>닉네임을 내 것으로 등록해요. 성공하면 Ok 와 정리된 이름.</summary>
        void Register(string nickname, Action<NicknameCheck> done);
    }

    /// <summary>
    /// 서버 없이 쓰는 닉네임 확인. 형식·금지어는 진짜로 검사하고,
    /// 중복은 규칙 파일의 [taken] 목록(시험용으로 "이미 있는" 이름)과 이 기기에서 등록한 이름하고만 비교해요.
    /// </summary>
    public class LocalNicknameService : INicknameService
    {
        readonly NicknameFilter filter;
        readonly HashSet<string> takenKeys = new HashSet<string>();

        public LocalNicknameService(NicknameFilter filter, IEnumerable<string> takenNames = null)
        {
            this.filter = filter ?? NicknameFilter.Parse("");
            foreach (var n in this.filter.TakenNames) takenKeys.Add(NicknameFilter.DuplicateKey(n));
            if (takenNames != null)
                foreach (var n in takenNames) takenKeys.Add(NicknameFilter.DuplicateKey(n));
        }

        public NicknameFilter Filter => filter;

        public void CheckAvailable(string nickname, Action<NicknameCheck> done)
        {
            done?.Invoke(CheckNow(nickname));
        }

        public void Register(string nickname, Action<NicknameCheck> done)
        {
            var result = CheckNow(nickname);
            if (result.Ok) takenKeys.Add(NicknameFilter.DuplicateKey(result.name));
            done?.Invoke(result);
        }

        /// <summary>내 예전 닉네임은 놓아줘요 (진행 초기화 때).</summary>
        public void Release(string nickname)
        {
            if (!string.IsNullOrEmpty(nickname)) takenKeys.Remove(NicknameFilter.DuplicateKey(nickname));
        }

        NicknameCheck CheckNow(string nickname)
        {
            var result = filter.Check(nickname);
            if (!result.Ok) return result;
            if (takenKeys.Contains(NicknameFilter.DuplicateKey(result.name)))
                return NicknameCheck.Fail(NicknameProblem.Taken, result.name);
            return result;
        }
    }
}
