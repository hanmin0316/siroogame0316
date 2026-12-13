using System.Collections.Generic;
using System.Text;
using IdleGacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 설정 창 (오른쪽 위 [설정] 버튼).
    ///   위: 배경음 / 효과음 크기 조절 (맨 왼쪽 = 꺼짐)
    ///   아래: 푸시 알림 켜기·끄기, 공지사항, 도움말, 게임 방법, 언어 설정, 쿠폰 등록,
    ///         계정 (회원번호·구글/애플 연동·계정 탈퇴), 약관 및 정책 (약관·방침·환불·라이선스, 광고성 알림 동의)
    /// 공지·쿠폰·푸시는 GameManager 의 Notices / Coupons / Push 를 통해서만 써요.
    /// 지금은 서버 없이 게임 안 데이터로 돌고, 서버가 생기면 그쪽만 바꿔 끼우면 이 창은 그대로예요.
    /// 글자는 Loc.T(...) 로 꺼내요 (언어를 늘릴 때 Localization.cs 만 채우면 돼요).
    /// </summary>
    public class SettingsPopup : MonoBehaviour
    {
        GameManager game;
        RectTransform root;
        Text bgmValue, sfxValue, pushLabel;
        Image pushImage;
        float lastSfxPreview;
        RectTransform subWindow; // 공지사항·도움말 같은 작은 창 (한 번에 하나)

        public static SettingsPopup Open(GameManager game, RectTransform canvasRoot)
        {
            var dim = UIFactory.Stretch("SettingsPopup", canvasRoot);
            UIFactory.Panel(dim, Theme.Dim); // 뒤쪽 클릭 막기
            var popup = dim.gameObject.AddComponent<SettingsPopup>();
            popup.game = game;
            popup.root = dim;
            popup.Build();
            return popup;
        }

        /// <summary>창 닫기. 소리 크기는 이때 한 번에 저장해요.</summary>
        public void Close()
        {
            if (game != null) game.SaveNow();
            Destroy(gameObject);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && game != null) game.SaveNow();
        }

        // ---------- 본 창 ----------

        void Build()
        {
            var box = UIFactory.Rect("Box", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480, -760), new Vector2(480, 760));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.ComicDecor(box);

            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -130), new Vector2(-30, -24)),
                Loc.T("settings.title"), 64, TextAnchor.MiddleCenter, Color.white);

            // 소리 카드
            var sound = UIFactory.Rect("Sound", box, new Vector2(0, 1), Vector2.one, new Vector2(40, -440), new Vector2(-40, -150));
            UIFactory.RoundPanel(sound, Theme.PopupRow);
            bgmValue = VolumeRow(sound, 0.5f, 1f, Loc.T("settings.bgm"), game.Save.bgmVolume, OnBgmChanged);
            sfxValue = VolumeRow(sound, 0f, 0.5f, Loc.T("settings.sfx"), game.Save.sfxVolume, OnSfxChanged);

            // 아래 목록: 푸시 알림 + 메뉴 7개
            const float rowH = 92f, gap = 10f;
            float top = -470f;
            var push = MenuRow(box, top, rowH, Loc.T("settings.push"), null, TogglePush);
            var pushToggle = UIFactory.Rect("Toggle", push, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-230, -42), new Vector2(-24, 42));
            pushImage = UIFactory.Panel(pushToggle, Theme.Green);
            pushImage.sprite = SpriteFactory.ComicButton;
            pushImage.type = Image.Type.Sliced;
            pushImage.raycastTarget = false;
            pushLabel = UIFactory.TitleLabel(UIFactory.Rect("Label", pushToggle, Vector2.zero, Vector2.one, new Vector2(6, 10), new Vector2(-10, -4)),
                "", 36, TextAnchor.MiddleCenter, Color.white);
            RefreshPush();

            top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.notice"), ">", OpenNotices); top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.help"), ">", () => OpenText(Loc.T("settings.help"), Loc.T("help.body"))); top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.howto"), ">", () => OpenText(Loc.T("settings.howto"), Loc.T("howto.body"))); top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.language"), Loc.NativeName(Loc.Current) + "  >", OpenLanguage); top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.coupon"), ">", OpenCoupon); top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.account"), ">", OpenAccount); top -= rowH + gap;
            MenuRow(box, top, rowH, Loc.T("settings.legal"), ">", OpenLegal);

            UIFactory.Label(UIFactory.Rect("Version", box, Vector2.zero, new Vector2(1, 0), new Vector2(40, 150), new Vector2(-40, 196)),
                Loc.T("settings.version") + " " + Application.version, 26, TextAnchor.MiddleCenter, Theme.CreamDeep);

            UIFactory.CreateButton(UIFactory.Rect("Close", box, new Vector2(0.3f, 0), new Vector2(0.7f, 0), new Vector2(0, 34), new Vector2(0, 140)),
                Loc.T("common.close"), 46, Theme.Locked, Close, out _);
        }

        /// <summary>소리 한 줄: 이름 / 조절기 / 몇 %.</summary>
        Text VolumeRow(RectTransform parent, float yMin, float yMax, string label, float value, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var row = UIFactory.Rect(label, parent, new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(28, 6), new Vector2(-28, -6));
            UIFactory.TitleLabel(UIFactory.Rect("Name", row, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(170, 0)),
                label, 42, TextAnchor.MiddleLeft, Color.white);
            var valueText = UIFactory.TitleLabel(UIFactory.Rect("Value", row, new Vector2(1, 0), Vector2.one, new Vector2(-150, 0), Vector2.zero),
                "", 38, TextAnchor.MiddleRight, Color.white);

            var slider = BuildSlider(UIFactory.Rect("Slider", row, Vector2.zero, Vector2.one, new Vector2(180, 0), new Vector2(-165, 0)));
            slider.SetValueWithoutNotify(value);
            valueText.text = VolumeText(value);
            slider.onValueChanged.AddListener(v =>
            {
                valueText.text = VolumeText(v);
                onChanged(v);
            });
            return valueText;
        }

        static string VolumeText(float v)
        {
            return v <= 0.001f ? Loc.T("settings.off") : Mathf.RoundToInt(v * 100f) + "%";
        }

        /// <summary>코믹 스타일 조절기: 진한 홈 + 노란 채움 + 흰 동그라미 손잡이.</summary>
        static Slider BuildSlider(RectTransform rt)
        {
            var track = UIFactory.Rect("Track", rt, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -16), new Vector2(0, 16));
            var trackImage = UIFactory.Panel(track, Theme.Outline);
            trackImage.sprite = SpriteFactory.RoundedPanel;
            trackImage.type = Image.Type.Sliced;

            // 홈 전체(위아래로 넉넉히)를 눌러도 움직이도록 투명한 판을 깔아요
            var hit = UIFactory.Panel(UIFactory.Stretch("Hit", rt), new Color(0, 0, 0, 0));
            hit.transform.SetAsFirstSibling();

            var fillArea = UIFactory.Rect("FillArea", rt, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(5, -11), new Vector2(-5, 11));
            var fill = UIFactory.Rect("Fill", fillArea, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
            var fillImage = UIFactory.Panel(fill, Theme.StarYellow);
            fillImage.sprite = SpriteFactory.RoundedPanel;
            fillImage.type = Image.Type.Sliced;
            fillImage.raycastTarget = false;

            var handleArea = UIFactory.Rect("HandleArea", rt, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-30, 0));
            var handle = UIFactory.Rect("Handle", handleArea, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
            handle.sizeDelta = new Vector2(64, 0);
            var handleImage = UIFactory.Panel(handle, Color.white);
            handleImage.sprite = SpriteFactory.OutlinedCircle;
            handleImage.preserveAspect = true;

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            return slider;
        }

        void OnBgmChanged(float v)
        {
            if (game.Audio != null) game.Audio.SetMusicLevel(v);
            else game.Save.bgmVolume = v;
        }

        void OnSfxChanged(float v)
        {
            if (game.Audio != null) game.Audio.SetSfxLevel(v);
            else game.Save.sfxVolume = v;
            // 크기를 바로 들어 볼 수 있게 가끔 효과음을 틀어요
            if (Time.unscaledTime - lastSfxPreview > 0.18f)
            {
                lastSfxPreview = Time.unscaledTime;
                AudioManager.Sfx("hit", 1f, 0f);
            }
        }

        /// <summary>목록 한 줄 (누르면 onClick). right 는 오른쪽 끝 글자 (null 이면 없음).</summary>
        RectTransform MenuRow(RectTransform box, float top, float height, string label, string right, UnityEngine.Events.UnityAction onClick)
        {
            var row = UIFactory.Rect(label, box, new Vector2(0, 1), Vector2.one, new Vector2(40, top - height), new Vector2(-40, top));
            var img = UIFactory.RoundPanel(row, Theme.Cream);
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            UIFactory.TitleLabel(UIFactory.Rect("Label", row, Vector2.zero, Vector2.one, new Vector2(34, 6), new Vector2(-34, 0)),
                label, 42, TextAnchor.MiddleLeft, Theme.Outline);
            if (right != null)
            {
                UIFactory.TitleLabel(UIFactory.Rect("Right", row, Vector2.zero, Vector2.one, new Vector2(34, 6), new Vector2(-40, 0)),
                    right, 38, TextAnchor.MiddleRight, Theme.InkSoft);
            }
            return row;
        }

        // ---------- 푸시 알림 ----------

        void TogglePush()
        {
            bool on = !game.Save.pushEnabled;
            game.SetPushEnabled(on);
            RefreshPush();
            game.UI.Toast(Loc.T(on ? "settings.push.on" : "settings.push.off"), Color.white);
        }

        void RefreshPush()
        {
            bool on = game.Save.pushEnabled;
            pushLabel.text = Loc.T(on ? "settings.on" : "settings.off");
            pushImage.color = on ? Theme.Green : Theme.Locked;
        }

        // ---------- 작은 창들 ----------

        /// <summary>설정 창 위에 뜨는 작은 창의 틀 (제목 + 닫기). 안쪽 칸을 돌려줘요.</summary>
        RectTransform OpenWindow(string title, float halfHeight)
        {
            CloseWindow();
            var dim = UIFactory.Stretch("Window", root);
            subWindow = dim;
            UIFactory.Panel(dim, Theme.Dim);

            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-470, -halfHeight), new Vector2(470, halfHeight));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -124), new Vector2(-30, -22)),
                title, 56, TextAnchor.MiddleCenter, Color.white);
            UIFactory.CreateButton(UIFactory.Rect("Close", box, new Vector2(0.3f, 0), new Vector2(0.7f, 0), new Vector2(0, 30), new Vector2(0, 132)),
                Loc.T("common.close"), 44, Theme.Locked, CloseWindow, out _);
            return UIFactory.Rect("Body", box, Vector2.zero, Vector2.one, new Vector2(36, 156), new Vector2(-36, -134));
        }

        void CloseWindow()
        {
            if (subWindow != null) Destroy(subWindow.gameObject);
            subWindow = null;
        }

        /// <summary>긴 글을 위아래로 밀어 볼 수 있는 칸에 넣어요. 글자를 돌려줘요.</summary>
        static Text ScrollText(RectTransform area, string text)
        {
            var view = UIFactory.Stretch("View", area);
            var bg = UIFactory.Panel(view, Theme.PopupRow);
            bg.sprite = SpriteFactory.RoundedPanel;
            bg.type = Image.Type.Sliced;
            view.gameObject.AddComponent<RectMask2D>();

            var content = UIFactory.Rect("Content", view, new Vector2(0, 1), Vector2.one, new Vector2(28, 0), new Vector2(-28, 0));
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = new Vector2(0, -24);
            var label = UIFactory.Label(content, text, 32, TextAnchor.UpperLeft, Color.white);
            label.supportRichText = true;
            label.lineSpacing = 1.1f;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            // 아래 여백 (마지막 줄이 끝에 딱 붙지 않게)
            label.text = text + "\n ";

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return label;
        }

        void OpenText(string title, string body)
        {
            ScrollText(OpenWindow(title, 760), body);
        }

        // ---------- 공지사항 ----------

        void OpenNotices()
        {
            var label = ScrollText(OpenWindow(Loc.T("settings.notice"), 760), Loc.T("notice.loading"));
            var window = subWindow;
            game.Notices.Fetch(list =>
            {
                if (label == null || subWindow != window) return; // 그사이 창을 닫았어요
                label.text = NoticeText(list) + "\n ";
            });
        }

        static string NoticeText(List<Notice> list)
        {
            if (list == null) return Loc.T("notice.error");
            if (list.Count == 0) return Loc.T("notice.empty");
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                var n = list[i];
                if (i > 0) sb.Append("\n<color=#ffd2b8>- - - - - - - - - - - -</color>\n\n");
                if (n.important) sb.Append("<color=#ffe04a>[중요]</color> ");
                sb.Append("<b>").Append(n.title).Append("</b>\n");
                if (!string.IsNullOrEmpty(n.date)) sb.Append("<size=26><color=#ffd2b8>").Append(n.date).Append("</color></size>\n");
                sb.Append(n.body).Append('\n');
            }
            return sb.ToString();
        }

        // ---------- 언어 설정 ----------

        void OpenLanguage()
        {
            var body = OpenWindow(Loc.T("settings.language"), 420);
            UIFactory.Label(UIFactory.Rect("Desc", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -70), Vector2.zero),
                Loc.T("language.desc"), 32, TextAnchor.MiddleCenter, Color.white);

            float top = -90f;
            foreach (var lang in Loc.Languages)
            {
                var code = lang.code;
                bool current = code == Loc.Current;
                string label = lang.nativeName + (current ? "  (" + Loc.T("language.current") + ")" : !lang.available ? "  (" + Loc.T("common.soon") + ")" : "");
                Color color = current ? Theme.Green : lang.available ? Theme.Blue : Theme.Locked;
                var rt = UIFactory.Rect(code, body, new Vector2(0, 1), Vector2.one, new Vector2(20, top - 110), new Vector2(-20, top));
                UIFactory.CreateButton(rt, label, 40, color, () => OnLanguageClicked(code), out _);
                top -= 126f;
            }
        }

        void OnLanguageClicked(string code)
        {
            if (code == Loc.Current) { CloseWindow(); return; }
            if (!Loc.IsAvailable(code))
            {
                game.UI.Toast(Loc.T("language.soon"), Color.white);
                return;
            }
            game.SetLanguage(code);
            game.UI.Toast(Loc.T("language.changed"), Color.white);
            game.UI.OpenSettings(); // 새 언어로 다시 그려요
        }

        // ---------- 계정 연동 (구글·애플) ----------

        void OpenAccount()
        {
            var body = OpenWindow(Loc.T("settings.account"), 700);
            var window = subWindow;
            var account = game.Backend.Account;

            var status = UIFactory.Label(UIFactory.Rect("Status", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -80), Vector2.zero),
                Loc.T("account.checking"), 36, TextAnchor.MiddleCenter, Theme.StarYellow);
            status.supportRichText = true;

            // 회원번호(PID): 문의·환불 때 알려 주는 번호. 눌러서 복사해요.
            var pidRow = UIFactory.Rect("Pid", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -190), new Vector2(0, -92));
            UIFactory.RoundPanel(pidRow, Theme.Cream);
            var pidText = UIFactory.Label(UIFactory.Rect("Text", pidRow, Vector2.zero, Vector2.one, new Vector2(24, 4), new Vector2(-190, -4)),
                "", 28, TextAnchor.MiddleLeft, Theme.Outline);
            pidText.supportRichText = true;
            void ShowPid()
            {
                string pid = game.Backend.PlayerId;
                pidText.text = Loc.T("account.pid") + "\n<b>" + (string.IsNullOrEmpty(pid) ? Loc.T("account.pid.none") : pid) + "</b>";
            }
            ShowPid();
            UIFactory.CreateButton(UIFactory.Rect("Copy", pidRow, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-176, -40), new Vector2(-14, 40)),
                Loc.T("account.copy"), 32, Theme.Blue, () =>
                {
                    string pid = game.Backend.PlayerId;
                    if (string.IsNullOrEmpty(pid)) { game.UI.Toast(Loc.T("account.pid.none"), Color.white); return; }
                    GUIUtility.systemCopyBuffer = pid;
                    game.UI.Toast(Loc.T("account.copied"), Color.white);
                }, out _);

            UIFactory.Label(UIFactory.Rect("Desc", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -380), new Vector2(0, -200)),
                Loc.T("account.desc"), 28, TextAnchor.MiddleCenter, Color.white);
            var result = UIFactory.Label(UIFactory.Rect("Result", body, Vector2.zero, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 150)),
                "", 28, TextAnchor.MiddleCenter, Theme.StarYellow);

            // 계정 탈퇴 (서버가 없어도 이 기기 데이터를 지울 수 있어요)
            UIFactory.CreateButton(UIFactory.Rect("Delete", body, new Vector2(0.25f, 1), new Vector2(0.75f, 1), new Vector2(0, -780), new Vector2(0, -686)),
                Loc.T("account.delete"), 36, Theme.ComicRed, OpenDeleteAccount, out _);

            if (!account.ServerReady)
            {
                status.text = Loc.T("account.guest");
                UIFactory.Label(UIFactory.Rect("NoServer", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -520), new Vector2(0, -400)),
                    Loc.T("account.noserver"), 30, TextAnchor.MiddleCenter, Theme.CreamDeep);
                return;
            }
            account.LinkedNames(names =>
            {
                if (subWindow != window || status == null) return;
                ShowPid(); // 로그인이 끝나 서버 회원번호가 생겼을 수 있어요
                if (names == null) status.text = Loc.T("account.error");
                else if (names.Count == 0) status.text = Loc.T("account.guest");
                else status.text = string.Join(" · ", names) + " " + Loc.T("account.linked");
            });

            float y = -400f;
            bool busy = false;
            foreach (var login in account.Logins)
            {
                var l = login;
                var rect = UIFactory.Rect(l.DisplayName, body, new Vector2(0.1f, 1), new Vector2(0.9f, 1), new Vector2(0, y - 110), new Vector2(0, y));
                y -= 130f;
                UIFactory.CreateButton(rect, l.DisplayName + " " + Loc.T("account.link"), 40, l.Available ? Theme.Orange : Theme.Locked, () =>
                {
                    if (busy) return;
                    if (!l.Available) { result.text = l.UnavailableReason; return; }
                    busy = true;
                    result.text = Loc.T("account.working");
                    account.Link(l, (outcome, error) =>
                    {
                        if (subWindow != window || result == null) return;
                        busy = false;
                        if (outcome == AccountService.Outcome.Linked)
                        {
                            result.text = "";
                            status.text = l.DisplayName + " " + Loc.T("account.linked");
                            game.UI.Toast(l.DisplayName + " " + Loc.T("account.linkdone"), Theme.StarYellow);
                        }
                        else if (outcome == AccountService.Outcome.NeedsSwitch) AskSwitch(l);
                        else result.text = error ?? Loc.T("account.error");
                    });
                }, out _);
            }
        }

        /// <summary>그 구글·애플 계정에 다른 기기의 진행이 있을 때: 불러올지 물어봐요.</summary>
        void AskSwitch(IExternalLogin login)
        {
            var body = OpenWindow(Loc.T("settings.account"), 460);
            var window = subWindow;
            UIFactory.Label(UIFactory.Rect("Ask", body, new Vector2(0, 0.35f), Vector2.one, Vector2.zero, Vector2.zero),
                login.DisplayName + " " + Loc.T("account.switch.ask"), 32, TextAnchor.MiddleCenter, Color.white);
            var result = UIFactory.Label(UIFactory.Rect("Result", body, Vector2.zero, new Vector2(1, 0.12f), Vector2.zero, Vector2.zero),
                "", 28, TextAnchor.MiddleCenter, Theme.StarYellow);
            bool busy = false;
            UIFactory.CreateButton(UIFactory.Rect("Load", body, new Vector2(0.05f, 0.14f), new Vector2(0.48f, 0.32f), Vector2.zero, Vector2.zero),
                Loc.T("account.switch.yes"), 40, Theme.Orange, () =>
                {
                    if (busy) return;
                    busy = true;
                    result.text = Loc.T("account.working");
                    game.Backend.Account.SwitchAndLoad(login, error =>
                    {
                        if (error == null) return; // 게임이 다시 시작돼요
                        if (subWindow != window || result == null) return;
                        busy = false;
                        result.text = error;
                    });
                }, out _);
            UIFactory.CreateButton(UIFactory.Rect("Cancel", body, new Vector2(0.52f, 0.14f), new Vector2(0.95f, 0.32f), Vector2.zero, Vector2.zero),
                Loc.T("account.switch.no"), 40, Theme.Locked, OpenAccount, out _);
        }

        // ---------- 계정 탈퇴 ----------

        /// <summary>
        /// 계정 탈퇴 확인 창. 무엇이 지워지는지 보여 주고, "탈퇴" 를 직접 써야 [탈퇴하기] 가 켜져요 (실수로 누르지 않게).
        /// 지우는 일은 <see cref="AccountService.DeleteAccount"/> 가 해요. 성공하면 게임이 처음(동의 화면)부터 다시 시작돼요.
        /// </summary>
        void OpenDeleteAccount()
        {
            var body = OpenWindow(Loc.T("account.delete"), 720);
            var window = subWindow;
            var warn = UIFactory.Label(UIFactory.Rect("Warn", body, new Vector2(0, 1), Vector2.one, new Vector2(10, -560), new Vector2(-10, 0)),
                Loc.T("account.delete.warn"), 30, TextAnchor.MiddleLeft, Color.white);
            warn.supportRichText = true;

            var input = BuildInput(UIFactory.Rect("Input", body, new Vector2(0.15f, 1), new Vector2(0.85f, 1), new Vector2(0, -690), new Vector2(0, -580)));
            input.contentType = InputField.ContentType.Standard;
            input.characterLimit = 8;
            input.placeholder.GetComponent<Text>().text = Loc.T("account.delete.placeholder");

            var result = UIFactory.Label(UIFactory.Rect("Result", body, Vector2.zero, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 110)),
                "", 28, TextAnchor.MiddleCenter, Theme.StarYellow);

            bool busy = false;
            Button confirm = null;
            Image confirmImage = null;
            void Refresh()
            {
                bool ready = !busy && input.text.Trim() == Loc.T("account.delete.word");
                confirm.interactable = ready;
                confirmImage.color = ready ? Theme.ComicRed : Theme.Locked;
            }
            confirm = UIFactory.CreateButton(UIFactory.Rect("Confirm", body, new Vector2(0.05f, 0), new Vector2(0.48f, 0), new Vector2(0, 120), new Vector2(0, 226)),
                Loc.T("account.delete.confirm"), 38, Theme.ComicRed, () =>
                {
                    if (busy || input.text.Trim() != Loc.T("account.delete.word")) return;
                    busy = true;
                    Refresh();
                    result.text = Loc.T("account.delete.working");
                    game.Backend.Account.DeleteAccount(error =>
                    {
                        if (subWindow != window || result == null) return;
                        busy = false;
                        Refresh();
                        result.text = error ?? "";
                    });
                }, out _);
            confirmImage = confirm.GetComponent<Image>();
            UIFactory.CreateButton(UIFactory.Rect("Cancel", body, new Vector2(0.52f, 0), new Vector2(0.95f, 0), new Vector2(0, 120), new Vector2(0, 226)),
                Loc.T("account.switch.no"), 38, Theme.Locked, OpenAccount, out _);
            input.onValueChanged.AddListener(_ => Refresh());
            Refresh();
        }

        // ---------- 약관 및 정책 ----------

        /// <summary>약관·개인정보처리방침·환불정책·라이선스 보기 + 광고성 알림 동의 켜기/끄기 + 동의한 날짜.</summary>
        void OpenLegal()
        {
            var body = OpenWindow(Loc.T("settings.legal"), 660);
            string[] docs = { LegalDocs.Terms, LegalDocs.Privacy, LegalDocs.Refund, LegalDocs.Licenses };
            float top = 0f;
            foreach (var id in docs)
            {
                string doc = id;
                MenuRowIn(body, top, 96f, LegalDocs.Title(doc), ">", () => LegalDocs.Open(root, doc));
                top -= 108f;
            }

            // 광고성 알림 (선택 동의): 켜고 끌 때마다 날짜를 알려 줘요
            top -= 12f;
            Text toggleLabel = null;
            Image toggleImage = null;
            Text dateText = null;
            void RefreshMarketing()
            {
                bool on = Consent.MarketingPush;
                toggleLabel.text = Loc.T(on ? "settings.on" : "settings.off");
                toggleImage.color = on ? Theme.Green : Theme.Locked;
                string at = Consent.MarketingPushAt;
                dateText.text = (string.IsNullOrEmpty(Consent.AcceptedAt) ? "" : Loc.T("legal.agreed") + " " + Consent.AcceptedAt + " (" + Consent.PolicyVersion + ")")
                    + (string.IsNullOrEmpty(at) ? "" : "\n" + Loc.T(on ? "legal.marketing.on" : "legal.marketing.off") + " " + at);
            }
            var row = MenuRowIn(body, top, 110f, Loc.T("legal.marketing"), null, () =>
            {
                bool on = !Consent.MarketingPush;
                string at = Consent.SetMarketingPush(on);
                RefreshMarketing();
                game.UI.Toast(at.Substring(0, 10) + " " + Loc.T(on ? "legal.marketing.on" : "legal.marketing.off"), Color.white);
            });
            var toggle = UIFactory.Rect("Toggle", row, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-200, -40), new Vector2(-20, 40));
            toggleImage = UIFactory.Panel(toggle, Theme.Green);
            toggleImage.sprite = SpriteFactory.ComicButton;
            toggleImage.type = Image.Type.Sliced;
            toggleImage.raycastTarget = false;
            toggleLabel = UIFactory.TitleLabel(UIFactory.Rect("Label", toggle, Vector2.zero, Vector2.one, new Vector2(6, 10), new Vector2(-10, -4)),
                "", 34, TextAnchor.MiddleCenter, Color.white);
            dateText = UIFactory.Label(UIFactory.Rect("Dates", body, new Vector2(0, 1), Vector2.one, new Vector2(0, top - 250), new Vector2(0, top - 120)),
                "", 26, TextAnchor.UpperCenter, Theme.CreamDeep);
            RefreshMarketing();
        }

        /// <summary>작은 창 안의 목록 한 줄 (MenuRow 와 같은 모양, 여백만 작게).</summary>
        RectTransform MenuRowIn(RectTransform body, float top, float height, string label, string right, UnityEngine.Events.UnityAction onClick)
        {
            var row = UIFactory.Rect(label, body, new Vector2(0, 1), Vector2.one, new Vector2(0, top - height), new Vector2(0, top));
            var img = UIFactory.RoundPanel(row, Theme.Cream);
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(onClick);
            UIFactory.TitleLabel(UIFactory.Rect("Label", row, Vector2.zero, Vector2.one, new Vector2(30, 6), new Vector2(-30, 0)),
                label, 38, TextAnchor.MiddleLeft, Theme.Outline);
            if (right != null)
                UIFactory.TitleLabel(UIFactory.Rect("Right", row, Vector2.zero, Vector2.one, new Vector2(30, 6), new Vector2(-36, 0)),
                    right, 36, TextAnchor.MiddleRight, Theme.InkSoft);
            return row;
        }

        // ---------- 쿠폰 등록 ----------

        void OpenCoupon()
        {
            var body = OpenWindow(Loc.T("settings.coupon"), 460);
            UIFactory.Label(UIFactory.Rect("Desc", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -110), Vector2.zero),
                Loc.T("coupon.desc"), 30, TextAnchor.MiddleCenter, Color.white);

            var row = UIFactory.Rect("Row", body, new Vector2(0, 1), Vector2.one, new Vector2(0, -250), new Vector2(0, -130));
            var input = BuildInput(UIFactory.Rect("Input", row, Vector2.zero, new Vector2(0.68f, 1f), Vector2.zero, new Vector2(-10, 0)));
            Text submitLabel = null;
            var result = UIFactory.Label(UIFactory.Rect("Result", body, Vector2.zero, new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, -260)),
                "", 32, TextAnchor.MiddleCenter, Color.white);
            result.supportRichText = true;

            bool busy = false;
            var window = subWindow;
            Button submit = null;
            submit = UIFactory.CreateButton(UIFactory.Rect("Submit", row, new Vector2(0.68f, 0f), Vector2.one, new Vector2(10, 0), Vector2.zero),
                Loc.T("coupon.submit"), 42, Theme.Orange, () =>
                {
                    if (busy) return;
                    busy = true;
                    submit.interactable = false;
                    submitLabel.text = Loc.T("coupon.busy");
                    game.Coupons.Redeem(input.text, r =>
                    {
                        if (subWindow != window || result == null) return; // 창이 이미 닫혔어요
                        busy = false;
                        submit.interactable = true;
                        submitLabel.text = Loc.T("coupon.submit");
                        result.text = CouponMessage(r);
                        result.color = r.Ok ? Theme.Hex(0x9DFFB0) : Theme.StarYellow;
                        if (r.Ok)
                        {
                            input.text = "";
                            game.UI.Toast(Loc.T("coupon.ok"), Theme.StarYellow);
                        }
                    });
                }, out submitLabel);
        }

        static string CouponMessage(CouponResult r)
        {
            switch (r.status)
            {
                case CouponStatus.Ok:
                    var sb = new StringBuilder(Loc.T("coupon.ok"));
                    if (r.gold > 0) sb.Append("\n").Append(Loc.T("reward.gold")).Append(" +").Append(NumberFormat.Short(r.gold));
                    if (r.diamonds > 0) sb.Append("\n").Append(Loc.T("reward.diamond")).Append(" +").Append(NumberFormat.Short(r.diamonds));
                    return sb.ToString();
                case CouponStatus.Empty: return Loc.T("coupon.empty");
                case CouponStatus.NotFound: return Loc.T("coupon.notfound");
                case CouponStatus.Expired: return Loc.T("coupon.expired");
                case CouponStatus.NotStarted: return Loc.T("coupon.notstarted");
                case CouponStatus.AlreadyUsed: return Loc.T("coupon.used");
                default: return Loc.T("coupon.error");
            }
        }

        static InputField BuildInput(RectTransform rt)
        {
            var bg = UIFactory.Panel(rt, Theme.Cream);
            bg.sprite = SpriteFactory.ComicButton;
            bg.type = Image.Type.Sliced;

            var text = UIFactory.Label(UIFactory.Rect("Text", rt, Vector2.zero, Vector2.one, new Vector2(26, 14), new Vector2(-20, -8)),
                "", 40, TextAnchor.MiddleLeft, Theme.Outline);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var placeholder = UIFactory.Label(UIFactory.Rect("Placeholder", rt, Vector2.zero, Vector2.one, new Vector2(26, 14), new Vector2(-20, -8)),
                Loc.T("coupon.placeholder"), 36, TextAnchor.MiddleLeft, Theme.InkSoft);
            placeholder.fontStyle = FontStyle.Italic;

            var field = rt.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = InputField.ContentType.Alphanumeric;
            field.characterLimit = 24;
            return field;
        }
    }
}
