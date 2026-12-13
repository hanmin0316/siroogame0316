using IdleGacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 처음 켤 때 동의 창. 닫기 버튼이 없어서 동의해야 게임을 시작해요.
    ///   [필수] 이용약관 · [필수] 개인정보 수집·이용 · [필수] 만 14세 이상 · [선택] 광고성 알림
    ///   필수 셋을 다 고르면 [게스트로 시작] 이 켜지고, 누르면 그때 게스트 계정(회원번호)이 만들어져요 → 닉네임 정하기.
    /// 약관·방침은 [보기] 로 전문을 읽을 수 있어요. 아무것도 미리 골라 두지 않아요 (선택 항목도 꺼진 채로 시작).
    /// </summary>
    public class ConsentPopup : MonoBehaviour
    {
        GameManager game;
        RectTransform root;
        readonly bool[] agreed = new bool[4]; // 0 약관, 1 개인정보, 2 만 14세, 3 광고성 알림(선택)
        readonly Image[] marks = new Image[4];
        readonly Text[] markLabels = new Text[4];
        Image allMark;
        Text allLabel;
        Button startButton;
        Image startImage;

        static readonly string[] Labels =
        {
            "<color=#d0342c>[필수]</color> 이용약관 동의",
            "<color=#d0342c>[필수]</color> 개인정보 수집·이용 동의\n<size=24>국외 이전(게임 서버: Unity, 미국 등) 포함</size>",
            "<color=#d0342c>[필수]</color> 만 14세 이상이에요",
            "<color=#7a6a5a>[선택]</color> 이벤트·혜택 알림(광고성 정보) 받기",
        };
        static readonly string[] Docs = { LegalDocs.Terms, LegalDocs.Privacy, null, null };

        public static ConsentPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("ConsentPopup", canvasRoot);
            UIFactory.Panel(dim, new Color(0.17f, 0.11f, 0.18f, 0.92f)); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<ConsentPopup>();
            popup.game = game;
            popup.root = dim;
            popup.Build();
            return popup;
        }

        void Build()
        {
            var box = UIFactory.Rect("Box", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-490, -800), new Vector2(490, 800));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -150), new Vector2(-30, -36)),
                "뚝딱원정대에 어서 와요!", 60, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Label(UIFactory.Rect("Desc", box, new Vector2(0, 1), Vector2.one, new Vector2(50, -260), new Vector2(-50, -160)),
                "게임을 시작하려면 아래 내용을 읽고 동의해 주세요.", 32, TextAnchor.MiddleCenter, Color.white);

            // 모두 동의
            var all = Row(box, -290f, 120f, Theme.Orange);
            allMark = Mark(all, out allLabel);
            var allText = UIFactory.TitleLabel(UIFactory.Rect("Label", all, Vector2.zero, Vector2.one, new Vector2(120, 6), new Vector2(-24, 0)),
                "모두 동의하기 <size=26>(선택 항목 포함)</size>", 40, TextAnchor.MiddleLeft, Color.white);
            allText.supportRichText = true;
            all.gameObject.AddComponent<Button>().onClick.AddListener(ToggleAll);

            float top = -430f;
            for (int i = 0; i < Labels.Length; i++)
            {
                int index = i;
                var row = Row(box, top, 128f, Theme.Cream);
                marks[i] = Mark(row, out markLabels[i]);
                var label = UIFactory.Label(UIFactory.Rect("Label", row, Vector2.zero, Vector2.one, new Vector2(120, 4), new Vector2(Docs[i] != null ? -170 : -24, -4)),
                    Labels[i], 32, TextAnchor.MiddleLeft, Theme.Outline);
                label.supportRichText = true;
                row.gameObject.AddComponent<Button>().onClick.AddListener(() => Toggle(index));
                if (Docs[i] != null)
                {
                    string doc = Docs[i];
                    UIFactory.CreateButton(UIFactory.Rect("View", row, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-160, -46), new Vector2(-16, 46)),
                        "보기", 34, Theme.Blue, () => LegalDocs.Open(root, doc), out _);
                }
                top -= 142f;
            }

            // 안내 + 환불정책 보기
            UIFactory.Label(UIFactory.Rect("Note", box, new Vector2(0, 1), Vector2.one, new Vector2(50, top - 170), new Vector2(-50, top - 10)),
                "게스트 계정은 앱을 지우거나 기기를 바꾸면 되찾을 수 없어요.\n[설정 > 계정] 에서 구글·애플 계정을 연동해 두세요.\n선택 항목은 동의하지 않아도 게임을 할 수 있어요.",
                26, TextAnchor.MiddleCenter, Theme.CreamDeep);
            UIFactory.CreateButton(UIFactory.Rect("Refund", box, new Vector2(0.27f, 0), new Vector2(0.73f, 0), new Vector2(0, 196), new Vector2(0, 280)),
                "환불정책 보기", 32, Theme.Blue, () => LegalDocs.Open(root, LegalDocs.Refund), out _);

            startButton = UIFactory.CreateButton(UIFactory.Rect("Start", box, new Vector2(0.12f, 0), new Vector2(0.88f, 0), new Vector2(0, 46), new Vector2(0, 176)),
                "게스트로 시작", 50, Theme.Green, OnStart, out _);
            startImage = startButton.GetComponent<Image>();
            Refresh();
        }

        RectTransform Row(RectTransform box, float top, float height, Color color)
        {
            var row = UIFactory.Rect("Row", box, new Vector2(0, 1), Vector2.one, new Vector2(40, top - height), new Vector2(-40, top));
            UIFactory.RoundPanel(row, color);
            return row;
        }

        static Image Mark(RectTransform row, out Text label)
        {
            var rt = UIFactory.Rect("Mark", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -40), new Vector2(104, 40));
            var img = UIFactory.Panel(rt, Theme.Locked);
            img.sprite = SpriteFactory.OutlinedCircle;
            img.preserveAspect = true;
            img.raycastTarget = false;
            label = UIFactory.TitleLabel(UIFactory.Rect("V", rt, Vector2.zero, Vector2.one, new Vector2(0, 4), Vector2.zero),
                "V", 42, TextAnchor.MiddleCenter, Color.white);
            return img;
        }

        bool RequiredDone => agreed[0] && agreed[1] && agreed[2];

        void Toggle(int index)
        {
            agreed[index] = !agreed[index];
            Refresh();
        }

        void ToggleAll()
        {
            bool on = !(RequiredDone && agreed[3]);
            for (int i = 0; i < agreed.Length; i++) agreed[i] = on;
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].color = agreed[i] ? Theme.Green : Theme.Locked;
                markLabels[i].enabled = agreed[i];
            }
            bool all = RequiredDone && agreed[3];
            allMark.color = all ? Theme.Green : Theme.Locked;
            allLabel.enabled = all;
            startButton.interactable = RequiredDone;
            startImage.color = RequiredDone ? Theme.Green : Theme.Locked;
        }

        void OnStart()
        {
            if (!RequiredDone) return;
            Consent.Accept(agreed[3]);
            if (agreed[3]) game.UI.Toast(GameClock.Now.ToString("yyyy-MM-dd") + " 광고성 알림 수신에 동의했어요", Color.white);
            Destroy(gameObject);
            game.OnConsentAccepted();
        }
    }
}
