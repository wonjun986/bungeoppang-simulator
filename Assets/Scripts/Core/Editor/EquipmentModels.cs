using UnityEngine;
using D = BungeoppangSim.Core.EditorTools.LowPolyDecor;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 포장마차 장비의 단계별 모델 (방에서 강화하면 통째로 바뀜, WorkshopBuilder가 배치). 겉모습만 있고 Collider·로직은 없음.
    /// 단계(tier): 0 = 처음, 1 = 구리(나무), 2 = 은빛(네온), 3 = 황금. 온열등과 간판은 0단계 모델이 없음
    /// </summary>
    internal static class EquipmentModels
    {
        public const int MaxTier = 3;
        private const float RimLift = 0.008f; // 색깔 틀은 가운데 검은 판만큼 홈을 올림

        private static Material Metal(int tier)
        {
            switch (tier)
            {
                case 1: return L.Mat("TierCopper", new Color(0.84f, 0.47f, 0.31f), 0.6f);
                case 2: return L.Mat("TierSilver", new Color(0.78f, 0.83f, 0.9f), 0.7f);
                default: return L.Mat("TierGold", new Color(0.98f, 0.74f, 0.2f), 0.7f);
            }
        }

        private static Material Hot() => L.Mat("HeaterHot", new Color(1f, 0.26f, 0.05f), emissive: true, outline: 0f, emission: 1.3f);

        // ---- 붕어빵 틀: 무쇠 → 구리 → 은빛 → 황금 ----
        /// <summary>쇠판 1 × 1.4, 바닥 y 0. 반죽 색이 잘 보이게 가운데는 모든 단계가 검은 무쇠</summary>
        public static void Mold(Transform t, int tier)
        {
            Material iron = L.Mat("MoldIron", L.Iron, 0.35f);
            Material frame = tier == 0 ? iron : Metal(tier);
            float lift = tier == 0 ? 0f : RimLift;
            L.Part("Plate", t, L.MoldPlate, frame);
            if (tier > 0)
                L.Part("Inlay", t, L.Save("MoldInlay", m => m.TaperBox(new Vector3(0f, 0.099f, 0f), new Vector2(0.84f, 1.24f), new Vector2(0.82f, 1.22f), 0.009f)),
                    L.Mat("MoldInlay", L.Iron, 0.35f, outline: 0f));
            // 홈 둘레가 살짝 솟은 테두리 + 물고기 홈
            L.Part("Rim", t, L.Fish, L.Mat("MoldRim", L.IronLight, 0.35f, outline: 0f), new Vector3(0f, 0.1f + lift, 0f), scale: new Vector3(1.24f, 0.14f, 1.2f));
            L.Part("Cavity", t, L.Fish, L.Mat("MoldCavity", L.Cavity, outline: 0f), new Vector3(0f, 0.1f + lift, 0f), scale: new Vector3(1.12f, 0.2f, 1.12f));
            L.Part("Bolts", t, L.MoldBolts, frame);
            foreach (float x in new[] { -0.25f, 0.25f })
                L.Part("Hinge", t, L.Rod6, frame, new Vector3(x, 0.1f, 0.64f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 0.18f, 0.08f));

            // 손잡이: 나무 → 나무 → 검은 고무 → 붉은 칠
            Material grip = tier == 2 ? L.Mat("GripBlack", new Color(0.16f, 0.16f, 0.2f), 0.3f)
                : tier == 3 ? L.Mat("GripRed", new Color(0.66f, 0.14f, 0.12f), 0.5f) : L.Mat("Wood", L.Wood);
            float thick = tier >= 2 ? 0.1f : 0.08f;
            L.Part("HandleBar", t, L.Cube, frame, new Vector3(0f, 0.06f, -0.74f), scale: new Vector3(0.06f, 0.03f, 0.12f));
            L.Part("Handle", t, L.Rod6, grip, new Vector3(0f, 0.06f, -1f), new Vector3(90f, 0f, 0f), new Vector3(thick, 0.4f, thick));
            float ring = thick / 0.08f;
            L.Part("HandleRings", t, L.HandleRings, frame, new Vector3(0f, 0.06f, -1.185f), new Vector3(90f, 0f, 0f), new Vector3(ring, 1f, ring));
            if (tier == 0) return;

            L.Part("Trim", t, L.Save($"MoldTrim{tier}", m =>
            {
                float ball = tier == 1 ? 0.045f : tier == 2 ? 0.05f : 0.07f;
                foreach (float x in new[] { -0.46f, 0.46f })
                foreach (float z in new[] { -0.66f, 0.66f }) m.Sphere(new Vector3(x, 0.11f, z), Vector3.one * ball, 8, 5);
                m.Sphere(new Vector3(0f, 0.06f, -1.22f), Vector3.one * (0.045f + tier * 0.008f), 8, 5); // 손잡이 끝
                if (tier < 2) return;
                foreach (float x in new[] { -0.46f, 0.46f }) m.Box(new Vector3(x, 0.115f, 0f), new Vector3(0.06f, 0.04f, 1.32f));
                foreach (float z in new[] { -0.66f, 0.66f }) m.Box(new Vector3(0f, 0.115f, z), new Vector3(0.92f, 0.04f, 0.06f));
            }), frame);
        }

        // ---- 보온통: 양철 → 2단 구리 → 은빛 열선 → 황금 (칸이 늘면 위로 쌓이니까 난간도 높아짐) ----
        /// <summary>1.4 × 0.3 × 1.8, 바닥 y 0. 난간은 가늘게 해서 안의 붕어빵이 보이게</summary>
        public static void Warmer(Transform t, int tier)
        {
            Material steel = L.Mat("WarmerSteel", L.Steel, 0.5f);
            Material body = tier == 0 ? steel : Metal(tier);
            L.Part("Body", t, L.WarmerBody, body);
            L.Part("Rack", t, L.WarmerRack, steel);
            L.Part("Inside", t, L.Cube, L.Mat("WarmerInside", L.WarmerInside, outline: 0f), new Vector3(0f, 0.265f, 0f),
                scale: new Vector3(1.28f, 0.01f, 1.68f));
            if (tier < 2)
            {
                Material dark = L.Mat("Dark", L.Dark, outline: 0f);
                foreach (float x in new[] { -0.4f, 0f, 0.4f })
                    L.Part("Vent", t, L.Cube, dark, new Vector3(x, 0.13f, -0.905f), scale: new Vector3(0.25f, 0.03f, 0.01f));
            }
            else
            {
                L.Part("Coil", t, L.Save("WarmerCoil", m =>
                {
                    foreach (float y in new[] { 0.08f, 0.18f }) m.Bar(new Vector3(-0.56f, y, -0.905f), new Vector3(0.56f, y, -0.905f), 0.03f, 0.03f);
                }), Hot());
            }
            if (tier == 0) return;

            L.Part("Rails", t, L.Save($"WarmerRails{tier}", m =>
            {
                float top = tier == 3 ? 0.68f : 0.5f, post = tier == 1 ? 0.04f : 0.05f;
                foreach (float x in new[] { -0.66f, 0.66f })
                foreach (float z in new[] { -0.86f, 0.86f })
                {
                    m.Box(new Vector3(x, (0.26f + top) * 0.5f, z), new Vector3(post, top - 0.26f, post));
                    m.Sphere(new Vector3(x, top + 0.02f, z), Vector3.one * (0.035f + tier * 0.008f), 8, 5);
                }
                for (float y = 0.5f; y <= top + 0.01f; y += 0.18f)
                {
                    foreach (float z in new[] { -0.86f, 0.86f }) m.Bar(new Vector3(-0.66f, y, z), new Vector3(0.66f, y, z), 0.025f, 0.025f);
                    foreach (float x in new[] { -0.66f, 0.66f }) m.Bar(new Vector3(x, y, -0.86f), new Vector3(x, y, 0.86f), 0.025f, 0.025f);
                }
            }), body);
        }

        // ---- 온열등: (없음) → 작은 것 → 두 줄 → 황금 세 줄. 처마에 매달림, 아래쪽이 빛남 ----
        public static void Heater(Transform t, int tier)
        {
            float half = tier == 1 ? 0.3f : tier == 2 ? 0.52f : 0.7f, depth = 0.06f + tier * 0.06f;
            L.Part("Body", t, L.Save($"HeaterBody{tier}", m =>
            {
                m.Box(new Vector3(0f, 0.05f, 0f), new Vector3(half * 2f, 0.07f, depth));
                foreach (float x in new[] { -half, half }) m.Box(new Vector3(x, 0.02f, 0f), new Vector3(0.05f, 0.14f, depth + 0.02f));
                foreach (float x in new[] { -half * 0.75f, half * 0.75f }) m.Bar(new Vector3(x, 0.08f, 0f), new Vector3(x, 0.32f, 0f), 0.02f, 0.02f);
                if (tier == 3)
                    foreach (float x in new[] { -half, half }) m.Sphere(new Vector3(x, 0.12f, 0f), Vector3.one * 0.06f, 8, 5);
            }), Metal(tier));
            L.Part("Tubes", t, L.Save($"HeaterTubes{tier}", m =>
            {
                for (int i = 0; i < tier; i++)
                {
                    float z = (i - (tier - 1) * 0.5f) * 0.075f;
                    m.Bar(new Vector3(-half + 0.03f, 0f, z), new Vector3(half - 0.03f, 0f, z), 0.04f, 0.04f);
                }
            }), Hot());
        }

        // ---- 간판: (없음) → 나무 → 네온 → 황금 전구 간판. 처마에 매달림, 가판대 뒤(-Z)에서 보는 쪽이 앞 ----
        public static void Sign(Transform t, int tier)
        {
            float w = tier == 3 ? 0.96f : 0.84f, h = tier == 3 ? 0.54f : 0.44f;
            L.Part("Wires", t, L.Save($"SignWires{tier}", m =>
            {
                foreach (float x in new[] { -w * 0.35f, w * 0.35f }) m.Bar(new Vector3(x, h * 0.5f, 0f), new Vector3(x, 0.4f, 0f), 0.012f, 0.012f);
            }), L.Mat("Dark", L.Dark, outline: 0f));
            if (tier == 2)
            {
                L.Part("Board", t, L.Cube, L.Mat("DecorNeonBoard", D.NeonBoard), scale: new Vector3(w, h, 0.04f));
                Transform neon = GameSceneBuilder.Empty("Neon", t, new Vector3(0f, 0f, -0.03f));
                neon.localScale = Vector3.one * 0.82f;
                L.Part("Body", neon, D.NeonBody, L.Mat("DecorNeonOrange", D.NeonOrange, emissive: true, emission: 0.85f));
                L.Part("Detail", neon, D.NeonDetail, L.Mat("DecorNeonPink", D.NeonPink, emissive: true, emission: 0.85f));
                return;
            }
            if (tier == 3)
            {
                L.Part("Frame", t, L.Cube, Metal(3), scale: new Vector3(w, h, 0.04f));
                L.Part("Board", t, L.Cube, L.Mat("SignRed", new Color(0.55f, 0.1f, 0.1f), outline: 0f), new Vector3(0f, 0f, -0.018f), scale: new Vector3(w - 0.14f, h - 0.14f, 0.02f));
                L.Part("Bulbs", t, L.Save("SignBulbs", m =>
                {
                    for (int i = 0; i < 7; i++)
                        foreach (float y in new[] { -1f, 1f }) m.Sphere(new Vector3((i - 3) * 0.148f, y * (h * 0.5f - 0.035f), -0.03f), Vector3.one * 0.022f, 6, 4);
                    for (int i = 0; i < 3; i++)
                        foreach (float x in new[] { -1f, 1f }) m.Sphere(new Vector3(x * (w * 0.5f - 0.035f), (i - 1) * 0.12f, -0.03f), Vector3.one * 0.022f, 6, 4);
                }), GameSceneBuilder.BulbMat());
            }
            else L.Part("Board", t, L.Cube, L.Mat("Wood", L.Wood), scale: new Vector3(w, h, 0.05f));
            L.Part("Fish", t, L.Fish, tier == 3 ? Metal(3) : L.Mat("Bungeoppang", L.Baked, 0.3f), new Vector3(0f, 0f, -0.035f), FacingFish, new Vector3(0.62f, 0.4f, 0.62f));
        }

        /// <summary>누워 있는 붕어빵 모델을 세워서 옆모습이 가판대 뒤(-Z)를 보게</summary>
        public static Vector3 FacingFish => Quaternion.LookRotation(Vector3.left, Vector3.back).eulerAngles;
    }
}
