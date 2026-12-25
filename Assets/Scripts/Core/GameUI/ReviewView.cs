using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 휴대폰의 손님 후기 창 (GameUI가 만들고 매 프레임 Tick). 방에서 휴대폰을 누르면 열림, 마우스로만 조작.
    /// 위에 오늘 별점 평균, 아래로 한 쪽에 4개씩 (별명, 별, 글, 이 손님 때문에 바뀐 평판). 닫기 버튼이나 Esc로 닫음.
    /// </summary>
    internal class ReviewView
    {
        private const int PerPage = 4;
        private const float Width = 940f, CardHeight = 156f, CardGap = 12f, CardsTop = 178f;

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject root, pager;
        private readonly Text summary, empty, pageText;
        private readonly List<Card> cards = new List<Card>();
        private int page;

        private class Card
        {
            public GameObject root;
            public Image face;
            public Text initial, author, text, reputation;
        }

        public ReviewView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            Image dim = UIKit.Panel(canvas, "Reviews", s.dim, roundedCorners: false);
            dim.raycastTarget = true;
            dim.rectTransform.Stretch();
            root = dim.gameObject;

            float height = CardsTop + PerPage * (CardHeight + CardGap) + 112f;
            Image body = UIKit.Panel(dim.transform, "Phone", new Color(0.12f, 0.1f, 0.12f));
            body.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width + 44f, height + 56f));
            Image screen = UIKit.Panel(body.transform, "Screen", s.card);
            screen.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, height));

            var top = new Vector2(0.5f, 1f);
            UIKit.Label(screen.transform, "Title", "우리 가게 후기", 50, s.accent, TextAnchor.MiddleCenter, FontStyle.Bold)
                .rectTransform.Place(top, top, new Vector2(0f, -24f), new Vector2(Width, 64f));
            summary = UIKit.Label(screen.transform, "Summary", "", 34, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            summary.rectTransform.Place(top, top, new Vector2(0f, -98f), new Vector2(Width, 54f));
            empty = UIKit.Label(screen.transform, "Empty", "오늘은 아직 후기가 없어요.\n내일 붕어빵을 더 많이 팔아 봐요!", 36, s.cardText);
            empty.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, 120f));
            for (int i = 0; i < PerPage; i++) cards.Add(BuildCard(screen.transform, i));

            var bottom = new Vector2(0.5f, 0f);
            Button close = UIKit.Button(screen.transform, "Close", "닫기", 34, s.accent, Color.white, () => ui.Click(() => ui.Phone.Close()));
            ((RectTransform)close.transform).Place(bottom, bottom, new Vector2(0f, 22f), new Vector2(260f, 72f));
            RectTransform p = UIKit.Rect("Pager", screen.transform).Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 22f), new Vector2(260f, 72f));
            pager = p.gameObject;
            Arrow(p, "Prev", "◀", 0f, -1);
            Arrow(p, "Next", "▶", 1f, 1);
            pageText = UIKit.Label(p, "Page", "", 30, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            pageText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 60f));
            root.SetActive(false);
        }

        private void Arrow(RectTransform parent, string name, string text, float side, int step)
        {
            Button b = UIKit.Button(parent, name, text, 32, s.upgradeCard, Color.white, () => ui.Click(() => Turn(step)));
            var anchor = new Vector2(side, 0.5f);
            ((RectTransform)b.transform).Place(anchor, anchor, Vector2.zero, new Vector2(72f, 64f));
        }

        private Card BuildCard(Transform screen, int i)
        {
            Image back = UIKit.Panel(screen, $"Review{i + 1}", s.upgradeCard);
            var top = new Vector2(0.5f, 1f);
            back.rectTransform.Place(top, top, new Vector2(0f, -CardsTop - i * (CardHeight + CardGap)), new Vector2(Width - 60f, CardHeight));
            var left = new Vector2(0f, 1f);
            var c = new Card { root = back.gameObject, face = UIKit.Panel(back.transform, "Face", Color.white) };
            c.face.rectTransform.Place(left, left, new Vector2(24f, -24f), new Vector2(76f, 76f));
            c.initial = UIKit.Label(c.face.transform, "Initial", "", 38, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).WithShadow();
            c.initial.rectTransform.Stretch();
            c.author = UIKit.Label(back.transform, "Author", "", 30, s.text, TextAnchor.MiddleLeft);
            c.author.rectTransform.Place(left, left, new Vector2(124f, -14f), new Vector2(560f, 44f));
            c.text = UIKit.Label(back.transform, "Text", "", 28, s.text, TextAnchor.UpperLeft);
            c.text.rectTransform.Place(left, left, new Vector2(124f, -64f), new Vector2(Width - 60f - 124f - 24f, 84f));
            var right = new Vector2(1f, 1f);
            c.reputation = UIKit.Label(back.transform, "Reputation", "", 26, s.text, TextAnchor.MiddleRight, FontStyle.Bold);
            c.reputation.rectTransform.Place(right, right, new Vector2(-24f, -14f), new Vector2(200f, 44f));
            return c;
        }

        private int Pages => Mathf.Max(1, (ui.Phone.Book.Today.Count + PerPage - 1) / PerPage);

        private void Turn(int step)
        {
            page = Mathf.Clamp(page + step, 0, Pages - 1);
            Fill();
        }

        public void OnOpenChanged(bool open)
        {
            if (!open) return;
            page = 0;
            Fill();
        }

        private void Fill()
        {
            ReviewBook book = ui.Phone.Book;
            IReadOnlyList<Review> list = book.Today;
            var starOff = new Color(s.cardText.r, s.cardText.g, s.cardText.b, 0.35f);
            summary.text = list.Count == 0 ? "" :
                $"<size=42>{UIKit.Stars(Mathf.RoundToInt(book.TodayAverage), s.accent, starOff)}</size>  {book.TodayAverage:0.0}  ·  오늘 후기 {list.Count}개";
            empty.gameObject.SetActive(list.Count == 0);
            pager.SetActive(Pages > 1);
            pageText.text = $"{page + 1} / {Pages}";
            for (int i = 0; i < cards.Count; i++)
            {
                int at = page * PerPage + i;
                Card c = cards[i];
                c.root.SetActive(at < list.Count);
                if (at >= list.Count) continue;
                Review r = list[at];
                c.face.color = r.color;
                c.initial.text = r.author.Substring(0, 1);
                c.author.text = $"{UIKit.Bold(r.author)}   {UIKit.Stars(r.stars, s.golden, new Color(1f, 1f, 1f, 0.3f))}";
                c.text.text = r.text;
                bool changed = Mathf.Abs(r.reputation) >= 0.05f;
                c.reputation.text = changed ? $"평판 {r.reputation:+0.0;-0.0}" : "";
                c.reputation.color = r.reputation > 0f ? new Color(0.6f, 0.92f, 0.55f) : new Color(1f, 0.6f, 0.52f);
            }
        }

        public void Tick()
        {
            bool show = ui.Phone != null && ui.Phone.IsOpen && !(ui.Pause != null && ui.Pause.IsPaused);
            if (root.activeSelf != show) root.SetActive(show);
        }
    }
}
