using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 한글이 나오는 OS 폰트를 찾아 씁니다. (프로토타입용)
    /// 정식 버전에서는 Noto Sans KR 같은 무료 한글 폰트를 프로젝트에 넣어 교체하세요.
    /// </summary>
    public static class FontProvider
    {
        static Font font;

        static readonly string[] Candidates =
        {
            "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleSDGothicNeo-Regular",
            "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Arial"
        };

        public static Font Get()
        {
            if (font != null) return font;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(Candidates, 32);
            }
            catch
            {
                font = null;
            }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }
}
