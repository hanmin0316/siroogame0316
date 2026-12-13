using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 폰에서 덜 뜨겁고 배터리를 덜 쓰게 하는 기본 설정. 게임 시작 전에 한 번 돌아요.
    ///   그림자·안티에일리어싱 끔: 2D 그림 게임이라 보이는 차이가 없어요.
    ///   해상도 상한: 가로 1440 같은 고해상도 폰도 가로 MaxRenderWidth 로 그려요. 글자·그림은 거의 같고 GPU 일이 절반 가까이 줄어요.
    /// 프레임(60fps)은 GameManager 에서 정해요.
    /// </summary>
    public static class MobilePerformance
    {
        /// <summary>이보다 넓은 화면은 이 너비로 그려요. 0 이면 끔.</summary>
        public const int MaxRenderWidth = 1080;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (!Application.isMobilePlatform) return;

            QualitySettings.vSyncCount = 0; // 폰은 targetFrameRate 로 프레임을 정해요
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.globalTextureMipmapLimit = 0; // 그림은 원래 크기 그대로

            int w = Screen.width, h = Screen.height;
            int shortSide = Mathf.Min(w, h);
            if (MaxRenderWidth > 0 && shortSide > MaxRenderWidth)
            {
                float k = (float)MaxRenderWidth / shortSide;
                Screen.SetResolution(Mathf.RoundToInt(w * k), Mathf.RoundToInt(h * k), true);
            }
        }
    }
}
