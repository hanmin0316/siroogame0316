using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 글꼴. 본문은 고운돋움, 제목·버튼·숫자는 주아체 (둘 다 무료 OFL 글꼴, Resources/Fonts 폴더).
    /// 글꼴 파일이 없으면 OS 한글 글꼴을 찾아 써요.
    /// </summary>
    public static class FontProvider
    {
        static Font body;
        static Font title;
        static Font osFont;

        static readonly string[] Candidates =
        {
            "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleSDGothicNeo-Regular",
            "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Arial"
        };

        /// <summary>본문 글꼴 (고운돋움).</summary>
        public static Font Get()
        {
            if (body == null) body = Resources.Load<Font>("Fonts/GowunDodum-Regular");
            if (body == null) body = OsFont();
            return body;
        }

        /// <summary>제목·버튼 글꼴 (주아체).</summary>
        public static Font Title()
        {
            if (title == null) title = Resources.Load<Font>("Fonts/Jua-Regular");
            if (title == null) title = Get();
            return title;
        }

        static Font OsFont()
        {
            if (osFont != null) return osFont;
            try
            {
                osFont = Font.CreateDynamicFontFromOSFont(Candidates, 32);
            }
            catch
            {
                osFont = null;
            }
            if (osFont == null) osFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return osFont;
        }
    }
}
