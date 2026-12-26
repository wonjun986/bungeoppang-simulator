using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using R = BungeoppangSim.Core.EditorTools.LowPolySkin.Ring;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>방바닥에 놓인 것들 메시 (바닥 y 0): 깔개, 밥상과 그 위 물건, 방석, 이불. 색과 자리는 RoomBuilder, 벽 쪽 가구는 LowPolyFurniture</summary>
    internal static class LowPolyRoom
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 P(float radius, float y) => new Vector2(radius, y);

        // ---- 장판 ----
        /// <summary>장판 이음선 (방 6 × 5)</summary>
        public static Mesh FloorLines => L.Save("RoomFloorLines", m =>
        {
            for (int i = 1; i < 5; i++)
                m.Box(V(0f, 0.002f, -2.5f + i), V(6f, 0.004f, 0.02f));
        });

        // ---- 엮어 만든 둥근 깔개 (반지름 0.95) ----
        public const float RugTop = 0.016f;
        private const int Braids = 9;

        /// <summary>색마다 따로 (tone 0~2). 줄마다 볼록해서 엮은 것처럼 보임</summary>
        public static Mesh RugBraids(int tone) => L.Save($"RoomRug{tone}", m =>
        {
            int[] tones = { 2, 0, 0, 1, 0, 0, 2, 1, 0 };
            const float width = 0.95f / Braids;
            for (int i = 0; i < Braids; i++)
            {
                if (tones[i] != tone) continue;
                float r0 = i * width, r1 = r0 + width;
                m.Lathe(i == 0
                    ? new[] { P(r1, 0.004f), P(r1 - 0.016f, RugTop), P(0f, RugTop) }
                    : new[] { P(r1, 0.004f), P(r1 - 0.018f, RugTop), P(r0 + 0.018f, RugTop), P(r0, 0.004f) }, 36);
            }
        });

        /// <summary>깔개 둘레 술</summary>
        public static Mesh RugFringe => L.Save("RoomRugFringe", m =>
        {
            const int n = 60;
            for (int i = 0; i < n; i++)
            {
                float a = (i + (i % 3 - 1) * 0.13f) * Mathf.PI * 2f / n, reach = 1.005f + (i * 7 % 5) * 0.006f;
                var dir = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Bar(dir * 0.94f + Vector3.up * 0.006f, dir * reach + Vector3.up * 0.005f, 0.024f, 0.008f);
            }
        });

        // ---- 소반 모양 밥상: 지름 1.12, 윗면 y 0.34 ----
        public static Mesh LowTable => L.Save("RoomTable", m =>
        {
            // 상판: 테두리가 살짝 올라와 있음
            m.Lathe(new[] { P(0f, 0.3f), P(0.49f, 0.3f), P(0.535f, 0.307f), P(0.558f, 0.322f), P(0.56f, 0.343f), P(0.552f, 0.352f), P(0.538f, 0.352f), P(0.528f, 0.341f), P(0f, 0.34f) }, 32);
            m.Lathe(new[] { P(0.42f, 0.25f), P(0.432f, 0.25f), P(0.445f, 0.302f) }, 32);
            // 호랑이 다리처럼 휜 다리와 그 사이를 잇는 띠
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad, b = a + Mathf.PI * 0.5f;
                Vector3 Leg(float r, float y) => V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                S.Tube(m, S.Smooth(new[] { Leg(0.4f, 0.305f), Leg(0.45f, 0.24f), Leg(0.43f, 0.14f), Leg(0.385f, 0.06f), Leg(0.41f, 0.022f), Leg(0.445f, 0.012f) }, 2),
                    new[] { 0.05f, 0.052f, 0.05f, 0.043f, 0.036f, 0.031f, 0.027f, 0.026f, 0.026f, 0.025f, 0.02f }, 7, Vector3.up * 0.01f + V(-Mathf.Sin(a), 0f, Mathf.Cos(a)), true);
                m.Bar(Leg(0.385f, 0.062f), V(Mathf.Cos(b) * 0.385f, 0.062f, Mathf.Sin(b) * 0.385f), 0.022f, 0.026f);
            }
        });

        /// <summary>상판 무늬: 둘레 자개 줄과 나뭇결</summary>
        public static Mesh TableInlay => L.Save("RoomTableInlay", m =>
        {
            const float y = 0.3418f;
            m.Lathe(new[] { P(0.492f, y), P(0.482f, y) }, 32);
            for (int i = 0; i < 9; i++) // 나뭇결: 살짝 굽은 가는 줄
            {
                float z = -0.4f + i * 0.1f + (i % 2) * 0.018f, half = Mathf.Sqrt(Mathf.Max(0f, 0.455f * 0.455f - z * z)) * (0.96f - (i * 5 % 4) * 0.13f), shift = (i * 3 % 5 - 2) * 0.02f;
                const int n = 8;
                Vector3 At(int k) => V(Mathf.Lerp(-half, half, k / (float)n) + shift * 0.5f, y, z + 0.012f * Mathf.Sin(k * 0.9f + i * 1.7f));
                for (int k = 0; k < n; k++)
                {
                    float w0 = 0.0035f * Mathf.Sin(Mathf.PI * k / n), w1 = 0.0035f * Mathf.Sin(Mathf.PI * (k + 1) / n);
                    m.Quad(At(k) + V(0f, 0f, -w0), At(k + 1) + V(0f, 0f, -w1), At(k + 1) + V(0f, 0f, w1), At(k) + V(0f, 0f, w0), Vector3.up);
                }
            }
        });

        // ---- 밥상 위 (바닥 y 0) ----
        /// <summary>노란 양은 주전자: 몸, 뚜껑, 주둥이, 손잡이</summary>
        public static Mesh KettleMesh => L.Save("RoomKettle", m =>
        {
            m.Lathe(new[]
            {
                P(0f, 0.004f), P(0.092f, 0.004f), P(0.1f, 0f), P(0.114f, 0.008f), P(0.128f, 0.036f), P(0.132f, 0.066f), P(0.127f, 0.096f), P(0.112f, 0.122f), P(0.09f, 0.139f), P(0.074f, 0.144f),
                P(0.074f, 0.15f), P(0.082f, 0.151f), P(0.08f, 0.158f), P(0.056f, 0.17f), P(0.024f, 0.177f), P(0f, 0.178f)
            }, 20);
            m.Lathe(new[] { P(0.13f, 0.044f), P(0.1355f, 0.047f), P(0.1355f, 0.052f), P(0.131f, 0.055f) }, 20); // 몸에 두른 줄
            S.Tube(m, S.Smooth(new[] { V(0.1f, 0.06f, 0f), V(0.148f, 0.072f, 0f), V(0.178f, 0.108f, 0f), V(0.212f, 0.15f, 0f) }, 3),
                new[] { 0.036f, 0.034f, 0.031f, 0.028f, 0.025f, 0.022f, 0.019f, 0.017f, 0.016f, 0.019f }, 10);
            foreach (float s in Sides) m.Sphere(V(s * 0.098f, 0.138f, 0f), V(0.014f, 0.017f, 0.018f), 8, 5);
            S.Tube(m, S.Smooth(new[] { V(-0.098f, 0.138f, 0f), V(-0.108f, 0.2f, 0f), V(-0.062f, 0.258f, 0f), V(0f, 0.274f, 0f), V(0.062f, 0.258f, 0f), V(0.108f, 0.2f, 0f), V(0.098f, 0.138f, 0f) }, 3), 0.0075f, 6);
        });

        /// <summary>주전자의 검은 손잡이·꼭지·주둥이 속</summary>
        public static Mesh KettleGrip => L.Save("RoomKettleGrip", m =>
        {
            S.Tube(m, S.Smooth(new[] { V(-0.058f, 0.259f, 0f), V(-0.03f, 0.271f, 0f), V(0f, 0.274f, 0f), V(0.03f, 0.271f, 0f), V(0.058f, 0.259f, 0f) }, 2), 0.0145f, 8);
            m.Lathe(new[] { P(0.012f, 0.176f), P(0.01f, 0.186f), P(0.02f, 0.193f), P(0.022f, 0.2f), P(0.014f, 0.208f), P(0f, 0.21f) }, 10);
            m.Append(new LowPolyMesh().Cylinder(Vector3.zero, 0.0135f, 0.004f, 10), V(0.213f, 0.1525f, 0f), new Vector3(0f, 0f, -40f), Vector3.one);
        });

        /// <summary>컵</summary>
        public static Mesh Cup => L.Save("RoomCup", m => m.Lathe(new[]
        {
            P(0f, 0.004f), P(0.024f, 0.004f), P(0.026f, 0f), P(0.031f, 0f), P(0.036f, 0.01f), P(0.041f, 0.045f), P(0.0445f, 0.082f), P(0.0425f, 0.0855f), P(0.04f, 0.082f), P(0.036f, 0.04f)
        }, 16));

        /// <summary>컵 속 보리차</summary>
        public static Mesh Tea => L.Save("RoomTea", m => m.Lathe(new[] { P(0.0385f, 0.066f), P(0f, 0.066f) }, 16));

        /// <summary>접시: 굽과 올라온 테두리. 가운데 윗면 y 0.012</summary>
        public static Mesh Plate => L.Save("RoomPlate", m => m.Lathe(new[]
        {
            P(0f, 0.004f), P(0.1f, 0.004f), P(0.104f, 0f), P(0.118f, 0f), P(0.124f, 0.006f), P(0.172f, 0.014f), P(0.2f, 0.028f), P(0.202f, 0.033f), P(0.196f, 0.034f), P(0.168f, 0.022f), P(0.122f, 0.012f), P(0f, 0.012f)
        }, 28));

        /// <summary>접시 테두리의 파란 줄</summary>
        public static Mesh PlateLine => L.Save("RoomPlateLine", m =>
        {
            Vector2 On(float r) => P(r, Mathf.Lerp(0.022f, 0.034f, (r - 0.168f) / 0.028f) + 0.0012f);
            m.Lathe(new[] { On(0.193f), On(0.185f) }, 28);
            m.Lathe(new[] { On(0.179f), On(0.1755f) }, 28);
        });

        // ---- 방석 ----
        private const float CushionSize = 0.58f, CushionHeight = 0.052f;

        /// <summary>가운데를 단추로 누른 푹신한 방석 (가운데 기준, 바닥은 y -CushionHeight)</summary>
        public static Mesh Cushion => L.Save("RoomCushion", m => S.Puff(m, Vector2.one * CushionSize, CushionHeight, 0.45f, 12, 0.03f));

        /// <summary>방석 둘레 끈·단추·네 귀 술</summary>
        public static Mesh CushionTrim => L.Save("RoomCushionTrim", m =>
        {
            var edge = new List<Vector3>();
            const int n = 8;
            for (int side = 0; side < 4; side++)
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Lerp(-1f, 1f, i / (float)n);
                Vector2 uv = side == 0 ? new Vector2(t, -1f) : side == 1 ? new Vector2(1f, t) : side == 2 ? new Vector2(-t, 1f) : new Vector2(-1f, -t);
                edge.Add(V(uv.x * Mathf.Sqrt(1f - 0.225f * uv.y * uv.y), 0f, uv.y * Mathf.Sqrt(1f - 0.225f * uv.x * uv.x)) * CushionSize * 0.5f);
            }
            edge.Add(edge[0]);
            S.Tube(m, edge, 0.009f, 5, Vector3.up);
            m.Sphere(V(0f, 0.023f, 0f), V(0.028f, 0.012f, 0.028f), 10, 5);
            foreach (float x in Sides)
            foreach (float z in Sides)
                m.Bar(V(x, 0f, z) * 0.252f, V(x * 0.285f, -0.02f, z * 0.285f), 0.028f, 0.016f);
        });

        // ---- 이불 ----
        /// <summary>요: 두 겹, 모서리를 둥글림. 1.46 × 2.16, 윗면 y 0.13</summary>
        public static Mesh MattressMesh => L.Save("RoomMattress", m =>
        {
            O.Prism(m, O.Rect(1.47f, 2.17f, 0.09f), 0f, 0.07f, 0.022f);
            O.Prism(m, O.Rect(1.42f, 2.12f, 0.09f), 0.06f, 0.13f, 0.028f);
        });

        private static readonly float[] BlanketX = { -0.835f, -0.79f, -0.64f, -0.48f, -0.32f, -0.16f, 0f, 0.16f, 0.32f, 0.48f, 0.64f, 0.79f, 0.835f };
        private static readonly float[] BlanketZ = { -1.17f, -1.125f, -0.98f, -0.82f, -0.66f, -0.5f, -0.34f, -0.18f, -0.02f, 0.14f, 0.35f };

        // 이불 격자 점. 가장자리 두 줄은 요 옆면을 덮고 바닥까지 내려옴
        private static Vector3 BlanketPoint(int ix, int iz)
        {
            float x = BlanketX[ix], z = BlanketZ[iz];
            bool hem = ix == 0 || ix == BlanketX.Length - 1 || iz == 0;
            bool rim = ix == 1 || ix == BlanketX.Length - 2 || iz == 1;
            float wave = Mathf.Sin(ix * 1.9f + iz * 1.3f);
            if (hem) return V(x + (iz == 0 ? 0f : Mathf.Sign(x) * 0.012f * wave), 0.014f, z - (iz == 0 ? 0.014f * Mathf.Sin(ix * 2.2f) : 0f));
            if (rim) return V(x, 0.152f + 0.006f * wave, z);
            // 몸이 들어갈 만큼 볼록 + 비스듬한 주름
            return V(x, 0.132f + 0.118f * Mathf.Cos(x * 1.72f) + 0.01f * Mathf.Sin(x * 11f + z * 5f) + 0.006f * wave, z);
        }

        // 이불 겉면의 높이 (격자 사이는 곧게)
        private static Vector3 OnBlanket(float x, float z, float lift)
        {
            int ix = 1, iz = 1;
            while (ix < BlanketX.Length - 3 && x > BlanketX[ix + 1]) ix++;
            while (iz < BlanketZ.Length - 2 && z > BlanketZ[iz + 1]) iz++;
            float u = Mathf.InverseLerp(BlanketX[ix], BlanketX[ix + 1], x), v = Mathf.InverseLerp(BlanketZ[iz], BlanketZ[iz + 1], z);
            float y = Mathf.Lerp(Mathf.Lerp(BlanketPoint(ix, iz).y, BlanketPoint(ix + 1, iz).y, u), Mathf.Lerp(BlanketPoint(ix, iz + 1).y, BlanketPoint(ix + 1, iz + 1).y, u), v);
            return V(x, y + lift, z);
        }

        public static Mesh BlanketMesh => L.Save("RoomBlanket", m =>
        {
            for (int ix = 0; ix < BlanketX.Length - 1; ix++)
            for (int iz = 0; iz < BlanketZ.Length - 1; iz++)
                m.Quad(BlanketPoint(ix, iz), BlanketPoint(ix + 1, iz), BlanketPoint(ix + 1, iz + 1), BlanketPoint(ix, iz + 1), Vector3.up);
        });

        // 꽃무늬 자리와 크기 (고양이가 자는 자리는 비켜감)
        private static readonly Vector3[] Flowers =
        {
            V(-0.5f, -0.92f, 1f), V(0.02f, -0.98f, 0.85f), V(0.56f, -0.9f, 1.05f), V(-0.24f, -0.62f, 1.15f), V(0.62f, -0.5f, 0.8f),
            V(-0.58f, -0.33f, 0.95f), V(-0.12f, -0.2f, 0.9f), V(0.42f, -0.06f, 1.1f), V(-0.42f, 0.04f, 1f)
        };

        // 이불 위에 붙인 타원. 방향(도)만큼 돌림
        private static void Petal(LowPolyMesh m, Vector2 at, Vector2 radius, float turn, float lift, int points = 8)
        {
            float c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
            Vector3 Q(int i)
            {
                float a = Mathf.PI * 2f * i / points, x = Mathf.Cos(a) * radius.x, z = Mathf.Sin(a) * radius.y;
                return OnBlanket(at.x + x * c - z * s, at.y + x * s + z * c, lift);
            }
            for (int i = 0; i < points; i++) m.Tri(OnBlanket(at.x, at.y, lift), Q(i), Q(i + 1), Vector3.up);
        }

        /// <summary>이불 꽃무늬: 꽃잎</summary>
        public static Mesh BlanketPetals => L.Save("RoomBlanketPetals", m =>
        {
            for (int f = 0; f < Flowers.Length; f++)
            for (int i = 0; i < 5; i++)
            {
                float turn = f * 23f + i * 72f, size = Flowers[f].z, a = turn * Mathf.Deg2Rad;
                Petal(m, new Vector2(Flowers[f].x + Mathf.Cos(a) * 0.055f * size, Flowers[f].y + Mathf.Sin(a) * 0.055f * size), new Vector2(0.044f, 0.034f) * size, turn, 0.008f);
            }
        });

        /// <summary>꽃술과 사이사이 작은 점</summary>
        public static Mesh BlanketDots => L.Save("RoomBlanketDots", m =>
        {
            foreach (Vector3 f in Flowers) Petal(m, new Vector2(f.x, f.y), Vector2.one * 0.025f * f.z, 0f, 0.011f);
            foreach (Vector2 p in new[] { new Vector2(-0.24f, -0.98f), new Vector2(0.3f, -0.78f), new Vector2(-0.66f, -0.66f), new Vector2(0.1f, -0.42f), new Vector2(-0.34f, -0.36f), new Vector2(0.66f, -0.24f), new Vector2(0.16f, 0.06f), new Vector2(-0.68f, -0.08f) })
                Petal(m, p, Vector2.one * 0.015f, 0f, 0.008f, 6);
        });

        /// <summary>꽃잎 사이 이파리</summary>
        public static Mesh BlanketLeaves => L.Save("RoomBlanketLeaves", m =>
        {
            for (int f = 0; f < Flowers.Length; f++)
            foreach (float d in new[] { 36f, 252f })
            {
                float turn = f * 23f + d, a = turn * Mathf.Deg2Rad, r = 0.105f * Flowers[f].z;
                Petal(m, new Vector2(Flowers[f].x + Mathf.Cos(a) * r, Flowers[f].y + Mathf.Sin(a) * r), new Vector2(0.036f, 0.015f) * Flowers[f].z, turn, 0.0075f, 6);
            }
        });

        /// <summary>이불 접어 젖힌 부분 (안감): 도톰하고 살짝 구불거림</summary>
        public static Mesh BlanketFold => L.Save("RoomBlanketFold", m =>
        {
            const int n = 14;
            var rings = new List<R>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * 2f - 1f, end = Mathf.Sqrt(Mathf.Clamp01((1f - Mathf.Abs(t)) * 9f + 0.1f));
                // 눕힌 고리: rx = 앞뒤 폭, rz = 두께. 가운데가 이불처럼 볼록
                rings.Add(new R(t * 0.8f, 0.155f * Mathf.Lerp(0.85f, 1f, end) + 0.008f * Mathf.Sin(i * 1.7f), 0.044f * end, -0.165f - 0.075f * Mathf.Cos(t * 1.38f), 0.31f + 0.012f * Mathf.Sin(i * 1.1f)));
            }
            // 고리의 (x, y, z) → 방의 (z, x, -y)
            var lie = new Matrix4x4(new Vector4(0f, 0f, 1f, 0f), new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, -1f, 0f, 0f), new Vector4(0f, 0f, 0f, 1f));
            new LowPolySkin(10, lie, rings.ToArray()).Build(m);
        });

        /// <summary>베개 (가운데 기준)</summary>
        public static Mesh PillowMesh => L.Save("RoomPillow", m => S.Puff(m, new Vector2(0.74f, 0.42f), 0.1f, 0.35f, 12));

        /// <summary>베개 양 끝 색동 줄 (row 0~1: 색마다 따로)</summary>
        public static Mesh PillowBands(int row) => L.Save($"RoomPillowBands{row}", m =>
        {
            float at = row == 0 ? 0.56f : 0.72f;
            foreach (float s in Sides) S.Puff(m, new Vector2(0.74f, 0.42f), 0.1f, 0.35f, 12, 0f, Mathf.Min(s * at, s * (at + 0.1f)), Mathf.Max(s * at, s * (at + 0.1f)), 0.0035f);
        });
    }
}
