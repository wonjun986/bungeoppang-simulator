using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>방 창문 메시: 창틀, 커튼과 봉, 창밖 밤 풍경 (앞이 -Z). 색과 자리는 RoomBuilder</summary>
    internal static class LowPolyWindow
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 P(float radius, float y) => new Vector2(radius, y);

        // ---- 창문 (폭 1.7 × 높이 1.1, 가운데 기준) ----
        public static Mesh WindowFrame => L.Save("RoomWindowFrame", m =>
        {
            const float w = 0.85f, h = 0.55f, t = 0.08f;
            m.Box(V(0f, h, 0f), V(w * 2f + t, t, 0.14f));
            foreach (float s in Sides) m.Box(V(s * w, 0f, 0f), V(t, h * 2f, 0.14f));
            O.Prism(m, O.Rect(w * 2f + t * 2.6f, 0.22f, 0.015f), -h - 0.045f, -h + 0.035f, 0.012f); // 창턱
            m.Box(V(0f, -h - 0.07f, -0.06f), V(w * 2f + t * 1.4f, 0.05f, 0.03f));
            // 미닫이 두 짝: 하나는 앞, 하나는 뒤 레일
            foreach (float s in Sides)
            {
                float z = s < 0f ? -0.022f : 0.022f, x0 = s < 0f ? -w + 0.03f : -0.03f, x1 = s < 0f ? 0.03f : w - 0.03f;
                foreach (float x in new[] { x0 + 0.027f, x1 - 0.027f }) m.Box(V(x, 0f, z), V(0.054f, h * 2f - 0.07f, 0.036f));
                foreach (float y in new[] { -h + 0.06f, h - 0.06f }) m.Box(V((x0 + x1) * 0.5f, y, z), V(x1 - x0, 0.05f, 0.036f));
                m.Box(V((x0 + x1) * 0.5f, 0.12f, z), V(x1 - x0, 0.022f, 0.022f));
            }
        });

        /// <summary>창문 걸쇠와 손잡이 (놋쇠)</summary>
        public static Mesh WindowLatch => L.Save("RoomWindowLatch", m =>
        {
            S.Panel(m, 0.003f, -0.05f, -0.04f, 0.03f, 0.075f, 0.01f, 0.008f, 0.003f);
            m.Bar(V(0.003f, -0.045f, -0.054f), V(-0.035f, -0.02f, -0.056f), 0.013f, 0.01f, Vector3.back);
            S.Panel(m, 0.795f, -0.08f, 0.004f, 0.022f, 0.12f, 0.01f, 0.008f, 0.003f);
        });

        /// <summary>커튼 한 쪽 (왼쪽 창가, 폭 0.44 × 높이 1.5, 위 가운데 기준). 아래쪽에서 끈으로 묶여 바깥으로 모임</summary>
        public static Mesh CurtainMesh => L.Save("RoomCurtain", m =>
        {
            const int columns = 18, rows = 9;
            S.Sheet(m, columns, rows, 0.008f, (i, j) => CurtainPoint(i / (float)columns, CurtainY[j]));
        });

        private static readonly float[] CurtainY = { 0f, -0.12f, -0.4f, -0.68f, -0.86f, -0.95f, -1.04f, -1.2f, -1.38f, -1.5f };

        private static Vector3 CurtainPoint(float u, float y)
        {
            float pinch = Mathf.Exp(-Mathf.Pow((y + 0.95f) / 0.2f, 2f)), above = Mathf.Clamp01(-y / 0.95f);
            float width = Mathf.Lerp(0.46f, 0.17f, pinch) * (y < -0.95f ? 0.9f : 1f), left = Mathf.Lerp(-0.22f, -0.21f, above);
            float fold = Mathf.Lerp(0.026f, 0.013f, pinch) * Mathf.Sin(u * Mathf.PI * 9f), hem = y < -1.45f ? 0.012f * Mathf.Sin(u * 14f) : 0f;
            return V(left + u * width, y + hem, -0.035f + fold);
        }

        /// <summary>커튼 묶는 끈과 술</summary>
        public static Mesh CurtainTie => L.Save("RoomCurtainTie", m =>
        {
            m.Append(new LowPolyMesh().Lathe(new[] { P(0.95f, -0.025f), P(1.04f, -0.02f), P(1.04f, 0.02f), P(0.95f, 0.025f) }, 14), V(-0.125f, -0.95f, -0.035f), new Vector3(0f, 0f, -9f), V(0.098f, 1f, 0.036f));
            S.Tube(m, new[] { V(-0.2f, -0.93f, -0.05f), V(-0.205f, -1.02f, -0.075f), V(-0.2f, -1.06f, -0.08f) }, new[] { 0.006f, 0.006f, 0.012f }, 6);
            m.Lathe(new[] { P(0.012f, -1.06f), P(0.02f, -1.075f), P(0.024f, -1.15f), P(0f, -1.15f) }, 8, V(-0.2f, 0f, -0.08f));
        });

        /// <summary>커튼 봉: 양 끝 장식, 고리, 벽 받침 (가운데 기준, 폭 2.7)</summary>
        public static Mesh CurtainRod => L.Save("RoomCurtainRod", m =>
        {
            S.Tube(m, new[] { V(-1.34f, 0f, 0f), V(1.34f, 0f, 0f) }, 0.018f, 10);
            foreach (float s in Sides)
            {
                m.Sphere(V(s * 1.37f, 0f, 0f), Vector3.one * 0.04f, 10, 6);
                m.Append(new LowPolyMesh().Cylinder(Vector3.zero, 0.028f, 0.02f, 10), V(s * 1.33f, 0f, 0f), new Vector3(0f, 0f, 90f), Vector3.one);
                m.Bar(V(s * 1.29f, -0.005f, 0f), V(s * 1.29f, -0.005f, 0.1f), 0.022f, 0.022f);
                for (int i = 0; i < 6; i++)
                    m.Append(new LowPolyMesh().Lathe(new[] { P(0.022f, -0.006f), P(0.03f, -0.006f), P(0.03f, 0.006f), P(0.022f, 0.006f) }, 10), V(s * (0.83f + i * 0.082f), -0.008f, 0f), new Vector3(0f, 0f, 90f), Vector3.one);
            }
        });

        // ---- 창밖 풍경 ----
        private static readonly float[] Buildings = { 1.3f, 1.9f, 1.05f, 1.6f, 2.15f, 1.2f, 1.75f };
        private static Vector3 Roof(int i) => V(-2.4f + i * 0.8f, Buildings[i] - 0.2f, (i % 2) * 0.15f);

        /// <summary>건물 그림자: 옥상 물탱크·안테나·난간</summary>
        public static Mesh NightSkyline => L.Save("RoomSkyline", m =>
        {
            for (int i = 0; i < Buildings.Length; i++)
            {
                Vector3 top = Roof(i);
                m.Box(top - Vector3.up * Buildings[i] * 0.5f, V(0.74f, Buildings[i], 0.1f));
                foreach (float s in Sides) m.Box(top + V(s * 0.345f, 0.025f, 0f), V(0.05f, 0.05f, 0.1f));
                if (i % 3 == 0) // 물탱크
                {
                    m.Box(top + V(-0.12f, 0.14f, 0f), V(0.24f, 0.16f, 0.08f));
                    foreach (float s in Sides) m.Box(top + V(-0.12f + s * 0.09f, 0.03f, 0f), V(0.03f, 0.08f, 0.04f));
                }
                else if (i % 3 == 1) // 안테나
                {
                    m.Box(top + V(0.18f, 0.16f, 0f), V(0.016f, 0.32f, 0.016f));
                    for (int k = 0; k < 3; k++) m.Box(top + V(0.18f, 0.2f + k * 0.05f, 0f), V(0.2f - k * 0.05f, 0.012f, 0.012f));
                }
                else m.Box(top + V(0.1f, 0.07f, 0f), V(0.3f, 0.14f, 0.08f)); // 옥탑방
            }
        });

        /// <summary>건물 불 켜진 창</summary>
        public static Mesh NightSkylineWindows => L.Save("RoomSkylineWindows", m =>
        {
            for (int i = 0; i < Buildings.Length; i++)
            for (int r = 0; r < 6; r++)
            for (int c = 0; c < 3; c++)
            {
                float y = 0.75f + r * 0.2f;
                if (y > Buildings[i] - 0.3f || (i * 5 + r * 3 + c * 7) % 4 < 2) continue;
                m.Box(V(-2.4f + i * 0.8f + (c - 1) * 0.2f, y, (i % 2) * 0.15f - 0.06f), V(0.08f, 0.1f, 0.02f));
            }
        });

        /// <summary>별</summary>
        public static Mesh NightStars => L.Save("RoomStars", m =>
        {
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Repeat(i * 0.618f, 1f) * 4.4f - 2.2f, y = Mathf.Repeat(i * 0.371f, 1f) * 1.5f - 0.35f, r = 0.007f + (i % 3) * 0.004f;
                m.Quad(V(x - r, y, 0f), V(x, y + r, 0f), V(x + r, y, 0f), V(x, y - r, 0f), Vector3.back);
            }
        });
    }
}
