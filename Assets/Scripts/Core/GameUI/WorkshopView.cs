using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 포장마차 강화 창 (GameUI가 만들고 매 프레임 Tick). 방에서 설계도를 누르면 열림, 마우스로만 조작.
    /// 한 줄에 한 부분: 이름과 단계, 지금 장비 → 다음 장비와 효과, 값 버튼. 닫기 버튼이나 Esc로 닫음.
    /// </summary>
    internal class WorkshopView
    {
        private const float Width = 1300f, RowHeight = 104f, RowGap = 14f;
        private static readonly Color PipOff = new Color(0.14f, 0.08f, 0.05f, 0.75f);
        private static readonly Color Disabled = new Color(0.35f, 0.32f, 0.3f, 0.85f);

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly GameObject root;
        private readonly Text savingsText;
        private readonly Text messageText;
        private readonly List<Row> rows = new List<Row>();

        private class Row
        {
            public StallPartInfo info;
            public Text effect, price;
            public Image button;
            public readonly List<Image> pips = new List<Image>();
        }

        public WorkshopView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            Image dim = UIKit.Panel(canvas, "Workshop", s.dim, roundedCorners: false);
            dim.raycastTarget = true;
            dim.rectTransform.Stretch();
            root = dim.gameObject;

            IReadOnlyList<StallPartInfo> parts = ui.Workshop != null ? ui.Workshop.Parts : new StallPartInfo[0];
            float listHeight = parts.Count * (RowHeight + RowGap);
            Image card = UIKit.Panel(dim.transform, "Card", s.card).AsCard();
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, 190f + listHeight + 160f));

            Text title = UIKit.Label(card.transform, "Title", "포장마차 강화", 58, s.accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(900f, 72f));
            UIKit.Icon(card.transform, "Coin", UIIcons.Get(UIIcon.Coin)).rectTransform
                .Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-150f, -110f), new Vector2(50f, 50f));
            savingsText = UIKit.Label(card.transform, "Savings", "", 34, s.cardText);
            savingsText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(900f, 48f));

            for (int i = 0; i < parts.Count; i++) rows.Add(BuildRow(card.transform, parts[i], -180f - i * (RowHeight + RowGap)));

            messageText = UIKit.Label(card.transform, "Message", "", 28, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            messageText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(1000f, 40f));
            Button close = UIKit.Button(card.transform, "Close", "닫기", 36, s.accent, Color.white, () => ui.Click(() => ui.Workshop.Close()));
            ((RectTransform)close.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(320f, 76f));
            root.SetActive(false);
        }

        private Row BuildRow(Transform card, StallPartInfo info, float y)
        {
            var row = new Row { info = info };
            Image back = UIKit.Panel(card, $"Part_{info.part}", s.upgradeCard);
            back.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(Width - 100f, RowHeight));

            Text label = UIKit.Label(back.transform, "Label", info.label, 36, s.accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            label.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 20f), new Vector2(260f, 48f));
            for (int i = 0; i < info.MaxLevel; i++)
            {
                Image pip = UIKit.Panel(back.transform, $"Level{i + 1}", PipOff);
                pip.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f + i * 38f, -24f), new Vector2(28f, 28f));
                row.pips.Add(pip);
            }

            row.effect = UIKit.Label(back.transform, "Effect", "", 30, s.text, TextAnchor.MiddleLeft);
            row.effect.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(300f, 0f), new Vector2(630f, 90f));

            StallPart part = info.part;
            Button b = UIKit.Button(back.transform, "Buy", null, 0, s.accent, Color.white, () => Buy(part));
            ((RectTransform)b.transform).Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(230f, 76f));
            row.button = (Image)b.targetGraphic;
            row.price = UIKit.Label(b.transform, "Text", "", 32, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            row.price.rectTransform.Lift(4f);
            return row;
        }

        private static string Gear(StallPartInfo info, int level) => $"{UIKit.Bold(info.NameAt(level))}   <size=26>{info.EffectAt(level)}</size>";

        private void Buy(StallPart part)
        {
            if (ui.Workshop.IsMax(part)) return;
            if (ui.Workshop.IsLocked(part))
            {
                StallPartInfo info = Find(part);
                SetMessage($"먼저 {Find(info.needs).NameAt(info.needsLevel)}까지 올려 주세요", s.bad);
                return;
            }
            ui.Click(() => ui.Workshop.TryUpgrade(part));
        }

        public void OnOpenChanged(bool open)
        {
            if (open) SetMessage("새 장비로 바꾸면 다음 장사부터 계속 효과가 있어요", s.cardText);
        }

        public void OnUpgraded(StallPart part, int level, int price)
        {
            StallWorkshop w = ui.Workshop;
            StallPartInfo info = Find(part);
            if (info == null) return;
            SetMessage(w.TotalLevel == w.TotalMaxLevel ? "포장마차 강화 완성! 최고의 포장마차예요"
                : $"새 장비 {info.NameAt(level)}!  {OpenedBy(part, level) ?? info.EffectAt(level)}", s.good);
        }

        // 이 단계로 새로 열린 것 (황금 틀 → 자동 기계). 없으면 null
        private string OpenedBy(StallPart part, int level)
        {
            foreach (Row r in rows)
            {
                if (r.info.needsLevel == level && r.info.needs == part) return $"이제 {r.info.label}도 살 수 있어요";
            }
            return null;
        }

        public void OnNotEnough(StallPart part, int missing) => SetMessage($"저금이 {UIKit.Won(missing)} 모자라요. 내일 더 벌어서 강화해요", s.bad);

        private StallPartInfo Find(StallPart part)
        {
            foreach (Row r in rows)
            {
                if (r.info.part == part) return r.info;
            }
            return null;
        }

        private void SetMessage(string text, Color color)
        {
            messageText.text = text;
            messageText.color = color;
        }

        public void Tick()
        {
            StallWorkshop w = ui.Workshop;
            bool show = ui.WorkshopOpen && !(ui.Pause != null && ui.Pause.IsPaused);
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;

            savingsText.text = $"저금 <b>{UIKit.Won(ui.Shop.Savings)}</b>";
            foreach (Row r in rows)
            {
                int level = w.LevelOf(r.info.part);
                bool max = w.IsMax(r.info.part), locked = w.IsLocked(r.info.part);
                for (int i = 0; i < r.pips.Count; i++) r.pips[i].color = i < level ? s.golden : PipOff;
                string now = level == 0 ? r.info.NameAt(0) : $"{r.info.NameAt(level)} · {r.info.EffectAt(level)}";
                if (locked)
                {
                    r.effect.text = $"<size=24>아직 잠겨 있어요</size>\n{UIKit.Bold(Find(r.info.needs).NameAt(r.info.needsLevel))}까지 올리면 열려요";
                    r.price.text = "잠김";
                    r.button.color = Disabled;
                    continue;
                }
                r.effect.text = max ? Gear(r.info, level) : $"<size=24>지금  {now}</size>\n{Gear(r.info, level + 1)}";
                r.price.text = max ? "완성" : UIKit.Won(w.PriceOf(r.info.part));
                r.button.color = max ? s.good : w.MissingFor(r.info.part) == 0 ? s.accent : Disabled;
            }
        }
    }
}
