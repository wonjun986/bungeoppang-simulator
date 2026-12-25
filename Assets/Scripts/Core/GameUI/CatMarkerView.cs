using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 고양이 머리 위 말풍선 (GameUI가 만들고 매 프레임 Tick).
    /// - 가판대: 붕어빵을 기다리는 동안만, 아래 막대는 남은 시간
    /// - 집에 가는 길·집 안: 데려온 고양이가 하는 말 (CatFriend.Talk)
    /// </summary>
    internal class CatMarkerView
    {
        private const float Height = 0.72f; // 고양이 발밑 기준

        private readonly GameUI ui;
        private readonly RectTransform layer;
        private readonly RectTransform bubble;
        private readonly Image bar;
        private readonly RectTransform talk;
        private readonly Text talkText;

        /// <summary>"야옹~ 배고파요" 말풍선 (손님 말풍선이 피함)</summary>
        public RectTransform Bubble => bubble;

        public CatMarkerView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            GameUISettings s = ui.Settings;
            layer = UIKit.Rect("CatMarker", canvas).Stretch();
            Image bg = UIKit.Panel(layer, "Bubble", s.card);
            bubble = bg.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(196f, 62f));
            Text text = UIKit.Label(bg.transform, "Text", "야옹~ 배고파요", 25, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Stretch(4f);
            text.rectTransform.offsetMin = new Vector2(4f, 16f);
            bar = UIKit.Bar(bg.transform, "Stay", s.barBack, s.accent);
            ((RectTransform)bar.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 9f), new Vector2(170f, 8f));
            bubble.gameObject.SetActive(false);

            Image t = UIKit.Panel(layer, "Talk", s.card);
            talk = t.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(196f, 54f));
            talkText = UIKit.Label(t.transform, "Text", "", 27, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            talkText.rectTransform.Stretch(4f);
            talk.gameObject.SetActive(false);
        }

        private void TickFriend()
        {
            CatFriend f = ui.CatFriend;
            string text = f != null && ui.Home != null && ui.Home.IsWalking && ui.Home.Fade < 0.5f && !ui.RoomWindowOpen ? f.Talk : "";
            bool show = text.Length > 0;
            if (!show)
            {
                if (talk.gameObject.activeSelf) talk.gameObject.SetActive(false);
                return;
            }
            talkText.text = text;
            talk.sizeDelta = new Vector2(Mathf.Max(110f, talkText.preferredWidth + 44f), talk.sizeDelta.y);
            WorldMarkersView.Follow(layer, ui.Camera, talk, f.transform.position + Vector3.up * (f.State == CatFriendState.Asleep ? 0.42f : Height));
        }

        public void Tick(bool inDay)
        {
            TickFriend();
            StreetCat cat = ui.Cat;
            bool show = inDay && cat != null && cat.State == CatState.Waiting;
            if (!show)
            {
                if (bubble.gameObject.activeSelf) bubble.gameObject.SetActive(false);
                return;
            }
            UIKit.SetFill(bar, cat.Stay01);
            WorldMarkersView.Follow(layer, ui.Camera, bubble, cat.transform.position + Vector3.up * Height);
        }
    }
}
