using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 자동 기계 배치 (WorkshopBuilder가 부름): 보온통 옆 첫 번째 틀에 달고, 단계마다 부품이 하나씩 늘어남
    /// (반죽통과 노즐 → 뒤집개 → 레일과 집게). 겉모습만 있고 Collider는 없음. 좌표는 틀 가운데 기준
    /// </summary>
    internal static class MachineBuilder
    {
        private const float PostX = -0.7f; // 보온통과 틀 사이 틈
        private const float RailY = 1.12f;
        private static readonly Vector3 ClawRest = new Vector3(-1.25f, 0.95f, 0f); // 쉴 때는 보온통 위
        private static readonly Vector3 Tank = new Vector3(PostX, 1f, 0.5f);
        private static readonly Vector3 Nozzle = new Vector3(0f, 0.86f, 0.1f);

        /// <summary>돌려주는 목록은 단계별 부품 (0번 = 1단계부터)</summary>
        public static Transform Build(Transform stall, StallWorkshop workshop, StallUpgradeSettings settings, DayManager day, out List<GameObject> modules)
        {
            var molds = new List<Mold>(stall.GetComponentsInChildren<Mold>());
            molds.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            Mold mold = molds[0];

            Transform t = GameSceneBuilder.Empty("AutoMachine", stall, mold.transform.localPosition);
            var machine = t.gameObject.AddComponent<AutoMachine>();
            var so = new SerializedObject(machine);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "workshop").objectReferenceValue = workshop;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "mold").objectReferenceValue = mold;
            GameSceneBuilder.Prop(so, "warmer").objectReferenceValue = stall.GetComponentInChildren<Warmer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var view = t.gameObject.AddComponent<AutoMachineView>();
            var vso = new SerializedObject(view);
            GameSceneBuilder.Prop(vso, "machine").objectReferenceValue = machine;
            modules = new List<GameObject> { BuildPourer(t, vso), BuildFlipper(t, vso), BuildCarrier(t, vso) };
            GameSceneBuilder.Prop(vso, "railY").floatValue = RailY;
            GameSceneBuilder.Prop(vso, "clawRest").vector3Value = ClawRest;
            vso.ApplyModifiedPropertiesWithoutUndo();
            return t;
        }

        private static Material Body() => L.Mat("MachineBody", new Color(0.42f, 0.72f, 0.68f), 0.4f);
        private static Material Gold() => L.Mat("TierGold", new Color(0.98f, 0.74f, 0.2f), 0.7f);
        private static Material Steel() => L.Mat("WarmerSteel", L.Steel, 0.5f);

        // 1단계: 기둥 위 반죽통 + 틀 위 노즐 + 표시등
        private static GameObject BuildPourer(Transform root, SerializedObject view)
        {
            Transform t = GameSceneBuilder.Empty("Pourer", root, Vector3.zero);
            L.Part("Body", t, L.Save("MachineTank", m =>
            {
                m.Box(new Vector3(PostX, 0.03f, 0.5f), new Vector3(0.18f, 0.06f, 0.28f));
                m.Loft(new[] { new Vector3(0f, 0.09f, 0.09f), new Vector3(0.08f, 0.17f, 0.17f), new Vector3(0.32f, 0.17f, 0.17f), new Vector3(0.38f, 0.1f, 0.1f) }, 12, Tank);
            }), Body());
            L.Part("Pipes", t, L.Save("MachinePipes", m =>
            {
                m.Bar(new Vector3(PostX, 0.06f, 0.5f), Tank, 0.07f, 0.07f);
                m.Bar(Tank + Vector3.up * 0.04f, new Vector3(Nozzle.x, 1.04f, Nozzle.z), 0.05f, 0.05f);
            }), Steel());
            L.Part("Trim", t, L.Save("MachineTrim", m =>
            {
                foreach (float y in new[] { 0.09f, 0.31f })
                    m.Loft(new[] { new Vector3(y - 0.018f, 0.182f, 0.182f), new Vector3(y + 0.018f, 0.182f, 0.182f) }, 12, Tank);
                // 노즐: 아래로 갈수록 좁아짐
                m.Loft(new[] { new Vector3(0f, 0.035f, 0.035f), new Vector3(0.1f, 0.07f, 0.07f), new Vector3(0.21f, 0.07f, 0.07f) }, 10, Nozzle);
            }), Gold());
            Material batter = L.Mat("MachineBatter", L.Batter, outline: 0f);
            L.Part("Window", t, L.Cube, batter, Tank + new Vector3(0f, 0.2f, -0.165f), scale: new Vector3(0.12f, 0.14f, 0.02f));
            GameObject stream = L.Part("Stream", t, L.Save("MachineStream", m =>
                m.Loft(new[] { new Vector3(0.12f, 0.05f, 0.05f), new Vector3(0.3f, 0.026f, 0.026f), new Vector3(Nozzle.y + 0.02f, 0.03f, 0.03f) }, 8, new Vector3(Nozzle.x, 0f, Nozzle.z))), batter);
            stream.SetActive(false);
            GameObject lamp = L.Part("Lamp", t, L.Sphere, L.Mat("MachineLamp", new Color(0.35f, 0.9f, 0.4f), emissive: true, emission: 1f), Tank + new Vector3(0f, 0.43f, 0f), scale: Vector3.one * 0.11f);
            GameSceneBuilder.Prop(view, "stream").objectReferenceValue = stream;
            GameSceneBuilder.Prop(view, "lamp").objectReferenceValue = lamp.GetComponent<Renderer>();
            return t.gameObject;
        }

        // 2단계: 기둥 + 뒤집개 (평소에는 세워 둠)
        private static GameObject BuildFlipper(Transform root, SerializedObject view)
        {
            Transform t = GameSceneBuilder.Empty("Flipper", root, Vector3.zero);
            L.Part("Post", t, L.Save("MachineFlipPost", m =>
            {
                m.Box(new Vector3(PostX, 0.02f, 0f), new Vector3(0.13f, 0.04f, 0.2f));
                m.Bar(new Vector3(PostX, 0.03f, 0f), new Vector3(PostX, 0.42f, 0f), 0.06f, 0.06f);
            }), Body());
            Transform pivot = GameSceneBuilder.Empty("Pivot", t, new Vector3(PostX, 0.42f, 0f));
            pivot.localEulerAngles = new Vector3(0f, 0f, 75f);
            L.Part("Joint", pivot, L.Sphere, Gold(), scale: Vector3.one * 0.12f);
            L.Part("Arm", pivot, L.Save("MachineFlipArm", m =>
            {
                m.Bar(Vector3.zero, new Vector3(0.5f, 0f, 0f), 0.04f, 0.04f);
                m.Box(new Vector3(0.62f, 0f, 0f), new Vector3(0.28f, 0.02f, 0.3f));
            }), Steel());
            GameSceneBuilder.Prop(view, "flipper").objectReferenceValue = pivot;
            return t.gameObject;
        }

        // 3단계: 보온통까지 가는 레일 + 집게
        private static GameObject BuildCarrier(Transform root, SerializedObject view)
        {
            Transform t = GameSceneBuilder.Empty("Carrier", root, Vector3.zero);
            L.Part("Rail", t, L.Save("MachineRail", m =>
            {
                m.Bar(new Vector3(PostX, 0.42f, 0f), new Vector3(PostX, RailY, 0f), 0.05f, 0.05f);
                m.Bar(new Vector3(-1.75f, RailY, 0f), new Vector3(0.12f, RailY, 0f), 0.05f, 0.05f);
            }), Steel());
            L.Part("RailEnds", t, L.Save("MachineRailEnds", m =>
            {
                foreach (float x in new[] { -1.76f, PostX, 0.13f }) m.Sphere(new Vector3(x, RailY, 0f), Vector3.one * 0.045f, 8, 5);
            }), Gold());
            Transform claw = GameSceneBuilder.Empty("Claw", t, ClawRest);
            L.Part("Fingers", claw, L.Save("MachineClaw", m =>
            {
                m.Box(new Vector3(0f, 0.02f, 0f), new Vector3(0.2f, 0.04f, 0.12f));
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Bar(new Vector3(s * 0.09f, 0.02f, 0f), new Vector3(s * 0.2f, -0.06f, 0f), 0.03f, 0.08f);
                    m.Bar(new Vector3(s * 0.2f, -0.06f, 0f), new Vector3(s * 0.17f, -0.14f, 0f), 0.03f, 0.08f);
                }
            }), Gold());
            GameObject rope = L.Part("Rope", claw, L.Save("MachineRope", m => m.Bar(Vector3.zero, Vector3.up, 0.018f, 0.018f)), L.Mat("Dark", L.Dark, outline: 0f),
                scale: new Vector3(1f, RailY - ClawRest.y, 1f));
            GameSceneBuilder.Prop(view, "claw").objectReferenceValue = claw;
            GameSceneBuilder.Prop(view, "rope").objectReferenceValue = rope.transform;
            return t.gameObject;
        }
    }
}
