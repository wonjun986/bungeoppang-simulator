using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 굽는 중인 틀 위 타이머 (GameUI가 만들고 매 프레임 Tick). BakeTimer만 읽음.
    /// - 기다리기(어두운 칸) "뒤집기 5" → 지금(초록) "뒤집기! 2" → 늦음(주황) "빨리! 3" / "조금 탐 2" → 탐(빨강) "탔어요"
    /// - 뒤집고 나면 같은 순서로 "꺼내기". 아래 막대는 그 단계의 남은 시간
    /// - 자동 기계가 대신 해 주는 일이면 "자동 5" (안 눌러도 됨)
    /// </summary>
    internal class BakeTimerView
    {
        private class Label
        {
            public Mold mold;
            public Image panel;
            public Text text;
            public Image bar;
            public BakeAction action;
            public BakeStage stage;
            public float stageSeconds; // 이 단계가 시작될 때 남은 초 (막대 길이 기준)
        }

        // 틀 기준 표시 위치: 틀 뒤쪽 끝 위 (굽는 색을 가리지 않게)
        private static readonly Vector3 LabelOffset = new Vector3(0f, 0.12f, 0.42f);

        private const float Pulse = 0.06f; // 지금 할 때 커졌다 작아졌다 하는 정도

        private readonly GameUI ui;
        private readonly GameUISettings s;
        private readonly RectTransform layer;
        private readonly List<Label> labels = new List<Label>();

        public BakeTimerView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            s = ui.Settings;
            layer = UIKit.Rect("BakeTimers", canvas).Stretch();
            foreach (Mold mold in Object.FindObjectsByType<Mold>(FindObjectsInactive.Exclude))
            {
                Image panel = UIKit.Panel(layer, "BakeTimer", s.panel);
                panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(168f, 62f));
                Text text = UIKit.Label(panel.transform, "Text", "", 32, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                text.rectTransform.Stretch(4f);
                text.rectTransform.offsetMin = new Vector2(4f, 16f);
                Image bar = UIKit.Bar(panel.transform, "Bar", s.barBack, Color.white);
                ((RectTransform)bar.transform.parent).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(144f, 8f));
                panel.gameObject.SetActive(false);
                labels.Add(new Label { mold = mold, panel = panel, text = text, bar = bar });
            }
        }

        public void Tick(bool inDay)
        {
            foreach (Label l in labels)
            {
                bool show = BakeTimer.TryGet(l.mold, out BakeTimer t) && inDay;
                if (!show)
                {
                    l.stageSeconds = 0f;
                    if (l.panel.gameObject.activeSelf) l.panel.gameObject.SetActive(false);
                    continue;
                }
                if (l.stageSeconds <= 0f || t.Stage != l.stage || t.Action != l.action)
                {
                    l.stage = t.Stage;
                    l.action = t.Action;
                    l.stageSeconds = Mathf.Max(0.01f, t.Seconds);
                }
                l.panel.color = StageColor(t.Stage);
                bool auto = ui.Machine != null && t.Stage != BakeStage.Burnt && ui.Machine.Handles(l.mold, t.Action);
                l.text.text = auto ? $"자동 {Mathf.CeilToInt(t.Seconds)}" : Describe(t);
                UIKit.SetFill(l.bar, t.Seconds / l.stageSeconds);
                WorldMarkersView.Follow(layer, ui.Camera, l.panel.rectTransform, l.mold.transform.TransformPoint(LabelOffset));
                // 지금 할 때: 살짝 커졌다 작아졌다
                bool pulse = t.Stage == BakeStage.Now && !auto;
                ui.Labels.Take(l.panel.rectTransform, pulse ? l.panel.rectTransform.sizeDelta.y * Pulse : 0f); // 가장 커졌을 때 크기로
                if (pulse) l.panel.rectTransform.localScale *= 1f + Pulse * Mathf.Sin(Time.time * 9f);
            }
        }

        private Color StageColor(BakeStage stage) =>
            stage == BakeStage.Now ? s.good : stage == BakeStage.Late ? s.accent : stage == BakeStage.Burnt ? s.bad : s.panel;

        private static string Describe(BakeTimer t)
        {
            string action = t.Action == BakeAction.Flip ? "뒤집기" : "꺼내기";
            int seconds = Mathf.CeilToInt(t.Seconds);
            switch (t.Stage)
            {
                case BakeStage.Wait: return $"{action} {seconds}";
                case BakeStage.Now: return $"{action}! {seconds}";
                case BakeStage.Late: return $"{(t.Overcooked ? "조금 탐" : "빨리!")} {seconds}";
                default: return "탔어요";
            }
        }
    }
}
