using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 오늘의 도전 칸 (왼쪽 아래, 콤보 칸 위. GameUI가 만들고 매 프레임 Tick). DailyChallenge만 읽음.
    /// 이름, 지금까지 센 수 / 다음 별에 필요한 수, 받은 별. 셀 때마다 살짝 튀고, 다 받으면 "성공!"
    /// </summary>
    internal class ChallengeView
    {
        private static readonly Color StarOff = new Color(1f, 1f, 1f, 0.3f);

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly RectTransform panel;
        private readonly Text stars, label, count;
        private readonly Image bar;

        public ChallengeView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            Image bg = UIKit.Panel(canvas, "Challenge", s.panel);
            panel = bg.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 216f), new Vector2(300f, 100f));
            UIKit.Label(panel, "Title", "오늘의 도전", 21, s.accent, TextAnchor.MiddleLeft, FontStyle.Bold)
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(160f, 28f));
            stars = UIKit.Label(panel, "Stars", "", 26, s.golden, TextAnchor.MiddleRight, FontStyle.Bold);
            stars.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -7f), new Vector2(110f, 30f));
            label = UIKit.Label(panel, "Label", "", 24, s.text, TextAnchor.MiddleLeft, FontStyle.Bold);
            label.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 26f), new Vector2(190f, 34f));
            label.resizeTextForBestFit = true; // 긴 이름은 조금 작게
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = 24;
            count = UIKit.Label(panel, "Count", "", 25, s.text, TextAnchor.MiddleRight, FontStyle.Bold);
            count.rectTransform.Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 26f), new Vector2(84f, 34f));
            bar = UIKit.Bar(panel, "Bar", s.barBack, s.accent);
            ((RectTransform)bar.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(270f, 9f));
            panel.gameObject.SetActive(false);
        }

        public void OnProgress(DailyChallenge c) => panel.localScale = Vector3.one * 1.06f;

        public void Tick(bool inDay)
        {
            DailyChallenge c = ui.Challenge;
            bool show = inDay && c != null && c.Today != null;
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show) return;
            panel.localScale = Vector3.MoveTowards(panel.localScale, Vector3.one, Time.unscaledDeltaTime * 0.4f);
            label.text = c.Today.label;
            stars.text = Stars(c.Stars, c.StarCount, s.golden);
            count.text = c.IsDone ? "성공!" : $"{c.Progress}<size=20> / {c.NextGoal}</size>";
            count.color = c.IsDone ? s.good : s.text;
            bar.color = c.IsDone ? s.good : s.accent;
            UIKit.SetFill(bar, c.IsDone ? 1f : (float)c.Progress / Mathf.Max(1, c.NextGoal));
        }

        /// <summary>받은 별과 남은 별 ("★★☆")</summary>
        internal static string Stars(int on, int all, Color color, Color? off = null) =>
            $"<color=#{ColorUtility.ToHtmlStringRGBA(color)}>{new string('★', on)}</color>" +
            $"<color=#{ColorUtility.ToHtmlStringRGBA(off ?? StarOff)}>{new string('☆', all - on)}</color>";
    }
}
