using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 단골손님이 하는 말 (GameUI가 만들고 매 프레임 Tick). 화면 아래 가운데에 자막처럼: 프로필(이름 첫 글자), 이름, ♥, 말.
    /// 여럿이 한꺼번에 말하면 차례대로. 거스름돈을 주는 중이면 그 칸 위로 올라감
    /// </summary>
    internal class RegularTalkView
    {
        private const float Width = 960f, Height = 116f, Bottom = 70f, ChangeHeight = 94f;
        private const float HurrySeconds = 2.4f; // 다음 말이 기다리면 이만큼만 보여줌

        private readonly GameUI ui;
        private readonly RectTransform panel;
        private readonly CanvasGroup group;
        private readonly Image face;
        private readonly Text initial, title, line;
        private readonly Queue<(RegularState who, string text)> waiting = new Queue<(RegularState, string)>();
        private float age = -1f; // 0 이상이면 보이는 중

        public RegularTalkView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            GameUISettings s = ui.Settings;
            Image card = UIKit.Panel(canvas, "RegularTalk", s.card);
            panel = card.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Bottom), new Vector2(Width, Height));
            group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            face = UIKit.Panel(panel, "Face", Color.gray, roundedCorners: false);
            face.sprite = TitleArt.Circle();
            face.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(80f, 80f));
            initial = UIKit.Label(face.transform, "Text", "", 38, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            initial.rectTransform.Stretch();
            title = UIKit.Label(panel, "Name", "", 25, s.cardText, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -8f), new Vector2(Width - 136f, 34f));
            line = UIKit.Label(panel, "Line", "", 28, s.cardText, TextAnchor.MiddleLeft);
            line.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -40f), new Vector2(Width - 136f, 70f));
            line.lineSpacing = 1f;
            line.resizeTextForBestFit = true; // 두 줄을 넘는 긴 말은 조금 작게
            line.resizeTextMinSize = 20;
            line.resizeTextMaxSize = 28;
            panel.gameObject.SetActive(false);
        }

        public void Say(RegularState who, string text) => waiting.Enqueue((who, text));

        /// <summary>♥ 모은 것과 모자란 것 ("♥♥♡")</summary>
        internal static string Hearts(RegularState s, int needed, Color on)
        {
            int full = Mathf.Min(s.Hearts, needed);
            return $"<color=#{ColorUtility.ToHtmlStringRGB(on)}>{new string('♥', full)}{new string('♡', needed - full)}</color>";
        }

        public void Tick(bool inDay)
        {
            if (!inDay && waiting.Count > 0) waiting.Clear();
            float seconds = ui.Regulars != null ? ui.Regulars.Settings.talkSeconds : 5f;
            if (age >= 0f)
            {
                age += Time.deltaTime; // 일시정지 중에는 그대로
                if (!inDay || age >= (waiting.Count > 0 ? Mathf.Min(HurrySeconds, seconds) : seconds)) age = -1f;
            }
            if (age < 0f && waiting.Count > 0) Show(waiting.Dequeue());

            bool show = age >= 0f;
            if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show) return;
            float k = Mathf.SmoothStep(0f, 1f, age / 0.18f);
            group.alpha = k * Mathf.Clamp01((seconds - age) / 0.3f);
            ChangeMaker cm = ui.Input.ChangeMaker;
            panel.anchoredPosition = new Vector2(0f, Bottom + (cm != null && cm.IsActive ? ChangeHeight : 0f) - 24f * (1f - k));
        }

        private void Show((RegularState who, string text) t)
        {
            RegularProfile p = t.who.Profile;
            age = 0f;
            face.color = p.color;
            initial.text = p.name.Substring(0, 1);
            title.text = $"{p.name}   {Hearts(t.who, ui.Regulars.HeartsNeeded, ui.Settings.regular)}";
            line.text = t.text;
        }
    }
}
