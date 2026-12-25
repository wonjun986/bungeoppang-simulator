using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 집 꾸미기 화면 (GameUI가 만들고 매 프레임 Tick). 집에서 쉬는 동안만 보임.
    /// - 오른쪽 위: 저금과 산 개수
    /// - 물건 자리마다 이름·값 (살 수 있으면 주황, 모자라면 회색). 조준한 자리는 조준 안내가 대신해서 숨김. 겹치면 아래로 비킴
    /// - 벽의 포장마차 설계도(누르면 WorkshopView)와 밥상 위 휴대폰(누르면 ReviewView)에도 이름표
    /// - 위쪽 안내 칸 아래: 샀을 때·돈이 모자랄 때 한 줄
    /// </summary>
    internal class HomeShopView
    {
        private const float MessageSeconds = 2.2f;
        private const float TagSpace = 8f; // 이름표끼리 띄우는 간격

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly RectTransform root;
        private readonly Text savingsText;
        private readonly List<(HomeDecor item, Tag tag)> decorTags = new List<(HomeDecor, Tag)>();
        private readonly Tag workshopTag, phoneTag, boardTag;
        private readonly List<Tag> tags = new List<Tag>();    // 이름표 전부
        private readonly List<Tag> placing = new List<Tag>(); // 지금 보이는 것, 위에서부터
        private RectTransform marker; // 이불 표시 (HomeView)
        private readonly Image messagePanel;
        private readonly Text messageText;
        private float messageTimer;

        public HomeShopView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            root = UIKit.Rect("HomeShop", canvas).Stretch();
            if (ui.Shop != null)
            {
                foreach (HomeDecor item in ui.Shop.Items)
                {
                    decorTags.Add((item, AddTag($"Tag_{item.Id}", 200f)));
                }
            }

            if (ui.Workshop != null) workshopTag = AddTag("Tag_Workshop", 230f);
            if (ui.Phone != null) phoneTag = AddTag("Tag_Phone", 230f);
            if (ui.BreadBoard != null) boardTag = AddTag("Tag_BreadBoard", 230f);

            Image savings = UIKit.Panel(root, "Savings", s.panel);
            savings.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(380f, 116f));
            UIKit.Icon(savings.transform, "Coin", UIIcons.Get(UIIcon.Coin)).rectTransform
                .Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(76f, 76f));
            savingsText = UIKit.Label(savings.transform, "Text", "", 38, s.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            savingsText.rectTransform.Stretch(8f);
            savingsText.rectTransform.offsetMin += new Vector2(84f, 0f);

            messagePanel = UIKit.Panel(root, "Message", s.panel);
            messagePanel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -164f), new Vector2(760f, 70f));
            messageText = UIKit.Label(messagePanel.transform, "Text", "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            messageText.rectTransform.Stretch(6f);
            messagePanel.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        /// <summary>물건 위에 뜨는 이름표</summary>
        private class Tag
        {
            public RectTransform rect;
            public Image back;
            public Text text;
            public float drop;     // 다른 이름표를 피해 내려간 만큼 (부드럽게 따라감, 음수면 올라감)
            public float wantDrop;
            public bool shown;
        }

        private Tag AddTag(string name, float width)
        {
            Image back = UIKit.Panel(root, name, s.accent);
            back.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 72f));
            Text text = UIKit.Label(back.transform, "Text", "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Stretch(4f);
            var tag = new Tag { rect = back.rectTransform, back = back, text = text };
            back.gameObject.SetActive(false);
            tags.Add(tag);
            return tag;
        }

        /// <summary>이름표가 피할 다른 표시 (이불)</summary>
        public void Avoid(RectTransform other) => marker = other;

        private void Follow(Tag tag, ClickSpot spot) => WorldMarkersView.Follow(root, ui.Camera, tag.rect, spot.MarkerPosition, keepBelowHud: true);

        private static void Hide(Tag tag)
        {
            if (tag.rect.gameObject.activeSelf) tag.rect.gameObject.SetActive(false);
        }

        // 겹치는 이름표는 위의 것부터 자리를 잡고 나머지를 그 아래로 (위쪽은 HUD라서). 이불 표시는 먼저 가까운 쪽으로 피함
        private void Separate(float dt)
        {
            placing.Clear();
            foreach (Tag tag in tags)
            {
                bool shown = tag.rect.gameObject.activeSelf;
                if (!shown) tag.shown = false;
                else placing.Add(tag);
            }
            placing.Sort((a, b) => b.rect.anchoredPosition.y != a.rect.anchoredPosition.y
                ? b.rect.anchoredPosition.y.CompareTo(a.rect.anchoredPosition.y) : tags.IndexOf(a).CompareTo(tags.IndexOf(b)));

            bool avoidMarker = marker != null && marker.gameObject.activeInHierarchy;
            for (int i = 0; i < placing.Count; i++)
            {
                Tag tag = placing[i];
                Vector2 at = tag.rect.anchoredPosition;
                float y = avoidMarker ? Beside(tag, at) : at.y;
                for (int again = 0; again <= i + 1; again++) // 내려간 자리에서 또 겹칠 수 있음
                {
                    float before = y;
                    if (avoidMarker) y = Below(tag, at.x, y, marker, marker.anchoredPosition);
                    for (int j = 0; j < i; j++)
                        y = Below(tag, at.x, y, placing[j].rect, placing[j].rect.anchoredPosition - new Vector2(0f, placing[j].wantDrop));
                    if (y == before) break;
                }
                tag.wantDrop = at.y - y;
            }
            foreach (Tag tag in placing)
            {
                tag.drop = tag.shown ? Mathf.Lerp(tag.drop, tag.wantDrop, 1f - Mathf.Exp(-dt * 18f)) : tag.wantDrop;
                tag.shown = true;
                tag.rect.anchoredPosition -= new Vector2(0f, tag.drop);
            }
        }

        // 이불 표시와 겹치면 위아래 중 가까운 쪽 (위는 HUD에 안 닿을 때만)
        private float Beside(Tag tag, Vector2 at)
        {
            float below = Below(tag, at.x, at.y, marker, marker.anchoredPosition);
            float above = marker.anchoredPosition.y * 2f - below;
            float height = tag.rect.sizeDelta.y * tag.rect.localScale.x;
            bool up = below != at.y && above - at.y < at.y - below && above <= root.rect.height * 0.5f - WorldMarkersView.TopHudMargin - height;
            return up ? above : below;
        }

        // other와 겹치면 그 바로 아래 높이, 아니면 y 그대로
        private static float Below(Tag tag, float x, float y, RectTransform other, Vector2 otherAt)
        {
            Vector2 half = tag.rect.sizeDelta * tag.rect.localScale.x * 0.5f, otherHalf = other.sizeDelta * other.localScale.x * 0.5f;
            float side = half.x + otherHalf.x + (tag.wantDrop != 0f ? 18f : 4f); // 비킨 뒤에는 조금 더 멀어져야 제자리로
            float apart = half.y + otherHalf.y + TagSpace;
            return Mathf.Abs(x - otherAt.x) < side && Mathf.Abs(y - otherAt.y) < apart - 0.01f ? otherAt.y - apart : y;
        }

        public void OnBought(HomeDecor item, int price)
        {
            HomeShop shop = ui.Shop;
            ShowMessage(shop.OwnedCount == shop.Items.Count ? "집 꾸미기 완성! 정말 멋진 집이에요" : $"{item.Label} 놓기 완료!  -{UIKit.Won(price)}", s.good);
        }

        public void OnNotEnough(HomeDecor item, int missing) => ShowMessage($"{UIKit.Won(missing)} 모자라요. 내일 더 벌어서 사요", s.bad);

        private void ShowMessage(string text, Color color)
        {
            messageText.text = text;
            messagePanel.color = color;
            messageTimer = MessageSeconds;
        }

        public void Tick(float dt)
        {
            HomeShop shop = ui.Shop;
            bool show = shop != null && shop.IsOpen && !ui.RoomWindowOpen && !(ui.Pause != null && ui.Pause.IsPaused);
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;

            savingsText.text = $"저금 {UIKit.Won(shop.Savings)}\n<size=26>집 꾸미기 {shop.OwnedCount} / {shop.Items.Count}</size>";
            messageTimer = Mathf.Max(0f, messageTimer - dt);
            bool message = messageTimer > 0f;
            if (messagePanel.gameObject.activeSelf != message) messagePanel.gameObject.SetActive(message);

            Component aim = ui.Input.AimTarget;
            TickWorkshopTag(aim);
            TickPhoneTag(aim);
            TickBoardTag(aim);
            foreach (var (item, tag) in decorTags)
            {
                if (item.Owned || aim == item.Spot)
                {
                    Hide(tag);
                    continue;
                }
                tag.text.text = $"{item.Label}\n{UIKit.Won(shop.PriceOf(item))}";
                tag.back.color = shop.MissingFor(item) == 0 ? s.accent : new Color(0.35f, 0.32f, 0.3f, 0.85f);
                Follow(tag, item.Spot);
            }
            Separate(dt);
        }

        private void TickPhoneTag(Component aim)
        {
            ReviewPhone p = ui.Phone;
            if (p == null) return;
            if (!p.CanOpen || aim == p.Spot)
            {
                Hide(phoneTag);
                return;
            }
            phoneTag.text.text = p.Unread > 0 ? $"{p.Spot.Label}\n새 후기 {p.Unread}개" : $"{p.Spot.Label}\n손님 후기";
            phoneTag.back.color = p.Unread > 0 ? s.accent : new Color(0.35f, 0.32f, 0.3f, 0.85f);
            Follow(phoneTag, p.Spot);
        }

        private void TickBoardTag(Component aim)
        {
            BreadBoard b = ui.BreadBoard;
            if (b == null) return;
            if (!b.CanOpen || aim == b.Spot)
            {
                Hide(boardTag);
                return;
            }
            bool all = b.Book.Found == b.Book.Total;
            boardTag.text.text = b.New > 0 ? $"{b.Spot.Label}\n새로 {b.New}칸" : $"{b.Spot.Label}\n{b.Book.Found} / {b.Book.Total}";
            boardTag.back.color = b.New > 0 ? s.accent : all ? s.good : new Color(0.35f, 0.32f, 0.3f, 0.85f);
            Follow(boardTag, b.Spot);
        }

        private void TickWorkshopTag(Component aim)
        {
            StallWorkshop w = ui.Workshop;
            if (w == null) return;
            if (!w.CanOpen || aim == w.Spot)
            {
                Hide(workshopTag);
                return;
            }
            workshopTag.text.text = $"{w.Spot.Label}\n{w.TotalLevel} / {w.TotalMaxLevel}단계";
            workshopTag.back.color = w.TotalLevel == w.TotalMaxLevel ? s.good : w.AnyAffordable ? s.accent : new Color(0.35f, 0.32f, 0.3f, 0.85f);
            Follow(workshopTag, w.Spot);
        }
    }
}
