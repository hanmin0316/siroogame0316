using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 게임 전체 색상표 (고화질 치비 디자인 시안 기준).
    /// 색을 바꾸고 싶으면 여기 숫자만 바꾸면 화면 전체에 반영돼요.
    /// </summary>
    public static class Theme
    {
        public static readonly Color Outline = Hex(0x2B1D2E);   // 진한 외곽선, 진한 글자
        public static readonly Color InkSoft = Hex(0x6B5A6B);   // 연한 글자
        public static readonly Color Sky = Hex(0x9EE8F0);       // 하늘
        public static readonly Color Mint = Hex(0x5FD3B4);      // 위쪽 바, 탭
        public static readonly Color MintLight = Hex(0xBFF3E6);
        public static readonly Color Cream = Hex(0xFFFDF7);     // 아래 패널
        public static readonly Color CreamDeep = Hex(0xFFF1DA); // 카드
        public static readonly Color Orange = Hex(0xFF8A3D);    // 주요 버튼
        public static readonly Color Yellow = Hex(0xFFC93C);    // 선택된 탭
        public static readonly Color Pink = Hex(0xFF6B7A);      // 보스, 경고
        public static readonly Color Blue = Hex(0x3E9BE0);      // 소탕 버튼
        public static readonly Color Green = Hex(0x4CB86A);     // 보상 받기
        public static readonly Color Purple = Hex(0x9A6ADB);    // 랭킹
        public static readonly Color Locked = Hex(0xB8ADA6);    // 못 누르는 버튼
        public static readonly Color Gold = Hex(0xFFC93C);
        public static readonly Color Diamond = Hex(0x7FD6FF);
        public static readonly Color PopupBox = Hex(0xF26B3A);  // 팝업 창 바탕 (코믹 주황)
        public static readonly Color PopupRow = Hex(0xD9532A);  // 팝업 안 목록 줄
        public static readonly Color ComicOrange = Hex(0xFF6A3D); // 무기 카드
        public static readonly Color ComicRed = Hex(0xF2384A);    // 강화 버튼
        public static readonly Color StarYellow = Hex(0xFFE04A);  // 장식 별

        /// <summary>아래 탭 색 (사냥 노랑, 요일 초록, 주말 파랑, 레이드 보라, 상점 주황, 그 뒤는 돌아가며).</summary>
        public static Color TabColor(int index)
        {
            switch (index % 5)
            {
                case 0: return Hex(0xFFC93C);
                case 1: return Hex(0x4CC45A);
                case 2: return Hex(0x3E8EF0);
                case 3: return Hex(0x8A55E0);
                default: return Hex(0xFF7A2E);
            }
        }

        // 장비 창 (캐릭터 디자인 시트 느낌: 양피지 + 리본)
        public static readonly Color Parchment = Hex(0xF8EEDA);     // 창 바탕
        public static readonly Color ParchmentDeep = Hex(0xEFDFC0); // 카드, 칸 바탕
        public static readonly Color Ribbon = Hex(0xE9CC95);        // 리본 제목
        public static readonly Color RibbonDark = Hex(0xC9A465);    // 리본 꼬리
        public static readonly Color Dim = new Color(0.17f, 0.11f, 0.18f, 0.7f); // 팝업 뒤 어둡게

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        /// <summary>밝은 색인지 (밝으면 글자에 진한 외곽선을 둘러요).</summary>
        public static bool IsLight(Color c)
        {
            return c.r * 0.299f + c.g * 0.587f + c.b * 0.114f > 0.45f;
        }
    }
}
