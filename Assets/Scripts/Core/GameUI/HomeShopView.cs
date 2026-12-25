using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 집 꾸미기 화면 (GameUI가 만들고 매 프레임 Tick). 집에서 쉬는 동안만 보임.
    /// - 오른쪽 위: 저금과 산 개수
    /// - 물건 자리마다 이름·값 (살 수 있으면 주황, 모자라면 회색). 조준한 자리는 조준 안내가 대신해서 숨김
    /// - 벽의 포장마차 설계도(누르면 WorkshopView)와 밥상 위 휴대폰(누르면 ReviewView)에도 이름표
    /// - 위쪽 안내 칸 아래: 샀을 때·돈이 모자랄 때 한 줄
    /// </summary>
    internal class HomeShopView
    {
        private const float MessageSeconds = 2.2f;

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly RectTransform root;
        private readonly Text savingsText;
        private readonly List<(HomeDecor item, RectTransform tag, Image back, Text text)> tags = new List<(HomeDecor, RectTransform, Image, Text)>();
        private readonly Image workshopTag, phoneTag, boardTag;
        private readonly Text workshopText, phoneText, boardText;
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
                    Image tag = UIKit.Panel(root, $"Tag_{item.Id}", s.accent);
                    tag.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 72f));
                    Text t = UIKit.Label(tag.transform, "Text", "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                    t.rectTransform.Stretch(4f);
                    tags.Add((item, tag.rectTransform, tag, t));
                }
            }

            if (ui.Workshop != null) (workshopTag, workshopText) = WindowTag("Tag_Workshop");
            if (ui.Phone != null) (phoneTag, phoneText) = WindowTag("Tag_Phone");
            if (ui.BreadBoard != null) (boardTag, boardText) = WindowTag("Tag_BreadBoard");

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

        private (Image, Text) WindowTag(string name)
        {
            Image tag = UIKit.Panel(root, name, s.accent);
            tag.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230f, 72f));
            Text text = UIKit.Label(tag.transform, "Text", "", 28, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Stretch(4f);
            return (tag, text);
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
            foreach (var (item, tag, back, text) in tags)
            {
                if (item.Owned || aim == item.Spot)
                {
                    if (tag.gameObject.activeSelf) tag.gameObject.SetActive(false);
                    continue;
                }
                text.text = $"{item.Label}\n{UIKit.Won(shop.PriceOf(item))}";
                back.color = shop.MissingFor(item) == 0 ? s.accent : new Color(0.35f, 0.32f, 0.3f, 0.85f);
                WorldMarkersView.Follow(root, ui.Camera, tag, item.Spot.MarkerPosition, keepBelowHud: true);
            }
        }

        private void TickPhoneTag(Component aim)
        {
            ReviewPhone p = ui.Phone;
            if (p == null) return;
            if (!p.CanOpen || aim == p.Spot)
            {
                if (phoneTag.gameObject.activeSelf) phoneTag.gameObject.SetActive(false);
                return;
            }
            phoneText.text = p.Unread > 0 ? $"{p.Spot.Label}\n새 후기 {p.Unread}개" : $"{p.Spot.Label}\n손님 후기";
            phoneTag.color = p.Unread > 0 ? s.accent : new Color(0.35f, 0.32f, 0.3f, 0.85f);
            WorldMarkersView.Follow(root, ui.Camera, phoneTag.rectTransform, p.Spot.MarkerPosition, keepBelowHud: true);
        }

        private void TickBoardTag(Component aim)
        {
            BreadBoard b = ui.BreadBoard;
            if (b == null) return;
            if (!b.CanOpen || aim == b.Spot)
            {
                if (boardTag.gameObject.activeSelf) boardTag.gameObject.SetActive(false);
                return;
            }
            bool all = b.Book.Found == b.Book.Total;
            boardText.text = b.New > 0 ? $"{b.Spot.Label}\n새로 {b.New}칸" : $"{b.Spot.Label}\n{b.Book.Found} / {b.Book.Total}";
            boardTag.color = b.New > 0 ? s.accent : all ? s.good : new Color(0.35f, 0.32f, 0.3f, 0.85f);
            WorldMarkersView.Follow(root, ui.Camera, boardTag.rectTransform, b.Spot.MarkerPosition, keepBelowHud: true);
        }

        private void TickWorkshopTag(Component aim)
        {
            StallWorkshop w = ui.Workshop;
            if (w == null) return;
            if (!w.CanOpen || aim == w.Spot)
            {
                if (workshopTag.gameObject.activeSelf) workshopTag.gameObject.SetActive(false);
                return;
            }
            workshopText.text = $"{w.Spot.Label}\n{w.TotalLevel} / {w.TotalMaxLevel}단계";
            workshopTag.color = w.TotalLevel == w.TotalMaxLevel ? s.good : w.AnyAffordable ? s.accent : new Color(0.35f, 0.32f, 0.3f, 0.85f);
            WorldMarkersView.Follow(root, ui.Camera, workshopTag.rectTransform, w.Spot.MarkerPosition, keepBelowHud: true);
        }
    }
}
