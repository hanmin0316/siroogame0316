using System;
using System.Collections.Generic;

namespace IdleGacha.Data
{
    /// <summary>튜토리얼 한 단계에서 플레이어가 할 일.</summary>
    public enum TutorialAction
    {
        Tap,   // 설명만: 화면 아무 곳이나 누르면 다음으로 (빛나는 버튼은 눌리지 않아요)
        Press, // 빛나는 버튼을 직접 눌러야 다음으로 (그 버튼만 눌려요)
    }

    /// <summary>말풍선 위치. Auto 는 빛나는 곳 위나 아래에 알아서 놓아요.</summary>
    public enum TutorialBubble
    {
        Auto,
        Top,
        Center,
        Bottom,
    }

    /// <summary>
    /// 튜토리얼 한 단계.
    /// target 은 화면에서 빛낼 UI 이름 경로예요. "/" 로 나눈 이름을 차례로 '안쪽 어딘가에서' 찾아요.
    ///   예) "BottomPanel/Tab1" = 아래 패널 안의 Tab1 (장비 탭)
    ///       "GachaPopup/Close"  = 소환 창 안의 닫기 버튼
    /// 그래서 버튼 위치나 감싼 칸이 바뀌어도 이름만 같으면 그대로 찾아요.
    /// 찾는 이름이 없으면 (예: 다른 작업에서 이름을 바꿈) 잠깐 기다렸다가 그 단계는 건너뛰어요.
    /// </summary>
    [Serializable]
    public class TutorialStep
    {
        public string id;              // 진행 저장용 이름 (바꾸지 마세요. 새 단계는 새 id)
        public string target = "";     // 빛낼 UI 경로 ("" = 빛내지 않고 말풍선만)
        public string text;            // 말풍선 글자. {nickname} 은 닉네임으로 바뀌어요
        public TutorialAction action = TutorialAction.Tap;
        public TutorialBubble bubble = TutorialBubble.Auto;
        public string skipIfActive = ""; // 이 UI 가 이미 보이면 이 단계는 건너뛰어요 (예: 강화 칸이 이미 열려 있음)
        public bool resumePoint;       // 앱을 껐다 켜면 여기부터 다시 할 수 있는 단계 (창이 열려 있어야 하는 단계는 false)
    }

    /// <summary>
    /// 첫 플레이 튜토리얼 순서. 단계를 더하거나 빼려면 여기 목록만 고치면 돼요.
    /// (영웅 레벨업, 출석, 퀘스트 같은 새 기능이 생기면 Step(...) 한 줄씩 넣으면 돼요)
    /// </summary>
    public static class TutorialSteps
    {
        public static List<TutorialStep> Default()
        {
            return new List<TutorialStep>
            {
                Step("welcome", "", "{nickname} 님, 반가워요!\n게임 방법을 짧게 알려 드릴게요.", bubble: TutorialBubble.Center, resume: true),
                Step("auto_hunt", "", "영웅 4명이 알아서 몬스터와 싸워요.\n웨이브 3번 뒤 보스를 이기면 다음 스테이지로!", bubble: TutorialBubble.Bottom, resume: true),
                Step("field", "TopBar/Field", "지금 사냥 중인 곳이에요.\n스테이지 10개마다 새로운 사냥터가 열려요.", resume: true),
                Step("gold", "TopBar/Gold", "몬스터를 잡으면 골드가 쌓여요.\n앱을 꺼 두어도 최대 8시간 방치 보상을 받아요.", resume: true),
                Step("profile", "TopBar/Profile", "내 프로필이에요.\n계정 레벨과 파티 전투력을 볼 수 있어요.", resume: true),

                // 무기 강화 (강화 칸이 접혀 있으면 먼저 펼쳐요)
                Step("weapon_open", "BottomPanel/CollapseToggle", "무기 강화 칸이 접혀 있어요.\n[강화 열기] 를 눌러 펼쳐 보세요!",
                    TutorialAction.Press, skipIfActive: "BottomPanel/Weapon", resume: true),
                Step("weapon_upgrade", "BottomPanel/Upgrade", "골드로 무기를 강화하면 영웅 모두가 강해져요.\n막히면 먼저 강화부터 해 보세요!", resume: true),
                Step("weapon_rate", "BottomPanel/RateInfo", "[확률] 을 누르면 강화 성공 확률을 볼 수 있어요.\n실패할수록 다음 성공 확률이 올라가요.", resume: true),

                // 장비 · 스킬
                Step("equip_tab", "BottomPanel/Tab1", "[장비] 를 눌러 보세요!", TutorialAction.Press, resume: true),
                Step("equip_gear", "EquipmentPopup/Page1", "영웅마다 장비를 끼우고 강화할 수 있어요."),
                Step("equip_skill", "EquipmentPopup/Page2", "[스킬] 에서는 스킬을 배우고 올려요.\n스킬은 전투에서 자동으로 써요."),
                Step("equip_growth", "EquipmentPopup/Page3", "[성장] 에서는 요일 던전 재료로\n영웅 레벨업, 별 올리기, 무기 돌파를 해요."),
                Step("equip_close", "EquipmentPopup/Close", "[닫기] 를 눌러 돌아가요.", TutorialAction.Press),

                // 소환
                Step("summon_tab", "BottomPanel/Tab2", "[소환] 을 눌러 보세요!", TutorialAction.Press, resume: true),
                Step("summon_equip", "GachaPopup/Banner0", "다이아로 장비를 소환해요.\n많이 소환할수록 소환 레벨이 올라 좋은 장비가 잘 나와요."),
                Step("summon_skill", "GachaPopup/Banner1", "스킬 소환도 있어요.\n[확률표] 에서 나올 확률을 모두 볼 수 있어요."),
                Step("summon_close", "GachaPopup/Close", "[닫기] 를 눌러 돌아가요.", TutorialAction.Press),

                // 던전 · 레이드 · 상점 (설명만)
                Step("daily_dungeon", "BottomPanel/Tab3", "요일 던전 (월~금)\n요일마다 영웅 성장 재료를 주는 던전이 열려요. 하루 3번!", resume: true),
                Step("weekend_dungeon", "BottomPanel/Tab4", "주말 던전 (토·일)\n토요일은 다이아, 일요일은 골드를 듬뿍 받아요.", resume: true),
                Step("raid", "BottomPanel/Tab5", "레이드는 스테이지 2-1 부터 열려요.\n30초 동안 큰 보스와 싸우고 주간 랭킹 보상을 받아요.", resume: true),
                Step("shop", "BottomPanel/Tab6", "상점에서는 골드, 다이아, 패키지를 살 수 있어요.", resume: true),
                Step("attendance", "Attendance", "매일 접속하면 [출석] 에서 출석 보상을 받아요.", resume: true),
                Step("quest", "Quest", "[퀘스트] 에서 일일·주간·월간 할 일을 깨고\n보상을 받아요. 받을 게 있으면 ! 가 떠요.", resume: true),
                Step("settings", "Settings", "오른쪽 위 설정에서 소리, 푸시 알림,\n공지사항, 쿠폰 등록을 할 수 있어요.", resume: true),
                Step("hunt_tab", "BottomPanel/Tab0", "던전에 들어갔다가도 [사냥] 을 누르면\n언제든 사냥으로 돌아와요.", resume: true),

                Step("finish", "", "준비 끝!\n강화하고, 소환하고, 더 멀리 가 봐요. 화이팅!", bubble: TutorialBubble.Center, resume: true),
            };
        }

        static TutorialStep Step(string id, string target, string text, TutorialAction action = TutorialAction.Tap,
            TutorialBubble bubble = TutorialBubble.Auto, string skipIfActive = "", bool resume = false)
        {
            return new TutorialStep
            {
                id = id,
                target = target,
                text = text,
                action = action,
                bubble = bubble,
                skipIfActive = skipIfActive,
                resumePoint = resume,
            };
        }
    }
}
