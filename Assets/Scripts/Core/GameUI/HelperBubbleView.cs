using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 조수 말풍선 (GameUI가 만들고 매 프레임 Tick). 조수가 제자리에 있고 화면에 보이면 머리 위,
    /// 안 보이거나 돈을 주우러 나가 있으면 화면 오른쪽 아래에 (손님 주문 말풍선·틀과 안 겹치게).
    /// </summary>
    internal class HelperBubbleView
    {
        private const float Height = 1.72f;    // 발밑 기준 머리 위
        private const float Edge = 30f;        // 화면 끝에서 띄우는 거리
        private const float TopMargin = 175f;  // 위쪽 HUD (날짜·시간·매출)
        private const float PinnedY = 165f;    // 화면 끝에 붙일 때 높이 (아래에서. 보기 전환 칸 위)
        private const float PopSeconds = 0.16f;

        private readonly GameUI ui;
        private readonly RectTransform layer;
        private readonly RectTransform bubble;
        private readonly RectTransform tail;
        private readonly Image tag;
        private readonly Text text;
        private string shown;
        private float age;

        /// <summary>조수 말풍선 (손님 말풍선이 피함)</summary>
        public RectTransform Bubble => bubble;

        public HelperBubbleView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            GameUISettings s = ui.Settings;
            layer = UIKit.Rect("HelperBubble", canvas).Stretch();
            Image card = UIKit.Panel(layer, "Bubble", s.card);
            bubble = card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300f, 84f));
            Image tailImage = UIKit.Panel(card.transform, "Tail", s.card, roundedCorners: false);
            tail = tailImage.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            tail.localEulerAngles = new Vector3(0f, 0f, 45f);
            tag = UIKit.Panel(card.transform, "Tag", s.accent);
            tag.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 2f), new Vector2(74f, 32f));
            UIKit.Label(tag.transform, "Text", "조수", 21, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch(1f);
            text = UIKit.Label(card.transform, "Text", "", 25, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Stretch();
            text.rectTransform.offsetMin = new Vector2(12f, 8f);
            text.rectTransform.offsetMax = new Vector2(-12f, -16f);
            bubble.gameObject.SetActive(false);
        }

        public void Tick(bool visible)
        {
            HelperAdvice advice = ui.HelperAdvice;
            string say = visible && advice != null && ui.Helper != null ? advice.Current : null;
            if (say != shown)
            {
                shown = say;
                age = 0f;
                if (say != null)
                {
                    text.text = say;
                    tag.color = advice.CurrentIsUrgent ? ui.Settings.bad : ui.Settings.accent;
                    int lines = say.Split('\n').Length;
                    bubble.sizeDelta = new Vector2(Mathf.Clamp(text.preferredWidth + 44f, 200f, 420f), 26f + lines * 36f);
                }
            }
            bool show = say != null && ui.Camera != null;
            if (bubble.gameObject.activeSelf != show) bubble.gameObject.SetActive(show);
            if (!show) return;

            age += Time.unscaledDeltaTime;
            Vector2 half = layer.rect.size * 0.5f, size = bubble.sizeDelta;
            Vector3 sp = ui.Camera.WorldToScreenPoint(ui.Helper.Position + Vector3.up * Height);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, null, out Vector2 at);
            bool over = ui.Helper.AtHome && sp.z > 0.1f && Mathf.Abs(at.x) < half.x - 20f && at.y > -half.y + 160f;
            if (over)
            {
                at.x = Mathf.Clamp(at.x, -half.x + Edge + size.x * 0.5f, half.x - Edge - size.x * 0.5f);
                at.y = Mathf.Min(at.y, half.y - TopMargin - size.y);
            }
            else at = new Vector2(half.x - Edge - size.x * 0.5f, PinnedY - half.y);
            if (tail.gameObject.activeSelf != over) tail.gameObject.SetActive(over);
            bubble.anchoredPosition = at;
            bubble.localScale = Vector3.one * Mathf.SmoothStep(0.6f, 1f, age / PopSeconds);
        }
    }
}
