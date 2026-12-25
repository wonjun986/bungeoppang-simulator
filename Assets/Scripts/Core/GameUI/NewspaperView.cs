using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 신문 엔딩 화면 (ScreenView가 만들고 클리어했을 때 보여줌). 신문이 빙글 돌면서 나오고, 아래 버튼으로 가게 성적·처음부터.
    /// 내용은 NewsReporter.Page를 그대로 놓기만 함
    /// </summary>
    internal class NewspaperView
    {
        private const float Width = 1260f, Height = 944f, Margin = 44f;
        private const float LeftWidth = 690f, PhotoHeight = 372f, BodyTop = 268f, QuoteHeight = 74f;
        private static readonly Color Paper = new Color(0.955f, 0.93f, 0.86f);
        private static readonly Color Ink = new Color(0.13f, 0.11f, 0.1f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private readonly GameUI ui;
        private readonly RectTransform root;
        private readonly System.Action showScore;
        private RectTransform sheet;
        private GameObject buttons;
        private NewsPage built;
        private float age = -1f; // 0 이상이면 돌면서 나오는 중
        private static Font serif; // 제목용. 본문은 멀리서도 읽히게 다른 화면과 같은 글꼴

        public NewspaperView(GameUI ui, Transform parent, System.Action showScore)
        {
            this.ui = ui;
            this.showScore = showScore;
            root = UIKit.Rect("Newspaper", parent).Stretch();
            root.gameObject.SetActive(false);
        }

        /// <summary>보여줄 신문이 있음</summary>
        public bool HasPage => ui.News != null && ui.News.Page != null;

        public void SetShown(bool shown)
        {
            if (shown && built != ui.News.Page)
            {
                built = ui.News.Page;
                Build(built);
                age = 0f; // 처음 볼 때만 돌면서 나옴
                Pose(0f);
            }
            if (root.gameObject.activeSelf != shown) root.gameObject.SetActive(shown);
        }

        public void Animate(float dt)
        {
            if (age < 0f) return;
            age += Mathf.Min(dt, 0.05f); // 사진을 찍느라 늦어진 첫 프레임에 건너뛰지 않게
            float t = Mathf.Clamp01(age / Mathf.Max(0.01f, ui.News.Settings.spinSeconds));
            Pose(t);
            if (t >= 1f) age = -1f;
        }

        private void Pose(float t)
        {
            float k = 1f - Mathf.Pow(1f - t, 3f);
            sheet.localScale = Vector3.one * Mathf.Lerp(0.04f, 1f, k);
            sheet.localEulerAngles = new Vector3(0f, 0f, (1f - k) * 1080f);
            buttons.SetActive(t >= 1f);
        }

        // ---- 만들기 ----
        private void Build(NewsPage page)
        {
            NewspaperSettings s = ui.News.Settings;
            if (serif == null) serif = Font.CreateDynamicFontFromOSFont(new[] { "Batang", "바탕", "Malgun Gothic", "맑은 고딕" }, 32);
            var center = new Vector2(0.5f, 0.5f);

            sheet = UIKit.Rect("Sheet", root).Place(center, center, new Vector2(0f, 52f), new Vector2(Width, Height));
            Block(sheet, "Shadow", new Color(0f, 0f, 0f, 0.4f), 12f, 14f, Width, Height);
            Block(sheet, "Paper", Paper, 0f, 0f, Width, Height);

            // 맨 위: 신문 이름
            float inner = Width - Margin * 2f;
            Write("Issue", s.issue, 22, Margin, 52f, 300f, 34f, TextAnchor.MiddleLeft);
            Write("Price", s.price, 22, Width - Margin - 300f, 52f, 300f, 34f, TextAnchor.MiddleRight);
            Serif(Write("Name", s.paperName, 66, Margin, 14f, inner, 88f, TextAnchor.MiddleCenter));
            Line(Margin, 110f, inner, 5f);
            Line(Margin, 119f, inner, 2f);

            // 큰 기사
            Text head = Serif(Write("Headline", page.headline, 58, Margin, 126f, inner, 88f, TextAnchor.MiddleCenter));
            head.resizeTextForBestFit = true;
            head.resizeTextMinSize = 36;
            head.resizeTextMaxSize = 58;
            Write("Subtitle", page.subtitle, 27, Margin, 212f, inner, 40f, TextAnchor.MiddleCenter);
            Line(Margin, BodyTop - 10f, inner, 2f);

            var photo = UIKit.Rect("Photo", sheet).gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            photo.texture = page.photo;
            photo.color = page.photo != null ? Color.white : Ink * 0.6f;
            At(photo.rectTransform, Margin, BodyTop + 4f, LeftWidth, PhotoHeight);
            Write("Caption", page.caption, 20, Margin, BodyTop + PhotoHeight + 7f, LeftWidth, 30f, TextAnchor.MiddleLeft).color = Ink * 0.75f + Color.black * 0.25f;
            Write("Lead", page.lead, 25, Margin, BodyTop + PhotoHeight + 45f, LeftWidth, Height - QuoteHeight - BodyTop - PhotoHeight - 71f, TextAnchor.UpperLeft);

            // 오른쪽 작은 기사
            float x = Margin + LeftWidth + 22f;
            float bottom = Height - QuoteHeight - 22f;
            Block(sheet, "ColumnLine", Ink, x, BodyTop + 4f, 2f, bottom - BodyTop - 8f);
            x += 22f;
            RectTransform column = UIKit.Rect("Stories", sheet);
            At(column, x, BodyTop, Width - Margin - x, bottom - BodyTop - 6f);
            UIKit.Column(column.gameObject, 9f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            for (int i = 0; i < page.stories.Count; i++)
            {
                if (i > 0)
                {
                    // 남는 높이를 기사 사이에 똑같이 나눔
                    Gap(column);
                    Rule(column);
                    Gap(column);
                }
                Serif(UIKit.Label(column, "Title", page.stories[i].title, 31, Ink, TextAnchor.UpperLeft));
                UIKit.Label(column, "Body", page.stories[i].body, 24, Ink, TextAnchor.UpperLeft);
            }

            // 맨 아래 한마디
            Line(Margin, bottom + 4f, inner, 2f);
            string by = page.review != null ? $"\n— {page.review.author} {UIKit.Stars(page.review.stars, Ink, new Color(Ink.r, Ink.g, Ink.b, 0.35f))}" : "";
            Text quote = Write("Quote", $"{UIKit.Bold($"[{page.quoteTitle}]")}  “{page.quote}”{by}", 23, Margin, bottom + 8f, inner, QuoteHeight, TextAnchor.MiddleCenter);
            quote.resizeTextForBestFit = true;
            quote.resizeTextMinSize = 17;
            quote.resizeTextMaxSize = 23;

            RectTransform row = UIKit.Rect("Buttons", root).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(800f, 78f));
            UIKit.Row(row.gameObject, 30f, expandWidth: false);
            GameUISettings c = ui.Settings;
            UIKit.Button(row, "Score", "가게 성적 보기", 36, c.accent, Color.white, () => ui.Click(showScore)).Layout(preferredWidth: 360f);
            UIKit.Button(row, "Restart", "처음부터 다시", 36, c.good, Color.white, () => ui.Click(ui.DayManager.RestartGame)).Layout(preferredWidth: 360f);
            buttons = row.gameObject;
        }

        // ---- 조각 (신문 왼쪽 위가 0, 0) ----
        private static void At(RectTransform rt, float x, float y, float w, float h) => rt.Place(TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));

        private static void Block(Transform parent, string name, Color color, float x, float y, float w, float h) =>
            At(UIKit.Panel(parent, name, color, roundedCorners: false).rectTransform, x, y, w, h);

        private void Line(float x, float y, float w, float thick) => Block(sheet, "Line", Ink, x, y, w, thick);

        // 신문 제목: 굵은 명조 (UIKit.Label은 원래 굵은 글꼴이면 굵게를 끄므로 따로 켬)
        private static Text Serif(Text t)
        {
            t.font = serif;
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        private Text Write(string name, string text, int size, float x, float y, float w, float h, TextAnchor align)
        {
            Text t = UIKit.Label(sheet, name, text, size, Ink, align);
            At(t.rectTransform, x, y, w, h);
            return t;
        }

        private static void Gap(Transform column)
        {
            var e = UIKit.Rect("Gap", column).gameObject.AddComponent<LayoutElement>();
            e.minHeight = 0f;
            e.flexibleHeight = 1f;
        }

        private static void Rule(Transform column) =>
            UIKit.Panel(column, "Rule", new Color(Ink.r, Ink.g, Ink.b, 0.55f), roundedCorners: false).Layout(preferredHeight: 1.5f);
    }
}
