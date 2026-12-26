using UnityEngine;
using UnityEngine.UI;

namespace BungeoppangSim.Core
{
    /// <summary>자동 기계가 반죽을 붓고 속을 기다릴 때 틀 위에 "속 넣기" (GameUI가 만들고 매 프레임 Tick)</summary>
    internal class MachineLabelView
    {
        private static readonly Vector3 LabelOffset = new Vector3(0f, 0.12f, 0.42f); // 굽기 타이머와 같은 자리

        private readonly GameUI ui;
        private readonly RectTransform layer;
        private readonly Image panel;

        public MachineLabelView(GameUI ui, RectTransform canvas)
        {
            this.ui = ui;
            layer = UIKit.Rect("MachineLabel", canvas).Stretch();
            panel = UIKit.Panel(layer, "NeedsFilling", ui.Settings.accent);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(168f, 52f));
            UIKit.Label(panel.transform, "Text", "속 넣기", 32, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Stretch(4f);
            panel.gameObject.SetActive(false);
        }

        public void Tick(bool inDay)
        {
            AutoMachine m = ui.Machine;
            if (m == null || !inDay || !m.NeedsFilling)
            {
                if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
                return;
            }
            WorldMarkersView.Follow(layer, ui.Camera, panel.rectTransform, m.Mold.transform.TransformPoint(LabelOffset));
            ui.Labels.Take(panel.rectTransform);
        }
    }
}
