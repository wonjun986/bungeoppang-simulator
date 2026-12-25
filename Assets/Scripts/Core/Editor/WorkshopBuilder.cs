using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 방에서 포장마차 강화 배치 (GameSceneBuilder가 가판대와 집을 만든 뒤에 부름).
    /// - 방 벽의 설계도 (누르는 곳 + 부분별 단계 불빛)
    /// - 포장마차 장비: 단계마다 통째로 바뀜 (보온통, 틀, 온열등, 간판). 모델은 EquipmentModels, 겉모습이라 Collider 없음
    /// - 자동 기계: 단계마다 부품이 늘어남 (MachineBuilder)
    /// </summary>
    internal static class WorkshopBuilder
    {
        private static readonly Color Brass = new Color(0.86f, 0.64f, 0.26f);
        private static readonly Color Copper = new Color(0.8f, 0.42f, 0.24f);
        private static readonly Color Paper = new Color(0.17f, 0.33f, 0.56f);
        private static readonly Color Ink = new Color(0.86f, 0.93f, 1f);

        public static StallWorkshop Build(Transform home, StallUpgradeSettings settings, HomeShop shop, InteractionController input,
            DayManager day, out AutoMachine machine)
        {
            var workshop = home.gameObject.AddComponent<StallWorkshop>();
            Transform stall = GameObject.Find("Stall").transform;
            ClickSpot spot = BuildPlan(home.Find("Room"), workshop);

            var so = new SerializedObject(workshop);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "shop").objectReferenceValue = shop;
            GameSceneBuilder.Prop(so, "input").objectReferenceValue = input;
            GameSceneBuilder.Prop(so, "spot").objectReferenceValue = spot;
            GameSceneBuilder.Prop(so, "warmer").objectReferenceValue = stall.GetComponentInChildren<Warmer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            Equip(stall.GetComponentInChildren<Warmer>().transform.Find("Equipment"), workshop, StallPart.Warmer, EquipmentModels.Warmer);
            foreach (Mold mold in stall.GetComponentsInChildren<Mold>())
                Equip(mold.transform.Find("Base/Equipment"), workshop, StallPart.Mold, EquipmentModels.Mold);
            Transform tent = GameObject.Find("Environment").transform.Find("Tent");
            Equip(GameSceneBuilder.Empty("Heaters", tent, Vector3.zero), workshop, StallPart.Heater, BuildHeaters);
            Equip(GameSceneBuilder.Empty("Signs", tent, Vector3.zero), workshop, StallPart.Sign, BuildSigns);
            Transform auto = MachineBuilder.Build(stall, workshop, settings, day, out List<GameObject> modules);
            AddView(auto, workshop, StallPart.Machine, modules, replace: false);
            machine = auto.GetComponent<AutoMachine>();
            return workshop;
        }

        // ---- 방: 벽에 붙인 설계도 (창문 오른쪽) ----
        private static ClickSpot BuildPlan(Transform room, StallWorkshop workshop)
        {
            Transform t = GameSceneBuilder.Empty("StallPlan", room, new Vector3(1.6f, 1.5f, 2.47f));
            L.Part("Frame", t, L.Cube, L.Mat("Wood", L.Wood), scale: new Vector3(1.5f, 1.02f, 0.05f));
            L.Part("Paper", t, L.Cube, L.Mat("PlanPaper", Paper, outline: 0f), new Vector3(0f, 0f, -0.028f), scale: new Vector3(1.4f, 0.92f, 0.01f));
            L.Part("Drawing", t, PlanDrawing, L.Mat("PlanInk", Ink, emissive: true, outline: 0f, emission: 0.35f), new Vector3(0f, 0f, -0.036f));
            Material tape = L.Mat("DecorGold", Brass, outline: 0f);
            foreach (float x in new[] { -0.66f, 0.66f })
                L.Part("Pin", t, L.Sphere, tape, new Vector3(x, 0.42f, -0.04f), scale: Vector3.one * 0.045f);

            // 부분마다 그림 + 단계 불빛
            Material off = L.Mat("PlanPipOff", Paper * 0.55f, outline: 0f);
            Material on = L.Mat("PlanPipOn", new Color(1f, 0.62f, 0.14f), emissive: true, outline: 0f, emission: 0.8f);
            var parts = new (StallPart part, Color color, Vector3 size)[]
            {
                (StallPart.Warmer, L.Steel, new Vector3(0.14f, 0.07f, 0.02f)),
                (StallPart.Mold, Copper, new Vector3(0.09f, 0.09f, 0.02f)),
                (StallPart.Heater, new Color(1f, 0.45f, 0.18f), new Vector3(0.17f, 0.035f, 0.02f)),
                (StallPart.Sign, Brass, Vector3.zero),
                (StallPart.Machine, new Color(0.42f, 0.72f, 0.68f), new Vector3(0.09f, 0.11f, 0.02f)),
            };
            for (int i = 0; i < parts.Length; i++)
            {
                Transform g = GameSceneBuilder.Empty($"Level_{parts[i].part}", t, new Vector3(-0.54f + i * 0.27f, -0.29f, -0.036f));
                Material icon = L.Mat($"PlanIcon{parts[i].part}", parts[i].color, outline: 0f);
                if (parts[i].part == StallPart.Sign)
                    L.Part("Icon", g, L.Fish, icon, new Vector3(0f, 0.065f, 0f), EquipmentModels.FacingFish, new Vector3(0.2f, 0.06f, 0.2f));
                else
                    L.Part("Icon", g, L.Cube, icon, new Vector3(0f, 0.065f, 0f), scale: parts[i].size);
                var lit = new List<GameObject>();
                for (int k = 0; k < 3; k++)
                {
                    var at = new Vector3((k - 1) * 0.075f, -0.05f, 0f);
                    L.Part("Off", g, L.Sphere, off, at, scale: new Vector3(0.045f, 0.045f, 0.02f));
                    lit.Add(L.Part("On", g, L.Sphere, on, at + Vector3.back * 0.006f, scale: new Vector3(0.05f, 0.05f, 0.024f)));
                }
                AddView(g, workshop, parts[i].part, lit, replace: false);
            }
            return HomeBuilder.AddSpot(t, "포장마차 강화", "포장마차 강화하기", Vector3.zero, new Vector3(1.5f, 1.02f, 0.14f), new Vector3(0f, -0.62f, -0.05f));
        }

        // 설계도 선 그림: 천막·기둥·가판대·틀 네 개·치수선
        private static Mesh PlanDrawing => L.Save("StallPlanDrawing", m =>
        {
            const float w = 0.012f;
            void Line(float x0, float y0, float x1, float y1) => m.Bar(new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f), w, w * 0.5f);
            Line(-0.46f, 0.2f, 0f, 0.38f); Line(0f, 0.38f, 0.46f, 0.2f); Line(-0.46f, 0.2f, 0.46f, 0.2f);
            for (int i = 0; i < 8; i++)
            {
                float a = -0.46f + i * 0.115f, mid = a + 0.0575f, b = a + 0.115f;
                Line(a, 0.2f, mid, 0.15f); Line(mid, 0.15f, b, 0.2f);
            }
            foreach (float x in new[] { -0.42f, 0.42f }) Line(x, 0.17f, x, -0.13f);
            Line(-0.38f, 0.03f, 0.38f, 0.03f); Line(-0.38f, -0.13f, 0.38f, -0.13f);
            Line(-0.38f, 0.03f, -0.38f, -0.13f); Line(0.38f, 0.03f, 0.38f, -0.13f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.21f + i * 0.14f;
                Line(x - 0.045f, 0.03f, x - 0.045f, 0.065f); Line(x + 0.045f, 0.03f, x + 0.045f, 0.065f); Line(x - 0.045f, 0.065f, x + 0.045f, 0.065f);
            }
            Line(0.54f, 0.38f, 0.54f, -0.13f); Line(0.515f, 0.38f, 0.565f, 0.38f); Line(0.515f, -0.13f, 0.565f, -0.13f);
        });

        // ---- 장비: 단계마다 통째로 바뀌는 모델 (EquipmentModels) ----
        // tierRoot 아래 Tier0(있으면 처음 모습) 옆에 Tier1~3을 만들고, 지금 단계 하나만 보이게
        private static void Equip(Transform tierRoot, StallWorkshop workshop, StallPart part, System.Action<Transform, int> build)
        {
            Transform first = tierRoot.Find("Tier0");
            var tiers = new List<GameObject> { first != null ? first.gameObject : null };
            for (int tier = 1; tier <= EquipmentModels.MaxTier; tier++)
            {
                Transform t = GameSceneBuilder.Empty($"Tier{tier}", tierRoot, Vector3.zero);
                build(t, tier);
                tiers.Add(t.gameObject);
            }
            AddView(tierRoot, workshop, part, tiers, replace: true);
        }

        // 처마 밑에 매다는 것 (그림자 없음)
        private static void Hang(Transform parent, float x, float y, float z, System.Action<Transform> build)
        {
            Transform t = GameSceneBuilder.Empty("Hanging", parent, new Vector3(x, y, z));
            build(t);
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // 온열등: 손님 자리마다 하나
        private static void BuildHeaters(Transform t, int tier)
        {
            foreach (float x in new[] { -2.8f, 0f, 2.8f }) Hang(t, x, 2.1f, 1.62f, h => EquipmentModels.Heater(h, tier));
        }

        // 간판: 온열등 사이에 둘, 황금 간판은 양 끝에도
        private static void BuildSigns(Transform t, int tier)
        {
            foreach (float x in tier == EquipmentModels.MaxTier ? new[] { -4.2f, -1.4f, 1.4f, 4.2f } : new[] { -1.4f, 1.4f })
                Hang(t, x, 2.05f, 1.66f, h => EquipmentModels.Sign(h, tier));
        }

        // ---- 도우미 ----
        private static void AddView(Transform t, StallWorkshop workshop, StallPart part, List<GameObject> levels, bool replace)
        {
            var view = t.gameObject.AddComponent<StallPartView>();
            var so = new SerializedObject(view);
            GameSceneBuilder.Prop(so, "workshop").objectReferenceValue = workshop;
            GameSceneBuilder.Prop(so, "part").enumValueIndex = (int)part;
            GameSceneBuilder.Prop(so, "replace").boolValue = replace;
            SerializedProperty p = GameSceneBuilder.Prop(so, "levels");
            p.arraySize = levels.Count;
            for (int i = 0; i < levels.Count; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
                if (levels[i] != null) levels[i].SetActive(replace && i == 0); // 강화 전 모습
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
