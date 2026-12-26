using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using R = BungeoppangSim.Core.EditorTools.LowPolySkin.Ring;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>바지와 신발 한 짝 메시 (엉덩이 관절 기준, 발바닥 y -0.6, 앞이 -Z). 신발은 외투마다 다름: 코트 = 가죽 구두, 패딩 = 운동화, 떡볶이 코트 = 털 장화</summary>
    internal static class LowPolyLegs
    {
        private static readonly LowPolySkin Leg = new LowPolySkin(12,
            new R(-0.552f, 0.098f, 0.103f, 0.006f), new R(-0.545f, 0.104f, 0.109f, 0.006f), new R(-0.506f, 0.105f, 0.11f, 0.006f), new R(-0.5f, 0.093f, 0.098f, 0.008f), new R(-0.45f, 0.092f, 0.099f, 0.01f),
            new R(-0.36f, 0.097f, 0.104f, 0.006f), new R(-0.27f, 0.102f, 0.107f, -0.004f), new R(-0.21f, 0.1f, 0.105f, -0.003f), new R(-0.08f, 0.112f, 0.115f), new R(0.04f, 0.12f, 0.122f));

        /// <summary>바지: 무릎이 살짝 나오고 밑단을 접음</summary>
        public static Mesh Pants => L.Save("CustomerLeg", Leg.Build);

        /// <summary>몸뻬 바지의 꽃무늬 (할머니)</summary>
        public static Mesh PantsFlowers => L.Save("RegularPantsFlowers", m =>
        {
            for (int i = 0; i < 11; i++)
            {
                float angle = i * 137.5f, y = Mathf.Lerp(-0.47f, -0.12f, i / 10f);
                for (int k = 0; k < 5; k++)
                {
                    float a = Mathf.PI * 2f * k / 5f;
                    Leg.Spot(m, angle, y, new Vector2(0.0095f, 0.0095f), 0.004f, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.013f, 6);
                }
            }
        });

        // 발등에서 발목으로 이어지는 겉감
        private static readonly LowPolySkin Upper = new LowPolySkin(14,
            new R(-0.585f, 0.079f, 0.138f, -0.052f), new R(-0.56f, 0.083f, 0.141f, -0.052f), new R(-0.535f, 0.08f, 0.128f, -0.047f), new R(-0.512f, 0.073f, 0.103f, -0.03f), new R(-0.49f, 0.069f, 0.083f, -0.008f), new R(-0.455f, 0.07f, 0.08f, 0.004f));

        private static void Sole(LowPolyMesh m, float height, float grow)
        {
            float top = -0.6f + height;
            new LowPolySkin(14, new R(-0.6f, 0.081f + grow, 0.139f + grow, -0.052f), new R(-0.592f, 0.085f + grow, 0.143f + grow, -0.052f), new R(top, 0.085f + grow, 0.143f + grow, -0.052f)).Build(m);
        }

        // ---- 가죽 구두 ----
        public static Mesh Boot => L.Save("CustomerShoe", m =>
        {
            Upper.Build(m);
            foreach (float s in new[] { -1f, 1f }) Upper.Stripe(m, 0.008f, 0.004f, 0.6f, new Vector2(s * 62f, -0.566f), new Vector2(s * 34f, -0.543f), new Vector2(s * 10f, -0.536f)); // 앞코 이음새
        });

        public static Mesh BootSole => L.Save("CustomerShoeSole", m =>
        {
            Sole(m, 0.022f, 0.003f);
            new LowPolySkin(10, new R(-0.6f, 0.066f, 0.05f, 0.036f), new R(-0.572f, 0.07f, 0.054f, 0.036f)).Build(m); // 뒷굽
        });

        // ---- 운동화 ----
        public static Mesh Sneaker => L.Save("CustomerSneaker", m =>
        {
            Upper.Build(m);
            S.Hoop(m, new Vector3(0f, -0.49f, -0.004f), 0.064f, 0.076f, 0.014f, 0f, 14, 6); // 푹신한 발목
        });

        /// <summary>운동화의 흰 부분: 두꺼운 밑창, 앞코, 끈, 옆 줄무늬</summary>
        public static Mesh SneakerTrim => L.Save("CustomerSneakerTrim", m =>
        {
            Sole(m, 0.034f, 0.004f);
            Upper.Patch(m, 0f, -0.572f, -0.538f, v => 34f * Mathf.Sqrt(1f - v * v), 0.004f, rows: 4);
            foreach (float y in new[] { -0.527f, -0.515f, -0.502f }) Upper.Stripe(m, 0.008f, 0.005f, 0.9f, new Vector2(-26f, y), new Vector2(26f, y));
            foreach (float s in new[] { -1f, 1f })
            foreach (float a in new[] { 82f, 100f }) Upper.Stripe(m, 0.011f, 0.004f, 0.8f, new Vector2(s * a, -0.565f), new Vector2(s * (a - 14f), -0.512f));
        });

        // ---- 털 장화 (바지 밑단을 덮음) ----
        public static Mesh SnowBoot => L.Save("CustomerSnowBoot", m => new LowPolySkin(14,
            new R(-0.585f, 0.106f, 0.165f, -0.038f), new R(-0.55f, 0.114f, 0.168f, -0.036f), new R(-0.523f, 0.115f, 0.156f, -0.026f), new R(-0.497f, 0.113f, 0.137f, -0.01f), new R(-0.465f, 0.11f, 0.124f, 0.002f),
            new R(-0.43f, 0.112f, 0.121f, 0.006f), new R(-0.405f, 0.115f, 0.123f, 0.006f)).Build(m));

        public static Mesh SnowBootFur => L.Save("CustomerSnowBootFur", m =>
        {
            var rng = new System.Random(3);
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 2f * i / 10f;
                S.Blob(m, new Vector3(Mathf.Sin(a) * 0.101f, -0.402f, -Mathf.Cos(a) * 0.109f + 0.006f), new Vector3(0.04f, 0.03f, 0.04f), rng, 0.12f);
            }
            new LowPolySkin(14, new R(-0.6f, 0.108f, 0.168f, -0.038f), new R(-0.592f, 0.113f, 0.173f, -0.038f), new R(-0.574f, 0.113f, 0.173f, -0.038f)).Build(m);
        });

        /// <summary>현관에 벗어 둔 구두 두 짝 (손님 가운데 기준, 바닥 y -1)</summary>
        public static Mesh ShoePair => L.Save("CustomerShoes", m =>
        {
            var one = new LowPolyMesh();
            Upper.Build(one);
            Sole(one, 0.022f, 0.003f);
            foreach (float x in new[] { -0.12f, 0.12f }) m.Append(one, new Vector3(x, -0.4f, 0f), Vector3.zero, Vector3.one);
        });
    }
}
