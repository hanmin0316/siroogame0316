using System;
using System.Collections.Generic;

namespace IdleGacha.Core
{
    /// <summary>
    /// 게임 글자를 언어별로 꺼내 쓰는 곳. 지금은 한국어만 쓰고, 영어 칸은 나중에 채우면 돼요.
    ///   Loc.T("settings.title")  → "설정"
    /// 새 언어를 넣으려면: Languages 에 한 줄 추가 + 그 언어 표(Dictionary)를 채우고 available 을 true 로.
    /// 표에 없는 글자는 한국어로 보여 줘요 (번역이 덜 돼도 빈칸이 안 나와요).
    /// 지금은 설정 화면 글자만 여기서 꺼내 쓰고, 다른 화면 글자는 영어를 넣을 때 차례로 옮기면 돼요.
    /// </summary>
    public static class Loc
    {
        public struct Language
        {
            public string code;       // 저장에 들어가는 값 (ko, en …)
            public string nativeName; // 그 언어로 쓴 이름
            public bool available;    // 지금 고를 수 있는지
        }

        public const string DefaultLanguage = "ko";

        public static readonly Language[] Languages =
        {
            new Language { code = "ko", nativeName = "한국어", available = true },
            new Language { code = "en", nativeName = "English", available = false }, // 번역이 다 되면 true
        };

        static string current = DefaultLanguage;

        /// <summary>지금 언어 코드.</summary>
        public static string Current => current;

        /// <summary>언어가 바뀌면 불려요 (열려 있는 창 글자를 다시 쓰는 용도).</summary>
        public static event Action LanguageChanged;

        public static bool IsAvailable(string code)
        {
            foreach (var l in Languages) if (l.code == code) return l.available;
            return false;
        }

        public static string NativeName(string code)
        {
            foreach (var l in Languages) if (l.code == code) return l.nativeName;
            return code;
        }

        /// <summary>언어를 바꿔요. 아직 고를 수 없는 언어면 false.</summary>
        public static bool SetLanguage(string code)
        {
            if (!IsAvailable(code)) return false;
            if (current == code) return true;
            current = code;
            LanguageChanged?.Invoke();
            return true;
        }

        /// <summary>글자 꺼내기. 없으면 한국어, 그래도 없으면 키를 그대로 보여 줘요.</summary>
        public static string T(string key)
        {
            if (Tables.TryGetValue(current, out var table) && table.TryGetValue(key, out var text)) return text;
            if (Ko.TryGetValue(key, out text)) return text;
            return key;
        }

        static readonly Dictionary<string, string> Ko = new Dictionary<string, string>
        {
            { "settings.button", "설정" },
            { "settings.title", "설정" },
            { "settings.bgm", "배경음" },
            { "settings.sfx", "효과음" },
            { "settings.off", "꺼짐" },
            { "settings.on", "켜짐" },
            { "settings.push", "푸시 알림" },
            { "settings.push.on", "푸시 알림을 켰어요" },
            { "settings.push.off", "푸시 알림을 껐어요" },
            { "settings.notice", "공지사항" },
            { "settings.help", "도움말" },
            { "settings.howto", "게임 방법" },
            { "settings.language", "언어 설정" },
            { "settings.coupon", "쿠폰 등록" },
            { "settings.account", "계정" },
            { "settings.legal", "약관 및 정책" },
            { "account.pid", "회원번호 (PID) · 문의·환불 때 알려 주세요" },
            { "account.pid.none", "서버에 연결되면 만들어져요" },
            { "account.copy", "복사" },
            { "account.copied", "회원번호를 복사했어요" },
            { "account.delete", "계정 탈퇴" },
            { "account.delete.warn", "탈퇴하면 아래 정보가 <color=#ffd84d>바로 지워지고 되돌릴 수 없어요.</color>\n\n · 게임 진행 (스테이지, 영웅, 장비, 의상)\n · 다이아·골드 등 모든 재화 (<color=#ffd84d>산 다이아 포함</color>)\n · 소환 기록, 쿠폰 사용 기록\n · 닉네임, 레이드 순위\n · 구글·애플 계정 연동\n\n환불받을 상품이 있으면 탈퇴 전에 [약관 및 정책 > 환불정책] 을 보고 먼저 신청해 주세요.\n\n탈퇴하려면 아래 칸에 <b>탈퇴</b> 라고 써 주세요." },
            { "account.delete.placeholder", "탈퇴 라고 써 주세요" },
            { "account.delete.word", "탈퇴" },
            { "account.delete.confirm", "탈퇴하기" },
            { "account.delete.working", "탈퇴하는 중... 앱을 끄지 마세요" },
            { "legal.marketing", "광고성 알림 받기 (선택)" },
            { "legal.marketing.on", "광고성 알림 수신에 동의했어요" },
            { "legal.marketing.off", "광고성 알림 수신을 거부했어요" },
            { "legal.agreed", "약관 동의" },
            { "account.checking", "계정 확인 중..." },
            { "account.guest", "지금은 <b>게스트</b> 계정이에요" },
            { "account.linked", "계정 연동됨" },
            { "account.linkdone", "계정을 연동했어요!" },
            { "account.link", "계정 연동" },
            { "account.working", "잠시만요..." },
            { "account.error", "계정 정보를 불러오지 못했어요. 인터넷 연결을 확인해 주세요." },
            { "account.noserver", "구글·애플 계정 연동은 게임 서버에 연결된 뒤에 쓸 수 있어요." },
            { "account.desc", "구글·애플 계정을 연동하면 앱을 지우거나\n기기를 바꿔도 같은 계정으로 이어 할 수 있어요.\n다른 기기에서 쓰던 계정이면 그 진행을 불러와요." },
            { "account.switch.ask", "계정에 다른 기기에서 하던 진행이 있어요.\n\n그 진행을 불러올까요?\n<color=#ffd84d>지금 이 기기의 진행은 사라져요.</color>" },
            { "account.switch.yes", "불러오기" },
            { "account.switch.no", "취소" },
            { "settings.version", "버전" },
            { "common.close", "닫기" },
            { "common.soon", "준비 중이에요" },

            { "notice.empty", "아직 공지사항이 없어요." },
            { "notice.loading", "불러오는 중..." },
            { "notice.error", "공지사항을 불러오지 못했어요. 잠시 뒤에 다시 열어 주세요." },

            { "language.desc", "게임에서 쓸 언어를 골라 주세요." },
            { "language.current", "사용 중" },
            { "language.changed", "언어를 바꿨어요" },
            { "language.soon", "이 언어는 준비 중이에요" },

            { "coupon.desc", "쿠폰 번호를 입력하고 [등록] 을 눌러 주세요.\n쿠폰은 계정마다 한 번만 쓸 수 있어요." },
            { "coupon.placeholder", "쿠폰 번호 입력" },
            { "coupon.submit", "등록" },
            { "coupon.busy", "확인 중" },
            { "coupon.ok", "쿠폰을 등록했어요!" },
            { "coupon.empty", "쿠폰 번호를 입력해 주세요." },
            { "coupon.notfound", "없는 쿠폰 번호예요. 다시 확인해 주세요." },
            { "coupon.expired", "기간이 끝난 쿠폰이에요." },
            { "coupon.notstarted", "아직 쓸 수 없는 쿠폰이에요." },
            { "coupon.used", "이미 등록한 쿠폰이에요." },
            { "coupon.error", "지금은 쿠폰을 등록할 수 없어요. 잠시 뒤에 다시 해 주세요." },
            { "reward.gold", "골드" },
            { "reward.diamond", "다이아" },

            { "help.body",
                "<color=#ffd84d>자주 묻는 질문</color>\n\n" +
                "<b>Q. 게임을 껐는데 골드가 들어왔어요.</b>\n" +
                "A. 방치 보상이에요. 게임을 꺼 두어도 영웅들이 계속 사냥해서, 다시 켜면 그동안 번 골드를 받을 수 있어요. (최대 시간이 있어요)\n\n" +
                "<b>Q. 스테이지가 안 넘어가요.</b>\n" +
                "A. 무기를 강화하고, 장비와 스킬을 소환·강화해서 전투력을 올려 보세요. 요일 던전에서 성장 재료도 모을 수 있어요.\n\n" +
                "<b>Q. 2배속은 어떻게 써요?</b>\n" +
                "A. 상점의 '2배속 영구 이용권' 을 사면 오른쪽 위 배속 버튼으로 켜고 끌 수 있어요.\n\n" +
                "<b>Q. 소리가 너무 커요 / 작아요.</b>\n" +
                "A. 설정에서 배경음과 효과음 크기를 따로 조절할 수 있어요. 맨 왼쪽으로 내리면 꺼져요.\n\n" +
                "<b>Q. 확률은 어디서 봐요?</b>\n" +
                "A. 무기 강화 카드의 [확률] 버튼과 소환 창에서 모든 확률을 볼 수 있어요.\n\n" +
                "<b>Q. 진행 상황은 어디에 저장돼요?</b>\n" +
                "A. 지금은 이 기기 안에 저장돼요. 앱을 지우면 진행 상황도 사라지니 조심해 주세요.\n\n" +
                "<color=#ffd84d>문의하기</color>\n" +
                "고객센터는 준비 중이에요. 문의 창구가 열리면 공지사항으로 알려 드릴게요." },

            { "howto.body",
                "<color=#ffd84d>1. 사냥</color>\n" +
                "영웅들이 자동으로 몬스터와 싸워요. 몬스터를 잡으면 골드와 계정 경험치를 얻고, 보스를 이기면 다음 스테이지로 가요.\n\n" +
                "<color=#ffd84d>2. 무기 강화</color>\n" +
                "아래 [무기 강화] 버튼으로 골드를 써서 파티 공격력과 체력을 올려요. 실패하면 다음 성공 확률이 조금씩 올라가요.\n\n" +
                "<color=#ffd84d>3. 장비</color>\n" +
                "영웅마다 장비를 끼우고 강화하고, 꾸미기로 모습을 바꿀 수 있어요.\n\n" +
                "<color=#ffd84d>4. 소환</color>\n" +
                "다이아로 장비와 스킬을 뽑아요. 많이 뽑을수록 소환 레벨이 올라 좋은 등급이 잘 나와요.\n\n" +
                "<color=#ffd84d>5. 요일 던전</color>\n" +
                "요일마다 다른 던전에서 성장 재료를 모아요. 하루 입장 횟수가 정해져 있고, 깬 단계는 [소탕] 으로 바로 받을 수 있어요.\n\n" +
                "<color=#ffd84d>6. 주말 던전</color>\n" +
                "주말에만 열리는 던전이에요. 다이아를 얻을 수 있어요.\n\n" +
                "<color=#ffd84d>7. 레이드</color>\n" +
                "제한 시간 안에 강한 보스에게 최대한 많은 피해를 줘요. 한 주 동안 쌓은 피해량으로 랭킹 보상을 받아요.\n\n" +
                "<color=#ffd84d>8. 상점</color>\n" +
                "골드·다이아로 물건을 사거나 패키지를 살 수 있어요. 하루 구매 횟수는 자정에 다시 채워져요.\n\n" +
                "<color=#ffd84d>9. 방치 보상</color>\n" +
                "게임을 꺼 두어도 영웅들이 사냥해요. 다시 켜면 그동안 번 골드를 받아요." },
        };

        // 영어 표: 번역이 생기면 여기에 채워요. 빈 키는 한국어로 보여요.
        static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "settings.button", "Settings" },
            { "settings.title", "Settings" },
            { "settings.bgm", "Music" },
            { "settings.sfx", "Sound FX" },
            { "settings.off", "Off" },
            { "settings.on", "On" },
            { "settings.push", "Push alerts" },
            { "settings.notice", "Notices" },
            { "settings.help", "Help" },
            { "settings.howto", "How to play" },
            { "settings.language", "Language" },
            { "settings.coupon", "Redeem coupon" },
            { "settings.account", "Account" },
            { "settings.legal", "Terms & policies" },
            { "account.delete", "Delete account" },
            { "settings.version", "Version" },
            { "common.close", "Close" },
        };

        static readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>
        {
            { "ko", Ko },
            { "en", En },
        };
    }
}
