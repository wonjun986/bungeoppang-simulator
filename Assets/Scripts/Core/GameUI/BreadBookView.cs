using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 붕어빵 도감 화면 (GameUI가 만들고 매 프레임 Tick).
    /// - 방 벽의 판을 누르면 열리는 창: 3칸씩, 만든 것은 그림·이름·개수·설명, 아직이면 그림자와 귀띔. 닫기 버튼이나 Esc로 닫음
    /// - 장사 중 처음 만든 종류가 있으면 왼쪽 아래에 작은 알림
    /// </summary>
    internal class BreadBookView
    {
        private const int Columns = 3;
        private const float CellWidth = 404f, CellHeight = 208f, Gap = 14f, CellsTop = 136f, Side = 36f, Bottom = 112f;

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject root;
        private readonly Text title;
        private readonly List<Cell> cells = new List<Cell>();
        private const float ToastY = 324f; // 왼쪽 아래 도구·콤보(피버)·오늘의 도전 칸 위

        private readonly RectTransform toast;
        private readonly CanvasGroup toastGroup;
        private readonly Image toastPlate, toastFish;
        private readonly Text toastText;
        private float toastTimer;

        private class Cell
        {
            public BreadEntry entry;
            public Image back, plate, wing, fish;
            public Text question, name, count, text;
        }

        public BreadBookView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;

            // 알림 (손에 든 것 칸 위)
            Image card = UIKit.Panel(canvas, "BreadBookToast", s.card);
            toast = card.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(30f, ToastY), new Vector2(430f, 92f));
            toastGroup = card.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastPlate = UIKit.Panel(toast, "Plate", Color.gray);
            toastPlate.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(96f, 70f));
            toastFish = Picture(toastPlate.transform, "Fish", new Vector2(78f, 53f));
            toastText = UIKit.Label(toast, "Text", "", 24, s.cardText, TextAnchor.MiddleLeft);
            toastText.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(122f, 0f), new Vector2(300f, 80f));
            toast.gameObject.SetActive(false);

            // 창
            Image dim = UIKit.Panel(canvas, "BreadBook", s.dim, roundedCorners: false);
            dim.raycastTarget = true;
            dim.rectTransform.Stretch();
            root = dim.gameObject;
            IReadOnlyList<BreadEntry> entries = ui.BreadBoard != null ? ui.BreadBoard.Book.Entries : new BreadEntry[0];
            int rows = Mathf.Max(1, (entries.Count + Columns - 1) / Columns);
            var size = new Vector2(Side * 2f + Columns * CellWidth + (Columns - 1) * Gap, CellsTop + rows * CellHeight + (rows - 1) * Gap + Bottom);
            Image body = UIKit.Panel(dim.transform, "Book", s.card).AsCard();
            body.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var top = new Vector2(0.5f, 1f);
            title = UIKit.Label(body.transform, "Title", "", 52, s.accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(top, top, new Vector2(0f, -30f), new Vector2(size.x, 76f));
            for (int i = 0; i < entries.Count; i++) cells.Add(BuildCell(body.transform, entries[i], i));

            var bottom = new Vector2(0.5f, 0f);
            Button close = UIKit.Button(body.transform, "Close", "닫기", 34, s.accent, Color.white, () => ui.Click(() => ui.BreadBoard.Close()));
            ((RectTransform)close.transform).Place(bottom, bottom, new Vector2(0f, 22f), new Vector2(260f, 72f));
            root.SetActive(false);
        }

        private Cell BuildCell(Transform body, BreadEntry e, int i)
        {
            var left = new Vector2(0f, 1f);
            Image back = UIKit.Panel(body, $"Cell_{e.kind}", Color.white);
            back.rectTransform.Place(left, left, new Vector2(Side + i % Columns * (CellWidth + Gap), -CellsTop - i / Columns * (CellHeight + Gap)), new Vector2(CellWidth, CellHeight));
            var c = new Cell { entry = e, back = back, plate = UIKit.Panel(back.transform, "Plate", e.plate) };
            c.plate.rectTransform.Place(left, left, new Vector2(14f, -14f), new Vector2(146f, 100f));
            c.wing = Picture(c.plate.transform, "Wing", new Vector2(140f, 92f));
            c.fish = Picture(c.plate.transform, "Fish", new Vector2(114f, 77.5f));
            c.question = UIKit.Label(c.plate.transform, "Question", "?", 54, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            c.question.rectTransform.Stretch();
            c.name = UIKit.Label(back.transform, "Name", "", 29, s.cardText, TextAnchor.MiddleLeft, FontStyle.Bold);
            c.name.rectTransform.Place(left, left, new Vector2(176f, -20f), new Vector2(CellWidth - 186f, 46f));
            c.count = UIKit.Label(back.transform, "Count", "", 25, s.cardText, TextAnchor.MiddleLeft);
            c.count.rectTransform.Place(left, left, new Vector2(176f, -66f), new Vector2(CellWidth - 186f, 38f));
            c.text = UIKit.Label(back.transform, "Text", "", 24, s.cardText, TextAnchor.MiddleLeft);
            c.text.rectTransform.Place(left, left, new Vector2(18f, -120f), new Vector2(CellWidth - 36f, 78f));
            return c;
        }

        private static Image Picture(Transform parent, string name, Vector2 size)
        {
            Image img = UIKit.Panel(parent, name, Color.white, roundedCorners: false);
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return img;
        }

        public void OnOpenChanged(bool open)
        {
            if (!open) return;
            BreadBook book = ui.BreadBoard.Book;
            bool all = book.Found == book.Total;
            title.text = $"붕어빵 도감   <size=40>{book.Found} / {book.Total}{(all ? "  완성!" : "")}</size>";
            title.color = all ? s.good : s.accent;
            var muted = new Color(s.cardText.r, s.cardText.g, s.cardText.b, 0.85f);
            foreach (Cell c in cells)
            {
                bool has = book.Has(c.entry.kind);
                c.back.color = has ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                c.plate.color = has ? c.entry.plate : new Color(0.72f, 0.67f, 0.6f);
                c.fish.sprite = TitleArt.Fish(has ? c.entry.body : Color.black);
                c.fish.color = has ? Color.white : new Color(1f, 1f, 1f, 0.28f);
                c.wing.gameObject.SetActive(has && c.entry.kind == BreadKind.Winged);
                c.wing.sprite = TitleArt.Fish(new Color(1f, 0.86f, 0.55f));
                c.question.gameObject.SetActive(!has);
                c.name.text = has ? c.entry.name : "???";
                c.name.color = has ? s.cardText : muted;
                c.count.text = has ? $"{book.CountOf(c.entry.kind)}개 구움" : "아직 못 만듦";
                c.count.color = muted;
                c.text.text = has ? c.entry.text : c.entry.hint;
                c.text.color = has ? s.cardText : muted;
            }
        }

        /// <summary>처음 만든 종류가 있음 → 알림</summary>
        public void OnAdded(IReadOnlyList<BreadEntry> added)
        {
            BreadBook book = ui.BreadBoard.Book;
            BreadEntry last = added[added.Count - 1]; // 뒤쪽일수록 귀한 것
            var names = new List<string>();
            foreach (BreadEntry e in added) names.Add(e.name.Replace(" 붕어빵", ""));
            toastPlate.color = last.plate;
            toastFish.sprite = TitleArt.Fish(last.body);
            toastText.text = $"<size=22>도감에 추가!  {book.Found} / {book.Total}</size>\n{UIKit.Bold(string.Join(" · ", names))}";
            toastTimer = book.Settings.toastSeconds;
        }

        public void Tick(bool inDay)
        {
            bool paused = ui.Pause != null && ui.Pause.IsPaused;
            bool show = ui.BreadBoard != null && ui.BreadBoard.IsOpen && !paused;
            if (root.activeSelf != show) root.SetActive(show);

            if (!inDay) toastTimer = 0f;
            else if (toastTimer > 0f) toastTimer -= Time.deltaTime; // 일시정지 중에는 그대로
            bool on = toastTimer > 0f;
            if (toast.gameObject.activeSelf != on) toast.gameObject.SetActive(on);
            if (!on) return;
            float age = ui.BreadBoard.Book.Settings.toastSeconds - toastTimer;
            toastGroup.alpha = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01(toastTimer / 0.3f);
            toast.anchoredPosition = new Vector2(30f - 40f * (1f - Mathf.SmoothStep(0f, 1f, age / 0.2f)), ToastY);
        }
    }
}
