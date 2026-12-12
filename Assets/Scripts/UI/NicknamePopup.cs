using IdleGacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 처음 시작할 때 닉네임 정하기 창. 닫기 버튼이 없어서 닉네임을 정해야 게임을 할 수 있어요.
    ///  1. 이름을 쓰고  2. [중복확인] 을 눌러 통과하면  3. [이 닉네임으로 시작] 이 켜져요.
    /// 중복확인 뒤에 이름을 고치면 다시 확인해야 해요.
    /// </summary>
    public class NicknamePopup : MonoBehaviour
    {
        GameManager game;
        InputField input;
        Text resultText;
        Button checkButton, startButton;
        Image startImage;
        Text checkLabel;
        string checkedName; // 중복확인을 통과한 이름 (null = 아직 확인 안 함)
        bool busy;          // 서버 응답 기다리는 중

        static readonly Color OkColor = Theme.Hex(0x9DFFB0);
        static readonly Color ErrorColor = Theme.Hex(0xFFE04A);

        public static NicknamePopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("NicknamePopup", canvasRoot);
            UIFactory.Panel(dim, new Color(0.17f, 0.11f, 0.18f, 0.88f)); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<NicknamePopup>();
            popup.game = game;
            popup.Build(dim);
            return popup;
        }

        void Build(RectTransform dim)
        {
            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -470), new Vector2(480, 470));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -140), new Vector2(-30, -30)),
                "닉네임 정하기", 64, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Label(UIFactory.Rect("Desc", box, new Vector2(0, 1), Vector2.one, new Vector2(50, -300), new Vector2(-50, -150)),
                "게임에서 쓸 이름을 정해 주세요.\n한글 " + NicknameFilter.MinLength + "~" + NicknameFilter.MaxLength
                + "글자 · 영어/숫자 " + NicknameFilter.MaxLatinLength + "글자까지\n띄어쓰기·특수문자는 쓸 수 없어요.",
                34, TextAnchor.MiddleCenter, Color.white);

            // 입력 칸 + 중복확인 버튼
            var row = UIFactory.Rect("Row", box, new Vector2(0, 1), Vector2.one, new Vector2(46, -450), new Vector2(-46, -320));
            input = BuildInput(UIFactory.Rect("Input", row, Vector2.zero, new Vector2(0.64f, 1f), Vector2.zero, new Vector2(-10, 0)));
            checkButton = UIFactory.CreateButton(UIFactory.Rect("Check", row, new Vector2(0.64f, 0f), Vector2.one, new Vector2(10, 0), Vector2.zero),
                "중복확인", 42, Theme.Blue, OnCheckClicked, out checkLabel);

            resultText = UIFactory.Label(UIFactory.Rect("Result", box, new Vector2(0, 1), Vector2.one, new Vector2(50, -600), new Vector2(-50, -465)),
                "", 36, TextAnchor.MiddleCenter, Color.white);

            UIFactory.Label(UIFactory.Rect("Rules", box, new Vector2(0, 0), new Vector2(1, 0), new Vector2(50, 180), new Vector2(-50, 320)),
                "욕설 · 성적인 말 · 비하 · 정치적인 말 · 운영자 사칭이 들어간\n닉네임은 쓸 수 없어요.",
                28, TextAnchor.MiddleCenter, Theme.CreamDeep);

            startButton = UIFactory.CreateButton(UIFactory.Rect("Start", box, new Vector2(0.12f, 0), new Vector2(0.88f, 0), new Vector2(0, 40), new Vector2(0, 160)),
                "이 닉네임으로 시작", 48, Theme.Green, OnStartClicked, out _);
            startImage = startButton.GetComponent<Image>();

            SetResult("닉네임을 쓰고 [중복확인] 을 눌러 주세요.", Color.white);
            RefreshButtons();
        }

        InputField BuildInput(RectTransform rt)
        {
            var bg = UIFactory.Panel(rt, Theme.Cream);
            bg.sprite = SpriteFactory.ComicButton;
            bg.type = Image.Type.Sliced;

            var text = UIFactory.Label(UIFactory.Rect("Text", rt, Vector2.zero, Vector2.one, new Vector2(28, 14), new Vector2(-20, -8)),
                "", 46, TextAnchor.MiddleLeft, Theme.Outline);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var placeholder = UIFactory.Label(UIFactory.Rect("Placeholder", rt, Vector2.zero, Vector2.one, new Vector2(28, 14), new Vector2(-20, -8)),
                "닉네임 입력", 42, TextAnchor.MiddleLeft, Theme.InkSoft);
            placeholder.fontStyle = FontStyle.Italic;

            var field = rt.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = InputField.ContentType.Standard;
            // 한글 조합 중 글자가 잘리지 않게 여유를 둬요. 진짜 길이 검사는 NicknameFilter 가 해요.
            field.characterLimit = NicknameFilter.MaxLatinLength + 4;
            field.onValueChanged.AddListener(_ => OnTextChanged());
            field.onEndEdit.AddListener(_ => RefreshButtons());
            return field;
        }

        void OnTextChanged()
        {
            if (checkedName == null) return;
            // 확인한 이름에서 바뀌면 다시 확인해야 해요
            if (NicknameFilter.DuplicateKey(input.text) != NicknameFilter.DuplicateKey(checkedName))
            {
                checkedName = null;
                SetResult("이름이 바뀌었어요. [중복확인] 을 다시 눌러 주세요.", Color.white);
            }
            RefreshButtons();
        }

        void OnCheckClicked()
        {
            if (busy) return;
            string name = input.text;
            busy = true;
            RefreshButtons();
            SetResult("확인하는 중...", Color.white);
            game.Nicknames.CheckAvailable(name, result =>
            {
                if (this == null) return; // 창이 이미 닫혔어요
                busy = false;
                // 기다리는 동안 이름을 고쳤으면 이 결과는 버려요
                if (NicknameFilter.DuplicateKey(input.text) != NicknameFilter.DuplicateKey(name))
                {
                    checkedName = null;
                    SetResult("이름이 바뀌었어요. [중복확인] 을 다시 눌러 주세요.", Color.white);
                }
                else if (result.Ok)
                {
                    checkedName = result.name;
                    SetResult("'" + result.name + "' 은(는) " + result.Message, OkColor);
                }
                else
                {
                    checkedName = null;
                    SetResult(result.Message, ErrorColor);
                }
                RefreshButtons();
            });
        }

        void OnStartClicked()
        {
            if (busy || checkedName == null) return;
            busy = true;
            RefreshButtons();
            string name = checkedName;
            game.Nicknames.Register(name, result =>
            {
                if (this == null) return;
                busy = false;
                if (!result.Ok)
                {
                    // 확인과 등록 사이에 다른 사람이 먼저 가져갔을 수 있어요 (서버가 생긴 뒤)
                    checkedName = null;
                    SetResult(result.Message, ErrorColor);
                    RefreshButtons();
                    return;
                }
                game.SetNickname(result.name);
                game.UI.Toast("환영해요, " + result.name + " 님!", Theme.StarYellow);
                Destroy(gameObject);
            });
        }

        void SetResult(string message, Color color)
        {
            resultText.text = message;
            resultText.color = color;
        }

        void RefreshButtons()
        {
            if (checkButton == null) return;
            checkButton.interactable = !busy;
            checkLabel.text = busy ? "확인 중" : "중복확인";
            bool ready = !busy && checkedName != null;
            startButton.interactable = ready;
            startImage.color = ready ? Theme.Green : Theme.Locked;
        }
    }
}
