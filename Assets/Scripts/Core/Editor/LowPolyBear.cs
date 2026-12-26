using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using R = BungeoppangSim.Core.EditorTools.LowPolySkin.Ring;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>곰인형 메시 (집 꾸미기, 바닥 y 0, 앞이 -Z). 색은 LowPolyDecor, 배치는 HomeDecorBuilder</summary>
    internal static class LowPolyBear
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 P(float radius, float y) => new Vector2(radius, y);

        // ---- 곰인형 (앉은 키 약 0.62) ----
        private static readonly LowPolySkin BearTorso = new LowPolySkin(14,
            new R(0f, 0.1f, 0.09f), new R(0.03f, 0.15f, 0.135f), new R(0.1f, 0.176f, 0.156f), new R(0.18f, 0.168f, 0.148f), new R(0.26f, 0.142f, 0.125f), new R(0.32f, 0.112f, 0.1f), new R(0.37f, 0.085f, 0.08f));

        private static readonly LowPolySkin BearHead = new LowPolySkin(16,
            new R(0.335f, 0.06f, 0.055f, -0.02f), new R(0.36f, 0.11f, 0.095f, -0.02f), new R(0.41f, 0.146f, 0.125f, -0.02f), new R(0.465f, 0.152f, 0.13f, -0.02f), new R(0.52f, 0.135f, 0.115f, -0.018f), new R(0.56f, 0.1f, 0.086f, -0.016f), new R(0.585f, 0.052f, 0.046f, -0.014f));

        public static Mesh BearBody => L.Save("DecorBearBody", m =>
        {
            BearTorso.Build(m);
            BearHead.Build(m);
            foreach (float s in Sides)
            {
                m.Sphere(V(s * 0.112f, 0.568f, -0.005f), V(0.054f, 0.054f, 0.032f), 11, 6);
                // 팔과 다리: 끝이 도톰함
                S.Tube(m, S.Smooth(new[] { V(s * 0.09f, 0.31f, -0.01f), V(s * 0.165f, 0.27f, -0.045f), V(s * 0.198f, 0.18f, -0.1f), V(s * 0.196f, 0.145f, -0.122f), V(s * 0.195f, 0.128f, -0.134f) }, 2),
                    new[] { 0.042f, 0.047f, 0.05f, 0.053f, 0.055f, 0.054f, 0.046f, 0.034f, 0.014f }, 9);
                S.Tube(m, S.Smooth(new[] { V(s * 0.075f, 0.075f, -0.03f), V(s * 0.105f, 0.072f, -0.13f), V(s * 0.118f, 0.074f, -0.225f), V(s * 0.12f, 0.076f, -0.258f) }, 2),
                    new[] { 0.062f, 0.066f, 0.064f, 0.063f, 0.068f, 0.068f, 0.048f }, 10, Vector3.up);
            }
        });

        /// <summary>배·주둥이·귀 안쪽·발바닥</summary>
        public static Mesh BearCreamParts => L.Save("DecorBearCream", m =>
        {
            BearTorso.Patch(m, 0f, 0.055f, 0.285f, v => 44f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow(v * 2f - 1f, 2f))), 0.003f, 0.012f, 8, 8);
            m.Sphere(V(0f, 0.425f, -0.142f), V(0.062f, 0.047f, 0.044f), 12, 7);
            foreach (float s in Sides)
            {
                m.Sphere(V(s * 0.112f, 0.567f, -0.026f), V(0.032f, 0.032f, 0.018f), 10, 5);
                m.Append(new LowPolyMesh().Lathe(new[] { P(0.043f, 0f), P(0.04f, 0.005f), P(0f, 0.007f) }, 12), V(s * 0.12f, 0.076f, -0.2575f), new Vector3(-90f, 0f, 0f), Vector3.one);
            }
        });

        /// <summary>단추 눈·코·꿰맨 입과 배의 실밥</summary>
        public static Mesh BearDark => L.Save("DecorBearDark", m =>
        {
            foreach (float s in Sides)
            {
                Vector3 at = BearHead.At(s * 27f, 0.478f, 0.001f), n = BearHead.Normal(s * 27f, 0.478f);
                m.Append(new LowPolyMesh().Lathe(new[] { P(0.018f, 0f), P(0.018f, 0.006f), P(0.014f, 0.01f), P(0f, 0.011f) }, 10), Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, n), Vector3.one));
                S.Tube(m, S.Smooth(new[] { V(0f, 0.415f, -0.186f), V(s * 0.012f, 0.4f, -0.183f), V(s * 0.03f, 0.402f, -0.176f) }, 2), 0.0028f, 4);
            }
            m.Sphere(V(0f, 0.446f, -0.182f), V(0.021f, 0.015f, 0.011f), 9, 5);
            S.Tube(m, new[] { V(0f, 0.44f, -0.187f), V(0f, 0.414f, -0.187f) }, 0.0028f, 4);
            for (int i = 0; i < 6; i++) // 배 가운데 실밥
            {
                float y = 0.085f + i * 0.032f;
                Vector3 a = BearTorso.At(-3.5f, y - 0.005f, 0.017f), b = BearTorso.At(3.5f, y + 0.005f, 0.017f);
                m.Bar(a, b, 0.004f, 0.004f);
            }
        });

        /// <summary>눈에 비친 빛</summary>
        public static Mesh BearShine => L.Save("DecorBearShine", m =>
        {
            foreach (float s in Sides) m.Sphere(BearHead.At(s * 27f, 0.478f, 0.0115f) + V(-0.005f, 0.006f, 0f), V(0.0045f, 0.0045f, 0.002f), 6, 4);
        });

        /// <summary>목도리: 목에 한 바퀴 감고 앞으로 늘어뜨림. stripe = 줄무늬와 술만</summary>
        public static Mesh BearScarf(bool stripe) => L.Save(stripe ? "DecorBearScarfStripe" : "DecorBearScarf", m =>
        {
            Vector3 Hang(float u, float v) => V(0.062f + (u - 0.5f) * Mathf.Lerp(0.05f, 0.066f, v) + v * 0.012f, 0.335f - v * 0.19f, -0.128f - 0.036f * Mathf.Sin(Mathf.Min(1f, v * 1.5f) * Mathf.PI * 0.5f) - 0.004f * Mathf.Cos(u * Mathf.PI * 3f));
            if (stripe)
            {
                foreach (float v in new[] { 0.55f, 0.7f, 0.85f })
                for (int i = 0; i < 4; i++)
                {
                    Vector3 Q(int c, float row) => Hang(c / 4f, row) + V(0f, 0f, -0.003f);
                    m.Quad(Q(i, v), Q(i + 1, v), Q(i + 1, v + 0.07f), Q(i, v + 0.07f), Vector3.back);
                }
                for (int i = 0; i < 5; i++) m.Bar(Hang((i + 0.5f) / 5f, 1f) + V(0f, 0.004f, 0.005f), Hang((i + 0.5f) / 5f, 1f) + V((i % 3 - 1) * 0.003f, -0.026f, 0.004f), 0.009f, 0.006f, Vector3.back);
                return;
            }
            m.Lathe(new[] { P(0.085f, 0.315f), P(0.122f, 0.318f), P(0.136f, 0.333f), P(0.132f, 0.35f), P(0.139f, 0.362f), P(0.132f, 0.38f), P(0.1f, 0.388f) }, 16, V(0f, 0f, -0.012f));
            S.Sheet(m, 4, 6, 0.01f, (i, j) => Hang(i / 4f, j / 6f));
            m.Sphere(V(0.06f, 0.342f, -0.14f), V(0.035f, 0.029f, 0.022f), 9, 6); // 매듭
        });
    }
}
