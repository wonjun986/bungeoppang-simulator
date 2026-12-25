using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>집 로우폴리 메시와 색 (겉모습: 지붕·박공, 방 안: 이불·밥상·스탠드 등). HomeBuilder가 사용</summary>
    public static class LowPolyHome
    {
        // ---- 색 ----
        public static readonly Color Wall = new Color(0.86f, 0.76f, 0.62f);
        public static readonly Color WallBase = new Color(0.5f, 0.42f, 0.38f);
        public static readonly Color RoofTile = new Color(0.27f, 0.36f, 0.45f);
        public static readonly Color DoorWood = new Color(0.62f, 0.3f, 0.2f);
        public static readonly Color Frame = new Color(0.36f, 0.24f, 0.17f);
        public static readonly Color Leaf = new Color(0.33f, 0.55f, 0.32f);
        public static readonly Color Pot = new Color(0.72f, 0.42f, 0.28f);

        public static readonly Color Floor = new Color(0.82f, 0.63f, 0.38f);       // 노란 장판
        public static readonly Color FloorLine = new Color(0.68f, 0.5f, 0.29f);
        public static readonly Color Wallpaper = new Color(0.93f, 0.86f, 0.72f);
        public static readonly Color Ceiling = new Color(0.94f, 0.92f, 0.87f);
        public static readonly Color Curtain = new Color(0.55f, 0.68f, 0.6f);
        public static readonly Color Mattress = new Color(0.95f, 0.93f, 0.88f);
        public static readonly Color Blanket = new Color(0.83f, 0.32f, 0.35f);
        public static readonly Color BlanketDot = new Color(1f, 0.86f, 0.55f);
        public static readonly Color Pillow = new Color(0.6f, 0.75f, 0.9f);
        public static readonly Color Rug = new Color(0.45f, 0.52f, 0.68f);
        public static readonly Color Kettle = new Color(0.95f, 0.75f, 0.25f);
        public static readonly Color NightSky = new Color(0.05f, 0.07f, 0.18f);
        public static readonly Color NightBuilding = new Color(0.05f, 0.06f, 0.13f);
        public static readonly Color Moon = new Color(1f, 0.95f, 0.75f);

        // ---- 겉모습 (바닥 y 0, 앞면(문) x 0, 집은 +X 쪽. 폭 z ±HalfWidth) ----
        public const float Depth = 5f, HalfWidth = 3.3f, WallHeight = 2.7f, RidgeHeight = 4.1f;

        /// <summary>박공 벽: 지붕 밑 세모 (양 끝)</summary>
        public static Mesh HouseGable => L.Save("HouseGable", m =>
        {
            var a = new Vector3(0f, WallHeight, 0f);
            var b = new Vector3(Depth, WallHeight, 0f);
            var c = new Vector3(Depth * 0.5f, RidgeHeight - 0.05f, 0f);
            foreach (float z in new[] { -HalfWidth, HalfWidth })
            {
                Vector3 o = Vector3.forward * z;
                m.Tri(a + o, b + o, c + o, Vector3.forward * z);
            }
        });

        /// <summary>기와 지붕: 두께 있는 판 두 장 + 기와 골 + 용마루</summary>
        public static Mesh HouseRoof => L.Save("HouseRoof", m =>
        {
            const float over = 0.45f, thick = 0.12f;
            float halfZ = HalfWidth + 0.35f, slope = (RidgeHeight - WallHeight) / (Depth * 0.5f);
            foreach (float side in new[] { -1f, 1f })
            {
                // 처마 끝 → 용마루
                float eaveX = Depth * 0.5f + side * (Depth * 0.5f + over);
                var eave = new Vector3(eaveX, WallHeight - over * slope, 0f);
                var ridge = new Vector3(Depth * 0.5f, RidgeHeight, 0f);
                m.Bar(eave, ridge, halfZ * 2f, thick);
                const int ribs = 13;
                for (int i = 0; i < ribs; i++)
                {
                    float z = Mathf.Lerp(-halfZ + 0.08f, halfZ - 0.08f, i / (ribs - 1f));
                    Vector3 o = new Vector3(0f, thick * 0.75f, z);
                    m.Bar(eave + o, ridge + o, 0.12f, 0.08f);
                }
            }
            m.Bar(new Vector3(Depth * 0.5f, RidgeHeight + 0.1f, -halfZ - 0.05f), new Vector3(Depth * 0.5f, RidgeHeight + 0.1f, halfZ + 0.05f), 0.3f, 0.2f);
        });

        /// <summary>창틀 (폭 1.3 × 높이 1.0, 가운데 기준, 앞면이 -X) + 십자 창살</summary>
        public static Mesh WindowFrameSide => L.Save("HouseWindowFrame", m =>
        {
            const float w = 0.65f, h = 0.5f, t = 0.08f;
            m.Box(new Vector3(0f, h, 0f), new Vector3(t, t, w * 2f + t));
            m.Box(new Vector3(0f, -h, 0f), new Vector3(t * 1.8f, t, w * 2f + t * 2f));
            m.Box(new Vector3(0f, 0f, -w), new Vector3(t, h * 2f, t));
            m.Box(new Vector3(0f, 0f, w), new Vector3(t, h * 2f, t));
            m.Box(Vector3.zero, new Vector3(t * 0.6f, h * 2f, t * 0.6f));
            m.Box(Vector3.zero, new Vector3(t * 0.6f, t * 0.6f, w * 2f));
        });

        /// <summary>문틀 (폭 1.0 × 높이 2.1, 바닥 가운데 기준, 앞면이 -X)</summary>
        public static Mesh DoorFrame => L.Save("HouseDoorFrame", m =>
        {
            const float w = 0.52f, h = 2.1f, t = 0.1f;
            m.Box(new Vector3(0f, h * 0.5f, -w), new Vector3(0.16f, h, t));
            m.Box(new Vector3(0f, h * 0.5f, w), new Vector3(0.16f, h, t));
            m.Box(new Vector3(0f, h, 0f), new Vector3(0.18f, t * 1.2f, w * 2f + t));
        });

        /// <summary>화분 잎</summary>
        public static Mesh PlantLeaves => L.Save("PlantLeaves", m =>
        {
            m.Sphere(new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 0.24f, 0.2f), 8, 5);
            m.Sphere(new Vector3(0.12f, 0.38f, 0.08f), new Vector3(0.14f, 0.13f, 0.14f), 7, 4);
            m.Sphere(new Vector3(-0.12f, 0.4f, -0.06f), new Vector3(0.14f, 0.14f, 0.13f), 7, 4);
        });

        /// <summary>화분 (바닥 y 0)</summary>
        public static Mesh PlantPot => L.Save("PlantPot", m =>
        {
            m.Loft(new[] { new Vector3(0f, 0.12f, 0.12f), new Vector3(0.22f, 0.17f, 0.17f) }, 9, Vector3.zero);
            m.Loft(new[] { new Vector3(0.2f, 0.19f, 0.19f), new Vector3(0.27f, 0.19f, 0.19f) }, 9, Vector3.zero);
        });

        // ---- 방 안 (바닥 y 0) ----
        /// <summary>장판 이음선 (방 6 × 5)</summary>
        public static Mesh FloorLines => L.Save("RoomFloorLines", m =>
        {
            for (int i = 1; i < 5; i++)
                m.Box(new Vector3(0f, 0.002f, -2.5f + i), new Vector3(6f, 0.004f, 0.02f));
        });

        /// <summary>요 (바닥에 까는 이불): 1.4 × 2.1</summary>
        public static Mesh MattressMesh => L.Save("RoomMattress", m =>
        {
            m.TaperBox(Vector3.zero, new Vector2(1.42f, 2.12f), new Vector2(1.46f, 2.16f), 0.07f);
            m.TaperBox(new Vector3(0f, 0.07f, 0f), new Vector2(1.46f, 2.16f), new Vector2(1.36f, 2.06f), 0.06f);
        });

        /// <summary>덮는 이불: 몸이 들어갈 만큼 볼록, 머리 쪽은 접어 젖힘 (접힌 안감은 BlanketFold)</summary>
        public static Mesh BlanketMesh => L.Save("RoomBlanket", m =>
        {
            // 가장자리 두 줄은 요 옆면을 덮고 바닥까지 내려옴 (요가 이불을 뚫고 나오지 않게 안쪽은 요 윗면보다 늘 위)
            float[] xs = { -0.82f, -0.77f, -0.5f, -0.18f, 0.18f, 0.5f, 0.77f, 0.82f };
            float[] zs = { -1.16f, -1.12f, -0.85f, -0.55f, -0.25f, 0.05f, 0.35f };
            Vector3 P(int ix, int iz)
            {
                float x = xs[ix], z = zs[iz];
                bool hem = ix == 0 || ix == xs.Length - 1 || iz == 0;
                bool rim = ix == 1 || ix == xs.Length - 2 || iz == 1;
                float y = hem ? 0.015f : rim ? 0.155f : 0.13f + 0.12f * Mathf.Cos(x * 1.8f) + 0.02f * Mathf.Sin(ix * 2.1f + iz * 1.7f);
                return new Vector3(x, y, z);
            }
            for (int ix = 0; ix < xs.Length - 1; ix++)
            for (int iz = 0; iz < zs.Length - 1; iz++)
                m.Quad(P(ix, iz), P(ix + 1, iz), P(ix + 1, iz + 1), P(ix, iz + 1), Vector3.up);
        });

        /// <summary>이불 접어 젖힌 부분 (안감)</summary>
        public static Mesh BlanketFold => L.Save("RoomBlanketFold", m =>
            m.Append(new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(1.6f, 0.32f), new Vector2(1.5f, 0.24f), 0.07f),
                new Vector3(0f, 0.19f, 0.32f), new Vector3(-4f, 0f, 0f), Vector3.one));

        /// <summary>이불 무늬 (동그란 점)</summary>
        public static Mesh BlanketDots => L.Save("RoomBlanketDots", m =>
        {
            foreach (float z in new[] { -0.75f, -0.35f, 0.03f })
            foreach (float x in new[] { -0.4f, 0f, 0.4f })
            {
                float px = x + (Mathf.Abs(z + 0.35f) < 0.01f ? 0.2f : 0f);
                if (px > 0.5f) continue;
                m.Cylinder(new Vector3(px, 0.15f + 0.12f * Mathf.Cos(px * 1.8f), z), 0.07f, 0.03f, 8);
            }
        });

        /// <summary>베개</summary>
        public static Mesh PillowMesh => L.Save("RoomPillow", m => m.Sphere(Vector3.zero, new Vector3(0.36f, 0.1f, 0.2f), 10, 5));

        /// <summary>둥근 밥상: 지름 1.1, 높이 0.34</summary>
        public static Mesh LowTable => L.Save("RoomTable", m =>
        {
            m.Loft(new[] { new Vector3(0.28f, 0.52f, 0.52f), new Vector3(0.31f, 0.56f, 0.56f), new Vector3(0.34f, 0.55f, 0.55f) }, 14, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                m.TaperBox(new Vector3(Mathf.Cos(a) * 0.36f, 0f, Mathf.Sin(a) * 0.36f), new Vector2(0.06f, 0.06f), new Vector2(0.09f, 0.09f), 0.29f);
            }
        });

        /// <summary>노란 양은 주전자</summary>
        public static Mesh KettleMesh => L.Save("RoomKettle", m =>
        {
            m.Loft(new[] { new Vector3(0f, 0.1f, 0.1f), new Vector3(0.05f, 0.13f, 0.13f), new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0.17f, 0.07f, 0.07f) },
                10, Vector3.zero);
            m.Sphere(new Vector3(0f, 0.19f, 0f), Vector3.one * 0.022f, 6, 4);
            m.Bar(new Vector3(0.11f, 0.08f, 0f), new Vector3(0.21f, 0.16f, 0f), 0.035f, 0.035f);
            // 손잡이
            m.Bar(new Vector3(-0.09f, 0.14f, 0f), new Vector3(-0.08f, 0.25f, 0f), 0.018f, 0.018f);
            m.Bar(new Vector3(-0.08f, 0.25f, 0f), new Vector3(0.08f, 0.25f, 0f), 0.018f, 0.018f);
            m.Bar(new Vector3(0.08f, 0.25f, 0f), new Vector3(0.09f, 0.14f, 0f), 0.018f, 0.018f);
        });

        /// <summary>컵 (바닥 y 0)</summary>
        public static Mesh Cup => L.Save("RoomCup", m =>
            m.Loft(new[] { new Vector3(0f, 0.032f, 0.032f), new Vector3(0.08f, 0.042f, 0.042f) }, 9, Vector3.zero, capTop: false, doubleSided: true));

        /// <summary>납작한 접시</summary>
        public static Mesh Plate => L.Save("RoomPlate", m =>
            m.Loft(new[] { new Vector3(0f, 0.12f, 0.12f), new Vector3(0.02f, 0.2f, 0.2f), new Vector3(0.028f, 0.19f, 0.19f) }, 12, Vector3.zero));

        /// <summary>방석</summary>
        public static Mesh Cushion => L.Save("RoomCushion", m =>
        {
            m.TaperBox(Vector3.zero, new Vector2(0.5f, 0.5f), new Vector2(0.56f, 0.56f), 0.05f);
            m.TaperBox(new Vector3(0f, 0.05f, 0f), new Vector2(0.56f, 0.56f), new Vector2(0.46f, 0.46f), 0.05f);
        });

        /// <summary>서랍장: 폭(z) 1.3 × 깊이(x) 0.55 × 높이 0.85, 앞면이 +X</summary>
        public static Mesh Dresser => L.Save("RoomDresser", m =>
        {
            m.Box(new Vector3(0f, 0.45f, 0f), new Vector3(0.52f, 0.78f, 1.26f));
            m.Box(new Vector3(0f, 0.85f, 0f), new Vector3(0.58f, 0.05f, 1.34f));
            foreach (float z in new[] { -0.56f, 0.56f })
            foreach (float x in new[] { -0.2f, 0.2f })
                m.Box(new Vector3(x, 0.03f, z), new Vector3(0.07f, 0.06f, 0.07f));
        });

        /// <summary>서랍 앞판 3단 (서랍장보다 살짝 앞)</summary>
        public static Mesh DresserFronts => L.Save("RoomDresserFronts", m =>
        {
            foreach (float y in new[] { 0.2f, 0.45f, 0.7f })
            foreach (float z in new[] { -0.31f, 0.31f })
                m.Box(new Vector3(0.27f, y, z), new Vector3(0.025f, 0.21f, 0.58f));
        });

        public static Mesh DresserKnobs => L.Save("RoomDresserKnobs", m =>
        {
            foreach (float y in new[] { 0.2f, 0.45f, 0.7f })
            foreach (float z in new[] { -0.31f, 0.31f })
                m.Sphere(new Vector3(0.3f, y, z), Vector3.one * 0.022f, 6, 4);
        });

        /// <summary>스탠드 받침·기둥</summary>
        public static Mesh LampStand => L.Save("RoomLampStand", m =>
        {
            m.Cylinder(new Vector3(0f, 0.02f, 0f), 0.15f, 0.04f, 10);
            m.Cylinder(new Vector3(0f, 0.62f, 0f), 0.018f, 1.2f, 6);
        });

        /// <summary>스탠드 갓 (발광)</summary>
        public static Mesh LampShade => L.Save("RoomLampShade", m =>
            m.Loft(new[] { new Vector3(1.12f, 0.2f, 0.2f), new Vector3(1.42f, 0.12f, 0.12f) }, 10, Vector3.zero));

        /// <summary>창밖 건물 그림자</summary>
        public static Mesh NightSkyline => L.Save("RoomSkyline", m =>
        {
            float[] h = { 1.3f, 1.9f, 1.05f, 1.6f, 2.15f, 1.2f, 1.75f };
            for (int i = 0; i < h.Length; i++)
                m.Box(new Vector3(-2.4f + i * 0.8f, h[i] * 0.5f - 0.2f, (i % 2) * 0.15f), new Vector3(0.74f, h[i], 0.1f));
        });

        /// <summary>창밖 건물 불 켜진 창</summary>
        public static Mesh NightSkylineWindows => L.Save("RoomSkylineWindows", m =>
        {
            float[] h = { 1.3f, 1.9f, 1.05f, 1.6f, 2.15f, 1.2f, 1.75f };
            for (int i = 0; i < h.Length; i++)
            for (int r = 0; r < 6; r++)
            for (int c = 0; c < 3; c++)
            {
                float y = 0.75f + r * 0.2f;
                if (y > h[i] - 0.3f || (i * 5 + r * 3 + c * 7) % 4 < 2) continue;
                m.Box(new Vector3(-2.4f + i * 0.8f + (c - 1) * 0.2f, y, (i % 2) * 0.15f - 0.06f), new Vector3(0.08f, 0.1f, 0.02f));
            }
        });

        /// <summary>방 창틀 (폭 1.7 × 높이 1.1, 가운데 기준, 앞면이 -Z)</summary>
        public static Mesh RoomWindowFrame => L.Save("RoomWindowFrame", m =>
        {
            const float w = 0.85f, h = 0.55f, t = 0.08f;
            m.Box(new Vector3(0f, h, 0f), new Vector3(w * 2f + t, t, 0.14f));
            m.Box(new Vector3(0f, -h, -0.03f), new Vector3(w * 2f + t * 2.4f, t, 0.2f));
            m.Box(new Vector3(-w, 0f, 0f), new Vector3(t, h * 2f, 0.14f));
            m.Box(new Vector3(w, 0f, 0f), new Vector3(t, h * 2f, 0.14f));
            m.Box(Vector3.zero, new Vector3(0.05f, h * 2f, 0.08f));
        });

        /// <summary>커튼 한 쪽 (폭 0.4 × 높이 1.5, 위 가운데 기준, 주름)</summary>
        public static Mesh CurtainMesh => L.Save("RoomCurtain", m =>
        {
            const int folds = 6;
            const float w = 0.42f, h = 1.5f;
            for (int i = 0; i < folds; i++)
            {
                float x0 = -w * 0.5f + w * i / folds, x1 = -w * 0.5f + w * (i + 1) / folds;
                float z0 = i % 2 == 0 ? 0f : -0.07f, z1 = i % 2 == 0 ? -0.07f : 0f;
                m.DoubleQuad(new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x1 * 1.12f, -h, z1), new Vector3(x0 * 1.12f, -h, z0), Vector3.back);
            }
        });
    }
}
