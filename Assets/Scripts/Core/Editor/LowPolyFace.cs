using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using R = BungeoppangSim.Core.EditorTools.LowPolySkin.Ring;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>손님과 조수의 얼굴 메시 (손님 가운데 기준, 앞이 -Z). 눈·볼·입은 얼굴 겉면을 따라 붙음. 배치는 PersonBuilder</summary>
    internal static class LowPolyFace
    {
        /// <summary>눈 높이 (깜빡일 때 여기로 납작해짐)</summary>
        public const float EyeLine = 0.592f;
        private const float EyeAngle = 22.3f;

        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 A(float angle, float y) => new Vector2(angle, y);

        // 턱이 갸름하고 볼이 통통한 머리
        private static readonly LowPolySkin Skin = new LowPolySkin(20,
            new R(0.383f, 0.052f, 0.056f, -0.03f), new R(0.4f, 0.1f, 0.104f, -0.024f), new R(0.435f, 0.152f, 0.15f, -0.014f), new R(0.485f, 0.187f, 0.181f, -0.005f),
            new R(0.54f, 0.202f, 0.196f), new R(0.6f, 0.205f, 0.2f), new R(0.67f, 0.2f, 0.197f), new R(0.735f, 0.178f, 0.18f, 0.004f), new R(0.785f, 0.13f, 0.133f, 0.006f), new R(0.82f, 0.055f, 0.06f, 0.006f));

        /// <summary>머리 + 목 + 귀</summary>
        public static Mesh Head => L.Save("CustomerHead", m =>
        {
            Skin.Build(m);
            m.Loft(new[] { V(0.3f, 0.092f, 0.086f), V(0.41f, 0.084f, 0.08f) }, 12, V(0f, 0f, 0.01f), capBottom: false, capTop: false);
            foreach (float s in Sides) m.Sphere(V(s * 0.205f, 0.598f, 0.004f), V(0.028f, 0.05f, 0.036f), 8, 6);
        });

        public static Mesh Nose => L.Save("CustomerNose", m => m.Sphere(Skin.At(0f, 0.553f), V(0.024f, 0.02f, 0.015f), 10, 6));

        /// <summary>발그레한 볼과 귀 안쪽</summary>
        public static Mesh Cheeks => L.Save("CustomerCheeks", m =>
        {
            foreach (float s in Sides)
            {
                Skin.Spot(m, s * 38f, 0.531f, new Vector2(0.034f, 0.021f), 0.003f);
                m.Sphere(V(s * 0.221f, 0.598f, -0.013f), V(0.013f, 0.028f, 0.02f), 7, 5);
            }
        });

        // ---- 눈 ----
        public static Mesh Eyes => L.Save("CustomerEyes", m =>
        {
            foreach (float s in Sides) Skin.Spot(m, s * EyeAngle, EyeLine, new Vector2(0.027f, 0.038f), 0.004f, points: 14);
        });

        /// <summary>눈동자 아래쪽의 밝은 갈색</summary>
        public static Mesh EyeIris => L.Save("CustomerEyeIris", m =>
        {
            foreach (float s in Sides) Skin.Spot(m, s * EyeAngle, EyeLine, new Vector2(0.018f, 0.015f), 0.0052f, new Vector2(0f, -0.016f), 10);
        });

        /// <summary>눈 반짝임 (큰 점과 작은 점)</summary>
        public static Mesh EyeShine => L.Save("CustomerEyeShine", m =>
        {
            foreach (float s in Sides)
            {
                Skin.Spot(m, s * EyeAngle, EyeLine, new Vector2(0.0095f, 0.012f), 0.0064f, new Vector2(0.008f, 0.014f), 9);
                Skin.Spot(m, s * EyeAngle, EyeLine, new Vector2(0.005f, 0.006f), 0.0064f, new Vector2(-0.01f, -0.011f), 7);
            }
        });

        /// <summary>눈썹 (머리카락 색)</summary>
        public static Mesh Brows => L.Save("CustomerBrows", m =>
        {
            foreach (float s in Sides) Skin.Stripe(m, 0.014f, 0.004f, 0.5f, A(s * 12f, 0.652f), A(s * 21f, 0.657f), A(s * 32f, 0.645f));
        });

        // ---- 입 ----
        /// <summary>작게 웃음 (보통 손님)</summary>
        public static Mesh Smile => L.Save("CustomerSmile", m =>
            Skin.Stripe(m, 0.012f, 0.004f, 0.55f, A(-12f, 0.515f), A(-7f, 0.5015f), A(0f, 0.496f), A(7f, 0.5015f), A(12f, 0.515f)));

        /// <summary>뾰로통한 입과 찌푸린 눈썹 (진상 손님)</summary>
        public static Mesh Frown => L.Save("CustomerFrown", m =>
        {
            Skin.Stripe(m, 0.012f, 0.004f, 0.55f, A(-11f, 0.487f), A(-6f, 0.5005f), A(0f, 0.505f), A(6f, 0.5005f), A(11f, 0.487f));
            foreach (float s in Sides) Skin.Stripe(m, 0.019f, 0.0055f, 0.6f, A(s * 9f, 0.63f), A(s * 21f, 0.645f), A(s * 33f, 0.662f));
        });

        /// <summary>활짝 벌린 입 (조수)</summary>
        public static Mesh OpenSmile => L.Save("PersonOpenSmile", m => Skin.Patch(m, 0f, 0.478f, 0.517f, v => 12.5f * Mathf.Sqrt(v), 0.004f));

        public static Mesh Tongue => L.Save("PersonTongue", m => Skin.Patch(m, 0f, 0.48f, 0.497f, v => 8f * Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.05f, 0.8f, v))), 0.0055f, rows: 5));

        /// <summary>화남 표시 (만화의 핏대): 모자 오른쪽 위에 뜬 ㄱ자 네 개, 꺾인 곳이 가운데를 봄</summary>
        public static Mesh AngerMark => L.Save("CustomerAngerMark", m =>
        {
            Vector3 c = V(0.25f, 0.82f, -0.1f);
            const float gap = 0.022f, arm = 0.055f;
            foreach (float sx in Sides)
            foreach (float sy in Sides)
            {
                Vector3 corner = c + V(sx * gap, sy * gap, 0f);
                m.Bar(corner, corner + V(sx * arm, 0f, 0f), 0.024f, 0.014f, Vector3.back);
                m.Bar(corner, corner + V(0f, sy * arm, 0f), 0.024f, 0.014f, Vector3.back);
            }
        });
    }
}
