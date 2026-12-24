using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 틀 디버그 표시 (F3으로 켜고 끔, GameUI가 만들고 매 프레임 Tick). 상태 머신·밸런스 수치를 볼 때 씀.
    /// - 틀마다 (틀 앞쪽 아래): 상태, 반죽량(넘침·붓는 중), 앞·뒤 굽기 정도와 판정, 아래로 간 면, 속
    /// - 화면 위 가운데: 손에 든 도구, 끌고 있는지, 게임 단계, 시간 배율
    /// 원래 Codex(Debug) 요청이던 것 (12/19). 원준 요청으로 Claude가 Core에 만듦 (12/25).
    /// </summary>
    internal class MoldDebugView
    {
        private class MoldLabel
        {
            public Mold mold;
            public int number;
            public RectTransform root;
            public Text text;
        }

        // 틀 기준 표시 위치: 손잡이 앞쪽 (틀·김을 가리지 않게)
        private static readonly Vector3 LabelOffset = new Vector3(0f, 0f, -1.25f);

        private readonly GameUI ui;
        private readonly RectTransform layer;
        private readonly List<MoldLabel> labels = new List<MoldLabel>();
        private readonly Text statusText;

        public bool Shown { get; private set; }

        public MoldDebugView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            layer = UIKit.Rect("MoldDebug", canvas).Stretch();
            var back = new Color(0f, 0f, 0f, 0.72f);

            Mold[] molds = Object.FindObjectsByType<Mold>(FindObjectsInactive.Exclude)
                .OrderBy(m => m.transform.position.x).ToArray();
            for (int i = 0; i < molds.Length; i++)
            {
                Image bg = UIKit.Panel(layer, $"Mold{i + 1}", back);
                bg.raycastTarget = false;
                RectTransform rt = bg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(270f, 132f);
                Text t = UIKit.Label(bg.transform, "Text", "", 21, Color.white, TextAnchor.UpperLeft);
                t.rectTransform.Stretch(10f);
                t.raycastTarget = false;
                labels.Add(new MoldLabel { mold = molds[i], number = i + 1, root = rt, text = t });
            }

            Image statusBg = UIKit.Panel(layer, "Status", back);
            statusBg.raycastTarget = false;
            statusBg.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(760f, 40f));
            statusText = UIKit.Label(statusBg.transform, "Text", "", 21, Color.white, TextAnchor.MiddleCenter);
            statusText.rectTransform.Stretch(6f);
            statusText.raycastTarget = false;

            layer.gameObject.SetActive(false);
        }

        public void SetShown(bool shown)
        {
            Shown = shown;
            layer.gameObject.SetActive(shown);
        }

        public void Toggle() => SetShown(!Shown);

        public void Tick()
        {
            if (!Shown) return;
            Camera cam = ui.Camera;
            foreach (MoldLabel l in labels)
            {
                if (l.mold == null) continue;
                Follow(cam, l.root, l.mold.transform.TransformPoint(LabelOffset));
                l.text.text = Describe(l);
            }

            InteractionController input = ui.Input;
            statusText.text = $"[F3 디버그]  도구 {input.CurrentTool} · 끄는 중 {(input.IsDragging ? "예" : "아니요")} · " +
                              $"단계 {ui.DayManager.Phase} · 시간 배율 {Time.timeScale:0.##}";
        }

        private string Describe(MoldLabel l)
        {
            Mold m = l.mold;
            MoldSettings ms = m.Settings;
            string batter = $"반죽 {m.BatterAmount:0.00}";
            if (m.IsOverflowed) batter += " <color=#FF7A6A>넘침</color>";
            if (m.IsPouring) batter += " 붓는 중";
            string front = $"앞 {m.FrontDoneness:0.00} {Level(ms, m.FrontDoneness)}";
            string back = $"뒤 {m.BackDoneness:0.00} {Level(ms, m.BackDoneness)}";
            return $"<b>틀 {l.number}</b>  {m.State}\n{batter}\n{front} · {back}\n아래: {(m.FrontIsDown ? "앞" : "뒤")}면 · 속 {m.Filling}";
        }

        private static string Level(MoldSettings ms, float doneness)
        {
            if (ms == null) return "";
            switch (ms.GetCookLevel(doneness))
            {
                case CookLevel.Undercooked: return "<color=#BBBBBB>덜</color>";
                case CookLevel.Perfect: return "<color=#7CE07A>딱</color>";
                case CookLevel.Overcooked: return "<color=#FFC15A>진함</color>";
                default: return "<color=#FF7A6A>탐</color>";
            }
        }

        // 월드 위치 → 화면 위치. 카메라 뒤면 숨기고, 화면 가장자리에서는 안쪽으로 붙임
        private void Follow(Camera cam, RectTransform rt, Vector3 world)
        {
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool visible = sp.z > 0.1f;
            if (rt.gameObject.activeSelf != visible) rt.gameObject.SetActive(visible);
            if (!visible) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, sp, null, out Vector2 local);
            // 화면 밖으로 잘리지 않게 (양 끝 틀)
            float halfW = layer.rect.width * 0.5f - rt.sizeDelta.x * 0.5f - 10f;
            float halfH = layer.rect.height * 0.5f;
            local.x = Mathf.Clamp(local.x, -halfW, halfW);
            local.y = Mathf.Clamp(local.y, -halfH + rt.sizeDelta.y + 70f, halfH - 10f);
            rt.anchoredPosition = local;
        }
    }
}
