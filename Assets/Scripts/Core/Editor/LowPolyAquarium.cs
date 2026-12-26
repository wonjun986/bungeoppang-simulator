using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using R = BungeoppangSim.Core.EditorTools.LowPolySkin.Ring;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>금붕어 어항 메시 (집 꾸미기, 바닥 y 0, 앞이 -Z). 색은 LowPolyDecor, 배치는 HomeDecorBuilder</summary>
    internal static class LowPolyAquarium
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---- 금붕어 어항 (폭 0.5 × 높이 0.36 × 깊이 0.28, 유리는 안 그림) ----
        public static Mesh AquariumFrame => L.Save("DecorAquariumFrame", m =>
        {
            const float x = 0.25f, z = 0.14f, h = 0.35f, t = 0.012f;
            O.Prism(m, O.Rect(x * 2f + 0.03f, z * 2f + 0.03f, 0.012f), 0f, 0.026f, 0.006f);
            foreach (float sx in new[] { -x, x })
            foreach (float sz in new[] { -z, z }) m.Box(V(sx, h * 0.5f, sz), V(t, h, t));
            foreach (float sz in new[] { -z, z }) m.Box(V(0f, h - 0.006f, sz), V(x * 2f + t * 1.6f, 0.022f, t * 1.5f));
            foreach (float sx in new[] { -x, x }) m.Box(V(sx, h - 0.006f, 0f), V(t * 1.5f, 0.022f, z * 2f));
            // 뒤쪽 반을 덮은 뚜껑과 먹이 구멍
            Vector2 c = new Vector2(0f, 0.07f);
            var lid = new LowPolyMesh();
            O.Prism(lid, O.Rect(x * 2f + 0.01f, 0.15f, 0.01f), 0f, 0.032f, 0.01f);
            m.Append(lid, V(c.x, h, c.y), Vector3.zero, Vector3.one);
        });

        public static Mesh AquariumWater => L.Save("DecorAquariumWater", m =>
        {
            // 뒤와 창문 쪽 옆만 물빛 (현관·서랍장 앞에서 보면 속이 보이게)
            m.Box(V(0f, 0.175f, 0.135f), V(0.49f, 0.31f, 0.01f));
            m.Box(V(0.245f, 0.175f, 0f), V(0.01f, 0.31f, 0.27f));
        });

        /// <summary>바닥 모래: 완만하게 솟음</summary>
        public static Mesh AquariumSand => L.Save("DecorAquariumSand", m =>
        {
            const int nx = 10, nz = 6;
            Vector3 At(int i, int j)
            {
                float u = i / (float)nx, v = j / (float)nz;
                return V(Mathf.Lerp(-0.243f, 0.243f, u), 0.04f + 0.02f * v + 0.012f * Mathf.Sin(u * 7f + v * 2f) + 0.004f * Mathf.Sin(i * 2.3f + j * 3.1f), Mathf.Lerp(-0.133f, 0.128f, v));
            }
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++) m.Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1), Vector3.up);
            for (int i = 0; i < nx; i++) m.Quad(At(i, 0), At(i + 1, 0), V(At(i + 1, 0).x, 0.024f, -0.133f), V(At(i, 0).x, 0.024f, -0.133f), Vector3.back);
            for (int j = 0; j < nz; j++) m.Quad(At(0, j), At(0, j + 1), V(-0.243f, 0.024f, At(0, j + 1).z), V(-0.243f, 0.024f, At(0, j).z), Vector3.left);
        });

        /// <summary>조약돌과 굴 (구멍 난 바위)</summary>
        public static Mesh AquariumRocks => L.Save("DecorAquariumRocks", m =>
        {
            var rng = new System.Random(8);
            S.Blob(m, V(0.115f, 0.075f, 0.075f), V(0.03f, 0.055f, 0.035f), rng, 0.12f);
            S.Blob(m, V(0.2f, 0.07f, 0.07f), V(0.03f, 0.05f, 0.035f), rng, 0.12f);
            S.Blob(m, V(0.157f, 0.125f, 0.074f), V(0.066f, 0.03f, 0.038f), rng, 0.12f);
            for (int i = 0; i < 9; i++)
            {
                float x = Mathf.Repeat(i * 0.618f, 1f) * 0.42f - 0.21f, z = -0.1f + Mathf.Repeat(i * 0.37f, 1f) * 0.09f, r = 0.011f + (i % 3) * 0.004f;
                S.Blob(m, V(x, 0.052f + (z + 0.13f) * 0.07f, z), V(r, r * 0.7f, r), rng, 0.1f);
            }
        });

        /// <summary>하늘거리는 물풀 (kind 0 = 넓은 잎, 1 = 가는 잎)</summary>
        public static Mesh AquariumPlants(int kind) => L.Save(kind == 0 ? "DecorAquariumPlants" : "DecorAquariumGrass", m =>
        {
            int n = kind == 0 ? 7 : 11;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, x = kind == 0 ? -0.175f : 0.03f, z = kind == 0 ? 0.07f : 0.09f, height = kind == 0 ? 0.14f + (i * 5 % 4) * 0.026f : 0.075f + (i * 3 % 4) * 0.018f;
                float wide = kind == 0 ? 0.013f : 0.0055f, lean = kind == 0 ? 0.035f : 0.03f;
                Vector3 At(float t) => V(x + Mathf.Cos(a) * (0.012f + lean * t * t) + 0.009f * Mathf.Sin(t * 5f + i), 0.05f + height * t, z + Mathf.Sin(a) * (0.012f + lean * t) * 0.8f);
                const int steps = 5;
                for (int k = 0; k < steps; k++)
                {
                    float t0 = k / (float)steps, t1 = (k + 1) / (float)steps, w0 = wide * Mathf.Sin(Mathf.PI * (0.12f + t0 * 0.88f)), w1 = wide * Mathf.Sin(Mathf.PI * (0.12f + t1 * 0.88f));
                    Vector3 side = V(1f, 0f, -0.35f).normalized;
                    m.DoubleQuad(At(t0) - side * w0, At(t0) + side * w0, At(t1) + side * w1, At(t1) - side * w1, Vector3.back);
                }
            }
        });

        // 금붕어 몸 (고리를 눕혀서 앞이 +Z)
        private static readonly LowPolySkin Fish = new LowPolySkin(10, new Matrix4x4(new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 0f, 1f, 0f), new Vector4(0f, -1f, 0f, 0f), new Vector4(0f, 0f, 0f, 1f)),
            new R(-0.044f, 0.004f, 0.007f, -0.004f), new R(-0.03f, 0.011f, 0.018f, -0.002f), new R(-0.01f, 0.021f, 0.031f), new R(0.012f, 0.023f, 0.032f), new R(0.032f, 0.017f, 0.023f), new R(0.044f, 0.008f, 0.011f));

        /// <summary>금붕어: 통통한 몸, 두 갈래로 퍼진 꼬리, 지느러미</summary>
        public static Mesh GoldfishMesh => L.Save("DecorGoldfish", m =>
        {
            Fish.Build(m);
            foreach (float s in Sides)
            {
                Vector3 root = V(0f, 0.004f, -0.04f);
                m.DoubleQuad(root, V(s * 0.012f, 0.034f, -0.072f), V(s * 0.03f, 0.044f, -0.102f), V(s * 0.014f, 0.006f, -0.07f), Vector3.right);
                m.DoubleQuad(root, V(s * 0.014f, 0.006f, -0.07f), V(s * 0.034f, -0.032f, -0.104f), V(s * 0.012f, -0.026f, -0.066f), Vector3.right);
                m.DoubleQuad(V(s * 0.018f, -0.012f, 0.016f), V(s * 0.038f, -0.026f, 0.002f), V(s * 0.034f, -0.034f, -0.014f), V(s * 0.018f, -0.02f, 0.004f), Vector3.up);
            }
            m.DoubleQuad(V(0f, 0.029f, 0.016f), V(0f, 0.054f, -0.004f), V(0f, 0.048f, -0.024f), V(0f, 0.022f, -0.024f), Vector3.right);
        });

        public static Mesh GoldfishEyes => L.Save("DecorGoldfishEyes", m =>
        {
            foreach (float s in Sides) m.Sphere(V(s * 0.0175f, 0.007f, 0.03f), V(0.005f, 0.0062f, 0.0062f), 7, 5);
        });

        /// <summary>기포</summary>
        public static Mesh AquariumBubbles => L.Save("DecorAquariumBubbles", m =>
        {
            for (int i = 0; i < 7; i++) m.Sphere(V(0.157f + 0.012f * Mathf.Sin(i * 2.1f), 0.165f + i * 0.024f, 0.06f + 0.008f * Mathf.Cos(i * 1.7f)), Vector3.one * (0.0045f + (i % 3) * 0.0015f), 6, 4);
        });
    }
}
