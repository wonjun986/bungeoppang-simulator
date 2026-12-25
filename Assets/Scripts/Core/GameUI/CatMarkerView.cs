using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>길고양이 머리 위 말풍선 (GameUI가 만들고 매 프레임 Tick). 붕어빵을 기다리는 동안만, 아래 막대는 남은 시간</summary>
    internal class CatMarkerView
    {
        private const float Height = 0.72f; // 고양이 발밑 기준

        private readonly GameUI ui;
        private readonly RectTransform layer;
        private readonly RectTransform bubble;
        private readonly Image bar;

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
        }

        public void Tick(bool inDay)
        {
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
