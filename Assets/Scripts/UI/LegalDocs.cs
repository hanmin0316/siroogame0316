using System.Collections.Generic;
using IdleGacha.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IdleGacha.UI
{
    /// <summary>
    /// 약관·개인정보처리방침·환불정책·라이선스 글을 보여 주는 창.
    /// 글은 Assets/Resources/Legal/*.txt 에 있어요 (홈페이지용 HTML 도 같은 파일에서 만들어요: Server/tools/legal-site.js).
    /// 글 형식: "# 제목", "## 소제목", "- 목록", "  - 안쪽 목록", 빈 줄로 문단을 나눠요.
    /// 긴 글도 잘리지 않게 문단마다 글자 칸을 따로 만들어요 (글자 칸 하나에 너무 많은 글자를 넣으면 유니티가 못 그려요).
    /// </summary>
    public static class LegalDocs
    {
        public const string Terms = "terms";
        public const string Privacy = "privacy";
        public const string Refund = "refund";
        public const string Licenses = "licenses";

        public static string Title(string id)
        {
            switch (id)
            {
                case Terms: return "이용약관";
                case Privacy: return "개인정보처리방침";
                case Refund: return "환불정책";
                case Licenses: return "오픈소스·글꼴 라이선스";
                default: return id;
            }
        }

        public static string Load(string id)
        {
            var asset = Resources.Load<TextAsset>("Legal/" + id);
            return asset != null ? asset.text : "글을 불러오지 못했어요.";
        }

        /// <summary>parent 위에 글 보기 창을 띄워요 (닫기를 누르면 사라져요).</summary>
        public static RectTransform Open(RectTransform parent, string id)
        {
            var dim = UIFactory.Stretch("LegalDoc", parent);
            UIFactory.Panel(dim, Theme.Dim);
            var box = UIFactory.Rect("Box", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-490, -860), new Vector2(490, 860));
            UIFactory.RoundPanel(box, Theme.PopupBox);
            UIFactory.TitleLabel(UIFactory.Rect("Title", box, new Vector2(0, 1), Vector2.one, new Vector2(30, -124), new Vector2(-30, -22)),
                Title(id), 54, TextAnchor.MiddleCenter, Color.white);
            UIFactory.CreateButton(UIFactory.Rect("Close", box, new Vector2(0.3f, 0), new Vector2(0.7f, 0), new Vector2(0, 30), new Vector2(0, 132)),
                Loc.T("common.close"), 44, Theme.Locked, () => Object.Destroy(dim.gameObject), out _);
            var area = UIFactory.Rect("Body", box, Vector2.zero, Vector2.one, new Vector2(30, 156), new Vector2(-30, -134));
            ScrollDocument(area, Load(id));
            return dim;
        }

        /// <summary>area 안에 위아래로 밀어 보는 글을 채워요.</summary>
        public static void ScrollDocument(RectTransform area, string source)
        {
            var view = UIFactory.Stretch("View", area);
            var bg = UIFactory.Panel(view, Theme.PopupRow);
            bg.sprite = SpriteFactory.RoundedPanel;
            bg.type = Image.Type.Sliced;
            view.gameObject.AddComponent<RectMask2D>();

            var content = UIFactory.Rect("Content", view, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 24, 40);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (var block in Blocks(source))
            {
                var t = UIFactory.Label(UIFactory.Rect("P", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
                    block.text, block.size, TextAnchor.UpperLeft, block.color);
                t.supportRichText = true;
                t.lineSpacing = 1.1f;
            }

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
        }

        struct Block { public string text; public int size; public Color color; }

        /// <summary>글을 문단으로 나눠요. 제목은 크게, 목록은 "·" 를 붙여요.</summary>
        static List<Block> Blocks(string source)
        {
            var list = new List<Block>();
            var para = new System.Text.StringBuilder();
            void Flush()
            {
                if (para.Length == 0) return;
                list.Add(new Block { text = para.ToString().TrimEnd('\n'), size = 30, color = Color.white });
                para.Length = 0;
            }

            foreach (var raw in (source ?? "").Replace("\r", "").Split('\n'))
            {
                string line = raw.TrimEnd();
                if (line.Length == 0) { Flush(); continue; }
                if (line.StartsWith("# "))
                {
                    Flush();
                    list.Add(new Block { text = "<b>" + line.Substring(2) + "</b>", size = 42, color = Theme.StarYellow });
                }
                else if (line.StartsWith("## "))
                {
                    Flush();
                    list.Add(new Block { text = "<b>" + line.Substring(3) + "</b>", size = 34, color = Theme.StarYellow });
                }
                else if (line.StartsWith("  - ")) para.Append("        - ").Append(line.Substring(4)).Append('\n');
                else if (line.StartsWith("- ")) para.Append("  · ").Append(line.Substring(2)).Append('\n');
                else para.Append(line).Append('\n');
            }
            Flush();
            return list;
        }
    }
}
