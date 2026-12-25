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
    /// - 포장마차 장식: 강화 단계마다 하나씩 켜짐 (보온통 황동 장식, 틀 구리 장식, 온열등, 붕어빵 간판). 장식이라 Collider 없음
    /// </summary>
    internal static class WorkshopBuilder
    {
        private static readonly Color Brass = new Color(0.86f, 0.64f, 0.26f);
        private static readonly Color Copper = new Color(0.8f, 0.42f, 0.24f);
        private static readonly Color Paper = new Color(0.17f, 0.33f, 0.56f);
        private static readonly Color Ink = new Color(0.86f, 0.93f, 1f);

        public static StallWorkshop Build(Transform home, StallUpgradeSettings settings, HomeShop shop, InteractionController input)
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

            DressWarmer(stall.GetComponentInChildren<Warmer>().transform, workshop);
            foreach (Mold mold in stall.GetComponentsInChildren<Mold>()) DressMold(mold.transform, workshop);
            Transform tent = GameObject.Find("Environment").transform.Find("Tent");
            BuildHeaters(tent, workshop);
            BuildSigns(tent, workshop);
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
            };
            for (int i = 0; i < parts.Length; i++)
            {
                Transform g = GameSceneBuilder.Empty($"Level_{parts[i].part}", t, new Vector3(-0.51f + i * 0.34f, -0.29f, -0.036f));
                Material icon = L.Mat($"PlanIcon{parts[i].part}", parts[i].color, outline: 0f);
                if (parts[i].part == StallPart.Sign)
                    L.Part("Icon", g, L.Fish, icon, new Vector3(0f, 0.065f, 0f), FacingFish, new Vector3(0.2f, 0.06f, 0.2f));
                else
                    L.Part("Icon", g, L.Cube, icon, new Vector3(0f, 0.065f, 0f), scale: parts[i].size);
                var lit = new List<GameObject>();
                for (int k = 0; k < 3; k++)
                {
                    var at = new Vector3((k - 1) * 0.075f, -0.05f, 0f);
                    L.Part("Off", g, L.Sphere, off, at, scale: new Vector3(0.045f, 0.045f, 0.02f));
                    lit.Add(L.Part("On", g, L.Sphere, on, at + Vector3.back * 0.006f, scale: new Vector3(0.05f, 0.05f, 0.024f)));
                }
                AddView(g, workshop, parts[i].part, lit);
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

        // ---- 보온통: 황동 테두리 → 옆면 띠와 모서리 구슬 → 앞쪽 열선 ----
        private static void DressWarmer(Transform warmer, StallWorkshop workshop)
        {
            Transform t = GameSceneBuilder.Empty("Upgrades", warmer, Vector3.zero);
            Material brass = L.Mat("Brass", Brass, 0.6f);
            GameObject trim = L.Part("Trim", t, L.Save("WarmerTrim", m =>
            {
                foreach (float z in new[] { -0.88f, 0.88f }) m.Box(new Vector3(0f, 0.29f, z), new Vector3(1.44f, 0.05f, 0.05f));
                foreach (float x in new[] { -0.69f, 0.69f }) m.Box(new Vector3(x, 0.29f, 0f), new Vector3(0.05f, 0.05f, 1.72f));
            }), brass);
            GameObject corners = L.Part("Corners", t, L.Save("WarmerCorners", m =>
            {
                foreach (float x in new[] { -0.69f, 0.69f })
                foreach (float z in new[] { -0.88f, 0.88f })
                {
                    m.Box(new Vector3(x, 0.14f, z), new Vector3(0.07f, 0.28f, 0.07f));
                    m.Sphere(new Vector3(x, 0.35f, z), Vector3.one * 0.055f, 8, 5);
                }
            }), brass);
            GameObject coil = L.Part("Coil", t, L.Save("WarmerCoil", m =>
            {
                foreach (float y in new[] { 0.07f, 0.19f }) m.Bar(new Vector3(-0.6f, y, -0.915f), new Vector3(0.6f, y, -0.915f), 0.03f, 0.03f);
            }), HotMat());
            AddView(t, workshop, StallPart.Warmer, new List<GameObject> { trim, corners, coil });
        }

        // ---- 틀: 손잡이 끝 황동 → 옆 구리 띠 → 앞뒤 구리 띠와 못 ----
        private static void DressMold(Transform mold, StallWorkshop workshop)
        {
            Transform t = GameSceneBuilder.Empty("Upgrades", mold, Vector3.zero);
            Material copper = L.Mat("Copper", Copper, 0.6f);
            GameObject handle = L.Part("HandleCap", t, L.Save("MoldHandleCap", m =>
            {
                m.Sphere(new Vector3(0f, 0.06f, -1.21f), Vector3.one * 0.06f, 8, 5);
                m.Box(new Vector3(0f, 0.06f, -0.82f), new Vector3(0.12f, 0.1f, 0.05f));
            }), L.Mat("Brass", Brass, 0.6f));
            GameObject sides = L.Part("SideRails", t, L.Save("MoldSideRails", m =>
            {
                foreach (float x in new[] { -0.49f, 0.49f }) m.Box(new Vector3(x, 0.07f, 0f), new Vector3(0.04f, 0.09f, 1.36f));
            }), copper);
            GameObject ends = L.Part("EndRails", t, L.Save("MoldEndRails", m =>
            {
                foreach (float z in new[] { -0.68f, 0.68f }) m.Box(new Vector3(0f, 0.07f, z), new Vector3(1.02f, 0.09f, 0.04f));
                foreach (float x in new[] { -0.49f, 0.49f })
                foreach (float z in new[] { -0.68f, 0.68f }) m.Sphere(new Vector3(x, 0.12f, z), Vector3.one * 0.035f, 6, 4);
            }), copper);
            AddView(t, workshop, StallPart.Mold, new List<GameObject> { handle, sides, ends });
        }

        // ---- 천막: 손님 쪽 처마 밑 온열등 (가운데 → 왼쪽 → 오른쪽) ----
        private static void BuildHeaters(Transform tent, StallWorkshop workshop)
        {
            Transform t = GameSceneBuilder.Empty("Heaters", tent, Vector3.zero);
            Mesh body = L.Save("HeaterBody", m =>
            {
                m.Box(new Vector3(0f, 0.05f, 0f), new Vector3(1.1f, 0.07f, 0.2f));
                foreach (float x in new[] { -0.55f, 0.55f }) m.Box(new Vector3(x, 0.02f, 0f), new Vector3(0.05f, 0.14f, 0.22f));
                foreach (float x in new[] { -0.4f, 0.4f }) m.Bar(new Vector3(x, 0.08f, 0f), new Vector3(x, 0.32f, 0f), 0.02f, 0.02f);
            });
            Mesh tubes = L.Save("HeaterTubes", m =>
            {
                foreach (float z in new[] { -0.05f, 0.05f }) m.Bar(new Vector3(-0.52f, 0f, z), new Vector3(0.52f, 0f, z), 0.04f, 0.04f);
            });
            var levels = new List<GameObject>();
            foreach (float x in new[] { 0f, -2.8f, 2.8f })
            {
                Transform h = GameSceneBuilder.Empty("Heater", t, new Vector3(x, 2.1f, 1.62f));
                NoShadow(L.Part("Body", h, body, L.Mat("WarmerSteel", L.Steel, 0.5f)));
                NoShadow(L.Part("Tubes", h, tubes, HotMat()));
                levels.Add(h.gameObject);
            }
            AddView(t, workshop, StallPart.Heater, levels);
        }

        // ---- 붕어빵 모양 등 간판 (왼쪽 → 오른쪽 → 양 끝 큰 것) ----
        private static void BuildSigns(Transform tent, StallWorkshop workshop)
        {
            Transform t = GameSceneBuilder.Empty("FishSigns", tent, Vector3.zero);
            var levels = new List<GameObject> { Sign(t, 1f, -1.4f), Sign(t, 1f, 1.4f) };
            Transform pair = GameSceneBuilder.Empty("Pair", t, Vector3.zero);
            Sign(pair, 1.25f, -4.15f);
            Sign(pair, 1.25f, 4.15f);
            levels.Add(pair.gameObject);
            AddView(t, workshop, StallPart.Sign, levels);
        }

        private static GameObject Sign(Transform parent, float size, float x)
        {
            Transform s = GameSceneBuilder.Empty("Sign", parent, new Vector3(x, 2.05f, 1.66f));
            s.localScale = Vector3.one * size;
            NoShadow(L.Part("Fish", s, L.Fish, L.Mat("FishSign", new Color(1f, 0.55f, 0.12f), emissive: true, emission: 0.55f),
                Vector3.zero, FacingFish, new Vector3(0.6f, 0.5f, 0.6f)));
            NoShadow(L.Part("Wires", s, L.Save("FishSignWires", m =>
            {
                foreach (float wx in new[] { -0.14f, 0.14f }) m.Bar(new Vector3(wx, 0.08f, 0f), new Vector3(wx, 0.36f, 0f), 0.012f, 0.012f);
            }), L.Mat("Dark", L.Dark, outline: 0f)));
            return s.gameObject;
        }

        // ---- 도우미 ----
        // 누워 있는 붕어빵 모델을 세워서 옆모습이 가판대 뒤(-Z)를 보게
        private static Vector3 FacingFish => Quaternion.LookRotation(Vector3.left, Vector3.back).eulerAngles;

        private static Material HotMat() => L.Mat("HeaterHot", new Color(1f, 0.26f, 0.05f), emissive: true, outline: 0f, emission: 1.3f);

        private static void NoShadow(GameObject go) => go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        private static void AddView(Transform t, StallWorkshop workshop, StallPart part, List<GameObject> levels)
        {
            var view = t.gameObject.AddComponent<StallPartView>();
            var so = new SerializedObject(view);
            GameSceneBuilder.Prop(so, "workshop").objectReferenceValue = workshop;
            GameSceneBuilder.Prop(so, "part").enumValueIndex = (int)part;
            SerializedProperty p = GameSceneBuilder.Prop(so, "levels");
            p.arraySize = levels.Count;
            for (int i = 0; i < levels.Count; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
                levels[i].SetActive(false); // 강화 전 모습
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
