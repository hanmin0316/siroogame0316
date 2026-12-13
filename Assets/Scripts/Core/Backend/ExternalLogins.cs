using System;
using UnityEngine;
#if IDLEGACHA_GPGS && UNITY_ANDROID && !UNITY_EDITOR
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif
#if IDLEGACHA_APPLE_SIGNIN && UNITY_IOS && !UNITY_EDITOR
using System.Text;
using AppleAuth;
using AppleAuth.Enums;
using AppleAuth.Interfaces;
using AppleAuth.Native;
#endif

namespace IdleGacha.Core
{
    /// <summary>
    /// 구글·애플 로그인으로 "이 사람이 맞다" 는 증표(토큰)를 받아 오는 곳. 받은 토큰은 UGS 로그인에 넘겨요.
    ///
    /// 폰의 로그인 창을 띄우려면 무료 플러그인이 필요해서, 플러그인을 넣고 스크립트 정의(Scripting Define Symbols)를 켜야 진짜로 동작해요.
    ///   · 구글: Google Play Games 플러그인 (github.com/playgameservices/play-games-plugin-for-unity) + IDLEGACHA_GPGS
    ///   · 애플: Sign in with Apple 플러그인 (github.com/lupidan/apple-signin-unity) + IDLEGACHA_APPLE_SIGNIN
    /// 정의가 꺼져 있거나 에디터에서는 버튼이 "준비 중" 으로 보이고 아무 일도 안 해요 (게임이 깨지지 않게).
    /// 순서는 docs/SERVER_SETUP.md 의 "구글·애플 계정 연동" 에 있어요.
    /// </summary>
    public interface IExternalLogin
    {
        /// <summary>UGS 로그인 종류 이름 (google-play-games, apple.com).</summary>
        string ProviderId { get; }

        /// <summary>버튼에 보일 이름 (구글, 애플).</summary>
        string DisplayName { get; }

        /// <summary>이 기기·빌드에서 쓸 수 있는지.</summary>
        bool Available { get; }

        /// <summary>못 쓸 때 이유.</summary>
        string UnavailableReason { get; }

        /// <summary>로그인 창을 띄워 토큰을 받아요. done(토큰, 오류) — 토큰이 null 이면 오류에 이유.</summary>
        void GetToken(Action<string, string> done);
    }

    /// <summary>구글 플레이 게임즈 로그인 (안드로이드). 토큰 = 서버용 인증 코드 (한 번만 쓸 수 있어서 매번 새로 받아요).</summary>
    public class GooglePlayGamesLogin : IExternalLogin
    {
        public string ProviderId => "google-play-games";
        public string DisplayName => "구글";

#if IDLEGACHA_GPGS && UNITY_ANDROID && !UNITY_EDITOR
        static bool activated;

        public bool Available => true;
        public string UnavailableReason => null;

        public void GetToken(Action<string, string> done)
        {
            if (!activated) { PlayGamesPlatform.Activate(); activated = true; }
            PlayGamesPlatform.Instance.Authenticate(status =>
            {
                if (status == SignInStatus.Success) { RequestCode(done); return; }
                // 자동 로그인이 안 됐으면 로그인 창을 직접 띄워요
                PlayGamesPlatform.Instance.ManuallyAuthenticate(manual =>
                {
                    if (manual == SignInStatus.Success) RequestCode(done);
                    else done?.Invoke(null, "구글 로그인을 하지 못했어요 (" + manual + ")");
                });
            });
        }

        static void RequestCode(Action<string, string> done)
        {
            PlayGamesPlatform.Instance.RequestServerSideAccess(true, code =>
            {
                if (string.IsNullOrEmpty(code)) done?.Invoke(null, "구글 인증 코드를 받지 못했어요");
                else done?.Invoke(code, null);
            });
        }
#else
        public bool Available => false;
        public string UnavailableReason =>
            Application.platform == RuntimePlatform.Android
                ? "구글 로그인 준비 중이에요 (Google Play Games 플러그인 + IDLEGACHA_GPGS 필요)"
                : "구글 연동은 안드로이드 폰에서 할 수 있어요";

        public void GetToken(Action<string, string> done) => done?.Invoke(null, UnavailableReason);
#endif
    }

    /// <summary>애플 로그인 (아이폰). 토큰 = 애플이 준 identity token.</summary>
    public class AppleLogin : IExternalLogin
    {
        public string ProviderId => "apple.com";
        public string DisplayName => "애플";

#if IDLEGACHA_APPLE_SIGNIN && UNITY_IOS && !UNITY_EDITOR
        static AppleAuthManager manager;

        public bool Available => AppleAuthManager.IsCurrentPlatformSupported;
        public string UnavailableReason => Available ? null : "이 기기에서는 애플 로그인을 쓸 수 없어요";

        public void GetToken(Action<string, string> done)
        {
            if (manager == null)
            {
                manager = new AppleAuthManager(new PayloadDeserializer());
                ApplePump.Run(manager);
            }
            manager.LoginWithAppleId(LoginOptions.None, credential =>
            {
                var apple = credential as IAppleIDCredential;
                if (apple == null || apple.IdentityToken == null) { done?.Invoke(null, "애플 로그인 정보를 받지 못했어요"); return; }
                done?.Invoke(Encoding.UTF8.GetString(apple.IdentityToken, 0, apple.IdentityToken.Length), null);
            }, error => done?.Invoke(null, "애플 로그인을 하지 못했어요"));
        }

        /// <summary>애플 플러그인은 매 프레임 Update 를 불러 줘야 응답을 받아요.</summary>
        class ApplePump : MonoBehaviour
        {
            AppleAuthManager target;

            public static void Run(AppleAuthManager m)
            {
                var go = new GameObject("[AppleSignIn]");
                DontDestroyOnLoad(go);
                go.AddComponent<ApplePump>().target = m;
            }

            void Update() => target?.Update();
        }
#else
        public bool Available => false;
        public string UnavailableReason =>
            Application.platform == RuntimePlatform.IPhonePlayer
                ? "애플 로그인 준비 중이에요 (Sign in with Apple 플러그인 + IDLEGACHA_APPLE_SIGNIN 필요)"
                : "애플 연동은 아이폰에서 할 수 있어요";

        public void GetToken(Action<string, string> done) => done?.Invoke(null, UnavailableReason);
#endif
    }
}
