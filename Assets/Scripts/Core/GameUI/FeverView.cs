using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 피버 타임 화면 (GameUI가 만들고 매 프레임 Tick). FeverTime만 읽음.
    /// 화면 가장자리 금빛, 콤보 칸 자리에 남은 시간. 끝나기 직전에는 깜빡임
    /// </summary>
    internal class FeverView
    {
        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly Image glow, panel, bar;
        private readonly Text text;
        private float alpha;

        /// <summary>금빛은 다른 표시보다 뒤에, 칸은 위에 (canvas 맨 뒤 = 처음 만든 것)</summary>
        public FeverView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            glow = UIKit.Icon(canvas, "FeverGlow", TitleArt.EdgeGlow(), s.golden);
            glow.rectTransform.Stretch();
            glow.preserveAspect = false;
            glow.transform.SetAsFirstSibling();
            panel = UIKit.Panel(canvas, "Fever", s.golden);
            panel.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 152f), new Vector2(300f, 56f)); // 콤보 칸 자리
            text = UIKit.Label(panel.transform, "Text", "", 30, s.cardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(290f, 42f));
            bar = UIKit.Bar(panel.transform, "Bar", s.barBack, s.bad);
            ((RectTransform)bar.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(270f, 8f));
            glow.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        public void Tick(bool inDay)
        {
            FeverTime f = ui.Fever;
            bool on = inDay && f != null && f.IsFever;
            if (panel.gameObject.activeSelf != on)
            {
                panel.gameObject.SetActive(on);
                if (on) panel.transform.localScale = Vector3.one * 1.25f; // 시작할 때 톡 튀게
            }
            alpha = inDay ? Mathf.MoveTowards(alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 3f) : 0f;
            if (glow.gameObject.activeSelf != alpha > 0f) glow.gameObject.SetActive(alpha > 0f);
            if (alpha <= 0f) return;

            bool ending = on && f.TimeLeft < 3f;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * (ending ? 14f : 5f)); // 일시정지 중에는 멈춤
            Color c = s.golden;
            c.a = alpha * Mathf.Lerp(0.35f, 0.7f, wave);
            glow.color = c;
            if (!on) return;
            panel.transform.localScale = Vector3.MoveTowards(panel.transform.localScale, Vector3.one, Time.unscaledDeltaTime);
            panel.color = Color.Lerp(s.golden, Color.white, wave * 0.35f);
            text.text = $"피버 타임! {Mathf.CeilToInt(f.TimeLeft)}초";
            UIKit.SetFill(bar, f.TimeLeft01);
        }
    }
}
