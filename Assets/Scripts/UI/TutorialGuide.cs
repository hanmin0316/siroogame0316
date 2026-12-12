using System.Collections.Generic;
using IdleGacha.Core;
using IdleGacha.Data;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 첫 플레이 튜토리얼. 닉네임을 정한 뒤 한 번만 나와요.
    /// 화면을 어둡게 하고 설명할 버튼만 밝게 빛내면서, 말풍선으로 짧게 알려 줘요.
    ///  - 단계 목록은 <see cref="TutorialSteps"/> 에 있어요 (여기는 보여 주는 일만 해요).
    ///  - [건너뛰기] 를 두 번 누르면 바로 끝나요.
    ///  - 진행은 저장돼서 중간에 앱을 꺼도 가까운 단계부터 이어서 해요. 끝내거나 건너뛰면 다시 안 나와요.
    /// 다른 화면 코드를 고치지 않으려고 UI 를 이름으로 찾아요. 그래서 버튼 이름을 바꾸면 TutorialSteps 경로도 같이 바꿔 주세요.
    /// </summary>
    public class TutorialGuide : MonoBehaviour
    {
        const float StartDelay = 0.8f;      // 막는 창이 모두 닫히고 이만큼 뒤에 시작해요
        const float MissingTimeout = 2.5f;  // 빛낼 UI 를 이만큼 못 찾으면 그 단계는 건너뛰어요
        const float TapGuard = 0.35f;       // 단계가 바뀐 직전 터치로 넘어가 버리지 않게
        const float HolePadding = 14f;
        const float BubbleHeight = 330f;
        const float BubbleGap = 40f;
        const string GuideHeroId = "priest"; // 말풍선의 안내 캐릭터

        GameManager game;
        RectTransform canvasRoot;
        List<TutorialStep> steps;
        int index = -1;
        bool running;
        float readyTimer = -1f;

        // 지금 단계
        RectTransform target;
        Button pressTarget;
        float stepTime;
        float missingTime;

        // 화면
        RectTransform overlay;
        readonly RectTransform[] blockers = new RectTransform[4];
        readonly RectTransform[] frame = new RectTransform[4];
        readonly Image[] frameImages = new Image[4];
        RectTransform pointer;
        RectTransform tapCatcher;
        RectTransform bubble;
        Text bubbleText, hintText, counterText;
        Text skipLabel;
        float skipArmed; // 건너뛰기 한 번 누른 뒤 남은 확인 시간

        static readonly Color DimColor = new Color(0.08f, 0.05f, 0.1f, 0.72f);
        static readonly Color FrameColor = Theme.StarYellow;

        /// <summary>UIManager 가 화면을 다 만든 뒤 불러요. 이미 끝냈으면 아무것도 안 해요.</summary>
        public static TutorialGuide Attach(GameManager game, RectTransform canvasRoot)
        {
            if (game.Save.tutorialDone) return null;
            var guide = new GameObject("TutorialGuide").AddComponent<TutorialGuide>();
            guide.transform.SetParent(canvasRoot.parent, false);
            guide.game = game;
            guide.canvasRoot = canvasRoot;
            guide.steps = TutorialSteps.Default();
            return guide;
        }

        void Update()
        {
            if (game == null || game.Save == null) return;
            if (!running)
            {
                WaitForStart();
                return;
            }
            if (skipArmed > 0f)
            {
                skipArmed -= Time.unscaledDeltaTime;
                if (skipArmed <= 0f) skipLabel.text = "건너뛰기";
            }
            UpdateStep();
        }

        // ---------- 시작 ----------

        /// <summary>닉네임 창, 방치 보상 창 같은 다른 창이 다 닫히면 시작해요.</summary>
        void WaitForStart()
        {
            if (game.Save.tutorialDone) { Destroy(gameObject); return; }
            bool blocked = game.NeedsNickname || HasOpenPopup();
            if (blocked) { readyTimer = -1f; return; }
            if (readyTimer < 0f) readyTimer = StartDelay;
            readyTimer -= Time.unscaledDeltaTime;
            if (readyTimer > 0f) return;

            running = true;
            Build();
            GoTo(ResumeIndex());
        }

        bool HasOpenPopup()
        {
            foreach (Transform child in canvasRoot)
            {
                if (child.gameObject.activeInHierarchy && child.name.EndsWith("Popup")) return true;
            }
            return false;
        }

        /// <summary>저장된 단계부터. 창이 열려 있어야 하는 단계였으면 그 앞의 이어하기 단계로 돌아가요.</summary>
        int ResumeIndex()
        {
            string saved = game.Save.tutorialStep;
            if (string.IsNullOrEmpty(saved)) return 0;
            int at = steps.FindIndex(s => s.id == saved);
            if (at < 0) return 0;
            while (at > 0 && !steps[at].resumePoint) at--;
            return at;
        }

        // ---------- 단계 ----------

        void GoTo(int next)
        {
            ClearPressTarget();
            target = null;
            missingTime = 0f;
            stepTime = 0f;

            // 건너뛸 단계는 건너뛰어요 (이미 열린 칸 등)
            while (next < steps.Count && ShouldSkip(steps[next])) next++;
            index = next;
            if (index >= steps.Count)
            {
                Finish(false);
                return;
            }

            var step = steps[index];
            if (step.resumePoint)
            {
                game.Save.tutorialStep = step.id;
                game.SaveNow();
            }
            bubbleText.text = step.text.Replace("{nickname}", string.IsNullOrEmpty(game.Save.nickname) ? "용사" : game.Save.nickname);
            counterText.text = (index + 1) + " / " + steps.Count;
            bool last = index == steps.Count - 1;
            hintText.text = step.action == TutorialAction.Press && !string.IsNullOrEmpty(step.target)
                ? "빛나는 버튼을 눌러 보세요!"
                : last ? "눌러서 시작하기 ▶" : "화면을 눌러 계속 ▶";
            UpdateStep();
        }

        bool ShouldSkip(TutorialStep step)
        {
            if (string.IsNullOrEmpty(step.skipIfActive)) return false;
            var t = Find(step.skipIfActive);
            return t != null && t.gameObject.activeInHierarchy;
        }

        void UpdateStep()
        {
            if (index < 0 || index >= steps.Count) return;
            var step = steps[index];
            stepTime += Time.unscaledDeltaTime;

            // 빛낼 UI 찾기 (창이 막 열리는 중일 수도 있어서 매번 확인해요)
            bool wantsTarget = !string.IsNullOrEmpty(step.target);
            if (wantsTarget && (target == null || !target.gameObject.activeInHierarchy))
            {
                ClearPressTarget();
                target = Find(step.target);
                if (target != null && !target.gameObject.activeInHierarchy) target = null;
                if (target == null)
                {
                    missingTime += Time.unscaledDeltaTime;
                    if (missingTime > MissingTimeout)
                    {
                        Debug.LogWarning("튜토리얼: '" + step.target + "' 를 찾지 못해 '" + step.id + "' 단계를 건너뛰어요.");
                        GoTo(index + 1);
                        return;
                    }
                }
                else if (step.action == TutorialAction.Press)
                {
                    pressTarget = target.GetComponent<Button>();
                    if (pressTarget != null) pressTarget.onClick.AddListener(OnTargetPressed);
                }
            }

            bool press = step.action == TutorialAction.Press && pressTarget != null;
            tapCatcher.gameObject.SetActive(!press);
            Layout(wantsTarget ? target : null, step.bubble, press);
        }

        void OnTargetPressed()
        {
            ClearPressTarget();
            GoTo(index + 1);
        }

        void OnTap()
        {
            if (stepTime < TapGuard) return;
            var step = steps[index];
            // 누르기 단계인데 버튼을 아직 못 찾았으면 기다려요 (찾았는데 버튼이 아니면 그냥 넘어가요)
            if (step.action == TutorialAction.Press && !string.IsNullOrEmpty(step.target) && target == null) return;
            GoTo(index + 1);
        }

        void ClearPressTarget()
        {
            if (pressTarget != null) pressTarget.onClick.RemoveListener(OnTargetPressed);
            pressTarget = null;
        }

        void OnSkip()
        {
            if (skipArmed <= 0f)
            {
                // 실수로 누르면 다시 볼 수 없으니 한 번 더 확인해요
                skipArmed = 2.5f;
                skipLabel.text = "한 번 더 누르면 건너뛰기";
                return;
            }
            Finish(true);
        }

        void Finish(bool skipped)
        {
            ClearPressTarget();
            game.Save.tutorialDone = true;
            game.Save.tutorialStep = "";
            game.SaveNow();
            if (game.UI != null)
                game.UI.Toast(skipped ? "튜토리얼을 건너뛰었어요" : "즐거운 모험 되세요!", Theme.StarYellow);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            ClearPressTarget();
            if (overlay != null) Destroy(overlay.gameObject);
        }

        // ---------- UI 찾기 ----------

        /// <summary>"A/B/C": A 를 화면 안 어딘가에서, B 를 A 안 어딘가에서… 차례로 찾아요 (꺼진 것도 찾아요).</summary>
        RectTransform Find(string path)
        {
            Transform at = canvasRoot;
            foreach (var part in path.Split('/'))
            {
                if (part.Length == 0) continue;
                at = FindDescendant(at, part);
                if (at == null) return null;
            }
            return at as RectTransform;
        }

        static Transform FindDescendant(Transform root, string name)
        {
            var queue = new Queue<Transform>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                var t = queue.Dequeue();
                foreach (Transform child in t)
                {
                    if (child.name == name) return child;
                    queue.Enqueue(child);
                }
            }
            return null;
        }

        // ---------- 화면 만들기 ----------

        void Build()
        {
            // 모든 창보다 위에 그려지도록 따로 캔버스를 둬요
            overlay = UIFactory.Stretch("TutorialOverlay", canvasRoot);
            var canvas = overlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 500;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            // 빛나는 곳을 뺀 나머지를 어둡게 + 클릭 막기 (네 조각)
            for (int i = 0; i < 4; i++)
            {
                blockers[i] = CenterRect("Dim" + i, overlay);
                UIFactory.Panel(blockers[i], DimColor);
            }

            // 빛나는 테두리 (네 줄)
            for (int i = 0; i < 4; i++)
            {
                frame[i] = CenterRect("Frame" + i, overlay);
                frameImages[i] = UIFactory.Panel(frame[i], FrameColor);
                frameImages[i].raycastTarget = false;
            }

            // 가리키는 별 (통통 튀어요)
            pointer = CenterRect("Pointer", overlay);
            pointer.sizeDelta = new Vector2(84, 84);
            var star = pointer.gameObject.AddComponent<Image>();
            star.sprite = SpriteFactory.Star;
            star.color = FrameColor;
            star.raycastTarget = false;

            // 설명 단계: 아무 곳이나 누르면 다음 (빛나는 버튼도 이걸로 막혀요)
            tapCatcher = UIFactory.Stretch("TapCatcher", overlay);
            UIFactory.Panel(tapCatcher, new Color(0, 0, 0, 0));
            var tap = tapCatcher.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(OnTap);

            BuildBubble();
            BuildSkip();
        }

        void BuildBubble()
        {
            bubble = CenterRect("Bubble", overlay);
            bubble.sizeDelta = new Vector2(1000, BubbleHeight);
            UIFactory.RoundPanel(bubble, Theme.Cream).raycastTarget = false;

            // 안내 캐릭터 얼굴 (그림이 없으면 동그라미만)
            var face = UIFactory.Rect("Face", bubble, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, -95), new Vector2(216, 95));
            var faceBg = UIFactory.Panel(face, Theme.Sky);
            faceBg.sprite = SpriteFactory.OutlinedCircle;
            faceBg.preserveAspect = true;
            faceBg.raycastTarget = false;
            var mask = UIFactory.Rect("Mask", face, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            var maskImage = UIFactory.Panel(mask, Theme.MintLight);
            maskImage.sprite = SpriteFactory.Circle;
            maskImage.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var portrait = ArtLibrary.Portrait(GuideHeroId);
            if (portrait != null)
            {
                var art = UIFactory.Rect("Art", mask, new Vector2(-0.3f, -0.55f), new Vector2(1.3f, 1.08f), Vector2.zero, Vector2.zero);
                var img = art.gameObject.AddComponent<Image>();
                img.sprite = portrait;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            // 이름표
            var nameTag = UIFactory.Rect("Name", bubble, new Vector2(0, 1), new Vector2(0, 1), new Vector2(232, -64), new Vector2(452, -12));
            var tagImage = UIFactory.Panel(nameTag, Theme.ComicRed);
            tagImage.sprite = SpriteFactory.ComicButton;
            tagImage.type = Image.Type.Sliced;
            tagImage.raycastTarget = false;
            UIFactory.TitleLabel(UIFactory.Rect("Text", nameTag, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-8, -2)),
                GuideName(), 30, TextAnchor.MiddleCenter, Color.white);

            counterText = UIFactory.Label(UIFactory.Rect("Counter", bubble, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-200, -60), new Vector2(-30, -14)),
                "", 26, TextAnchor.MiddleRight, Theme.InkSoft);

            bubbleText = UIFactory.TitleLabel(UIFactory.Rect("Text", bubble, Vector2.zero, Vector2.one, new Vector2(236, 64), new Vector2(-34, -70)),
                "", 38, TextAnchor.MiddleLeft, Theme.Outline);
            bubbleText.resizeTextForBestFit = true;
            bubbleText.resizeTextMinSize = 26;
            bubbleText.resizeTextMaxSize = 38;
            bubbleText.verticalOverflow = VerticalWrapMode.Truncate;

            hintText = UIFactory.TitleLabel(UIFactory.Rect("Hint", bubble, new Vector2(0, 0), new Vector2(1, 0), new Vector2(236, 16), new Vector2(-34, 62)),
                "", 28, TextAnchor.MiddleRight, Theme.ComicRed);
        }

        string GuideName()
        {
            foreach (var hero in game.Config.party)
                if (hero != null && hero.id == GuideHeroId) return hero.displayName;
            return "안내";
        }

        void BuildSkip()
        {
            // 위쪽 바 바로 아래 왼쪽 (오른쪽은 배속·설정 버튼 자리)
            var rt = UIFactory.Rect("Skip", overlay, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -380), new Vector2(404, -290));
            UIFactory.CreateButton(rt, "건너뛰기", 34, Theme.Locked, OnSkip, out skipLabel);
            skipLabel.resizeTextForBestFit = true;
            skipLabel.resizeTextMinSize = 20;
            skipLabel.resizeTextMaxSize = 34;
        }

        /// <summary>overlay 가운데를 기준점으로 쓰는 칸 (offset = overlay 안 좌표).</summary>
        static RectTransform CenterRect(string name, RectTransform parent)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UIFactory.Rect(name, parent, c, c, Vector2.zero, Vector2.zero);
            rt.pivot = c;
            return rt;
        }

        static void Place(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.offsetMin = new Vector2(xMin, yMin);
            rt.offsetMax = new Vector2(Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
        }

        // ---------- 매 프레임 배치 ----------

        readonly Vector3[] corners = new Vector3[4];

        void Layout(RectTransform focus, TutorialBubble bubbleMode, bool press)
        {
            var area = overlay.rect;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);

            if (focus == null)
            {
                // 빛낼 곳 없음: 전체를 어둡게
                Place(blockers[0], area.xMin, area.yMin, area.xMax, area.yMax);
                for (int i = 1; i < 4; i++) Place(blockers[i], 0, 0, 0, 0);
                for (int i = 0; i < 4; i++) frame[i].gameObject.SetActive(false);
                pointer.gameObject.SetActive(false);
                PlaceBubble(area, null, bubbleMode == TutorialBubble.Auto ? TutorialBubble.Center : bubbleMode);
                return;
            }

            // 빛낼 칸의 화면 위치 (살짝 기울어진 탭도 감싸도록 네 꼭짓점을 모두 봐요)
            focus.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = overlay.InverseTransformPoint(corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            min -= Vector2.one * HolePadding;
            max += Vector2.one * HolePadding;
            min = Vector2.Max(min, area.min);
            max = Vector2.Min(max, area.max);
            var hole = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

            // 어둡게: 위 / 아래 / 왼쪽 / 오른쪽
            Place(blockers[0], area.xMin, hole.yMax, area.xMax, area.yMax);
            Place(blockers[1], area.xMin, area.yMin, area.xMax, hole.yMin);
            Place(blockers[2], area.xMin, hole.yMin, hole.xMin, hole.yMax);
            Place(blockers[3], hole.xMax, hole.yMin, area.xMax, hole.yMax);

            // 테두리 (두께가 숨 쉬듯 변해요)
            float t = 6f + 4f * pulse;
            Place(frame[0], hole.xMin - t, hole.yMax, hole.xMax + t, hole.yMax + t);
            Place(frame[1], hole.xMin - t, hole.yMin - t, hole.xMax + t, hole.yMin);
            Place(frame[2], hole.xMin - t, hole.yMin, hole.xMin, hole.yMax);
            Place(frame[3], hole.xMax, hole.yMin, hole.xMax + t, hole.yMax);
            var color = FrameColor;
            color.a = 0.7f + 0.3f * pulse;
            for (int i = 0; i < 4; i++)
            {
                frame[i].gameObject.SetActive(true);
                frameImages[i].color = color;
            }

            // 별: 누르기 단계에서만, 빛나는 곳 모서리에서 통통
            pointer.gameObject.SetActive(press);
            if (press)
            {
                bool below = hole.center.y > 0f; // 화면 위쪽이면 아래에, 아래쪽이면 위에
                float bob = 14f * pulse;
                pointer.anchoredPosition = new Vector2(hole.xMax - 10f, below ? hole.yMin - 40f - bob : hole.yMax + 40f + bob);
                pointer.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 60f);
            }

            PlaceBubble(area, hole, bubbleMode);
        }

        void PlaceBubble(Rect area, Rect? hole, TutorialBubble mode)
        {
            float half = BubbleHeight * 0.5f;
            float y;
            switch (mode)
            {
                case TutorialBubble.Top: y = area.yMax - 420f - half; break;
                case TutorialBubble.Bottom: y = area.yMin + 240f + half; break;
                case TutorialBubble.Center: y = 0f; break;
                default:
                    var h = hole.Value;
                    // 빛나는 곳이 화면 아래쪽이면 그 위에, 위쪽이면 그 아래에
                    y = h.center.y < 0f ? h.yMax + BubbleGap + half : h.yMin - BubbleGap - half;
                    break;
            }
            y = Mathf.Clamp(y, area.yMin + half + 20f, area.yMax - half - 20f);
            bubble.anchoredPosition = new Vector2(0f, y);
            float width = Mathf.Min(1000f, area.width - 40f);
            bubble.sizeDelta = new Vector2(width, BubbleHeight);
        }
    }
}
