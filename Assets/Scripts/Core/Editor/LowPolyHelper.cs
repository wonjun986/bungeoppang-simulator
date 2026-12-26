using System;
using UnityEngine;
using K = BungeoppangSim.Core.EditorTools.LowPolyCoats;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>조수 옷 메시: 스웨터, 앞치마, 목수건, 모자, 목장갑 (손님 가운데 기준, 앞이 -Z). 얼굴·머리·다리는 손님 메시를 같이 씀</summary>
    internal static class LowPolyHelper
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // 스웨터 옆모습: (높이, 가로 반지름, 앞뒤 반지름)
        private static readonly Vector3[] Knit =
        {
            V(-0.37f, 0.258f, 0.198f), V(-0.355f, 0.272f, 0.208f), V(-0.31f, 0.272f, 0.208f), V(-0.298f, 0.262f, 0.2f), V(-0.2f, 0.27f, 0.206f), V(-0.05f, 0.258f, 0.2f),
            V(0.1f, 0.266f, 0.203f), V(0.2f, 0.278f, 0.2f), V(0.29f, 0.262f, 0.178f), V(0.345f, 0.205f, 0.152f), V(0.39f, 0.125f, 0.11f)
        };

        /// <summary>스웨터 앞면의 z</summary>
        public static float Front(float x, float y, float grow) => K.Front(Knit, x, y, grow);
        private static Vector3 Chest(float x, float y, float grow) => V(x, y, Front(x, y, grow));
        private static Vector3 Back(float x, float y, float grow) => V(x, y, -Front(x, y, grow));

        public static Mesh Sweater => L.Save("HelperSweater", m => K.Body(m, Knit, (r, k) => r < 3 ? (k % 2 == 0 ? 0.012f : -0.012f) : 0f)); // 골지 밑단

        public static Mesh Sleeve => L.Save("HelperSleeve", m =>
        {
            K.Limb(m, 11, V(0.082f, 0f, 0.034f), V(0.06f, 0f, 0.074f), V(0.004f, 0f, 0.1f), V(-0.1f, 0.003f, 0.093f), V(-0.21f, 0.006f, 0.083f), V(-0.25f, 0.004f, 0.087f),
                V(-0.3f, -0.007f, 0.08f), V(-0.4f, -0.037f, 0.08f), V(-0.445f, -0.053f, 0.088f), V(-0.465f, -0.06f, 0.07f));
            K.Limb(m, 12, V(-0.455f, -0.056f, 0.068f), V(-0.465f, -0.06f, 0.076f), V(-0.477f, -0.064f, 0.07f), V(-0.489f, -0.068f, 0.076f), V(-0.5f, -0.072f, 0.07f));
        });

        /// <summary>목장갑의 빨간 고무 손바닥. side = 왼손 -1, 오른손 1</summary>
        public static Mesh GlovePalm(float side) => L.Save(side < 0f ? "HelperPalmL" : "HelperPalmR", m =>
        {
            m.Sphere(V(-side * 0.036f, -0.612f, -0.108f), V(0.056f, 0.062f, 0.066f), 10, 7);
            m.Sphere(V(-side * 0.054f, -0.578f, -0.174f), V(0.027f, 0.044f, 0.031f), 8, 6);
        });

        // ---- 앞치마 ----
        // 몸 앞을 감싸는 천의 점. 각도 0 = 앞, 허리 아래로 퍼지고 밑단에 주름
        private static Vector3 Skirt(float angle, float y, float lift)
        {
            Vector3 r = K.At(Knit, Mathf.Max(y, -0.2f), 0.02f + lift);
            float drop = Mathf.InverseLerp(-0.1f, -0.57f, y), grow = Mathf.Max(0f, -0.05f - y) * 0.12f + 0.011f * Mathf.Cos(angle * Mathf.PI / 13.5f) * drop * drop, a = angle * Mathf.Deg2Rad;
            return V(Mathf.Sin(a) * (r.y + grow), y, -Mathf.Cos(a) * (r.z + grow));
        }

        private static float BibHalf(float y) => Mathf.Lerp(43f, 33f, Mathf.InverseLerp(-0.03f, 0.25f, y));

        /// <summary>앞치마: 치마, 가슴판, 등에서 엇갈리는 끈, 허리끈과 뒤로 묶은 리본, 큰 주머니</summary>
        public static Mesh Apron => L.Save("HelperApron", m =>
        {
            float[] rows = { -0.03f, -0.12f, -0.22f, -0.32f, -0.42f, -0.5f, -0.57f };
            S.Sheet(m, 24, rows.Length - 1, 0.012f, (i, j) => Skirt(Mathf.Lerp(-81f, 81f, i / 24f), rows[j], 0f));
            S.Sheet(m, 10, 5, 0.012f, (i, j) =>
            {
                float y = Mathf.Lerp(0.25f, -0.04f, j / 5f);
                return Skirt(Mathf.Lerp(-1f, 1f, i / 10f) * BibHalf(y), y, 0f);
            });
            S.Sheet(m, 10, 3, 0.014f, (i, j) => Skirt(Mathf.Lerp(-37f, 37f, i / 10f), Mathf.Lerp(-0.16f, -0.35f, j / 3f), 0.013f)); // 주머니

            foreach (float s in Sides)
            {
                float over = s < 0f ? 0.016f : 0.024f; // 등에서 겹치는 순서
                var path = new[]
                {
                    Chest(s * 0.128f, 0.235f, 0.024f), Chest(s * 0.135f, 0.3f, 0.018f), V(s * 0.136f, 0.36f, -0.08f), V(s * 0.136f, 0.388f, 0f), V(s * 0.13f, 0.36f, 0.08f),
                    Back(s * 0.115f, 0.3f, over), Back(s * 0.07f, 0.2f, over), Back(0f, 0.08f, over), Back(-s * 0.075f, -0.03f, over)
                };
                var up = new[] { V(0f, 0.1f, -1f), V(0f, 0.4f, -1f), V(0f, 1f, -0.8f), V(0f, 1f, 0f), V(0f, 1f, 0.8f), V(0f, 0.4f, 1f), V(0f, 0.1f, 1f), V(0f, 0f, 1f), V(0f, 0f, 1f) };
                S.Ribbon(m, path, up, 0.046f, 0.012f);
                // 뒤로 묶은 리본
                Vector3 knot = Back(0f, -0.03f, 0.045f);
                m.Append(new LowPolyMesh().Sphere(Vector3.zero, V(0.056f, 0.032f, 0.018f), 10, 6), knot + V(s * 0.058f, 0.008f, 0f), V(0f, 0f, s * 20f), Vector3.one);
                S.Ribbon(m, new[] { knot + V(s * 0.008f, -0.01f, -0.004f), knot + V(s * 0.034f, -0.075f, 0.006f), knot + V(s * 0.05f, -0.155f, -0.002f) }, new[] { Vector3.forward, Vector3.forward, Vector3.forward }, 0.034f, 0.01f);
            }
            m.Sphere(Back(0f, -0.03f, 0.048f), V(0.02f, 0.022f, 0.018f), 8, 5);
            K.Layer(m, Knit, 0.03f, -0.055f, -0.045f, -0.012f, -0.002f);
        });

        /// <summary>앞치마의 크림색 테두리: 가슴판 위, 주머니 위와 가운데 박음질, 밑단</summary>
        public static Mesh ApronTrim => L.Save("HelperApronTrim", m =>
        {
            S.Sheet(m, 10, 1, 0.01f, (i, j) => Skirt(Mathf.Lerp(-1f, 1f, i / 10f) * BibHalf(0.25f), 0.254f - 0.02f * j, 0.006f));
            S.Sheet(m, 10, 1, 0.01f, (i, j) => Skirt(Mathf.Lerp(-37f, 37f, i / 10f), -0.157f - 0.018f * j, 0.019f));
            S.Sheet(m, 24, 1, 0.01f, (i, j) => Skirt(Mathf.Lerp(-81f, 81f, i / 24f), -0.525f - 0.016f * j, 0.005f));
            S.Sheet(m, 1, 3, 0.008f, (i, j) => Skirt((i - 0.5f) * 1.8f, Mathf.Lerp(-0.175f, -0.35f, j / 3f), 0.017f));
        });

        // ---- 허리에 꽂은 수건 ----
        private static Vector3 Towel(float u, float t, float lift) => Skirt(-58f + u * 17f, Mathf.Lerp(-0.012f, -0.27f, t), 0.026f + 0.006f * Mathf.Sin(t * 7f + u * 3f) + lift);
        public static Mesh TowelCloth => L.Save("HelperTowel", m => S.Sheet(m, 3, 5, 0.014f, (i, j) => Towel(i / 3f - 0.5f, j / 5f, 0f)));

        // ---- 목수건 ----
        /// <summary>목에 두른 삼각 수건 (뒤에서 묶음)과 수건 줄무늬</summary>
        public static Mesh Kerchief => L.Save("HelperKerchief", m =>
        {
            S.Hoop(m, V(0f, 0.384f, 0f), 0.15f, 0.13f, 0.034f, 0.014f, 28, 7, 0.06f);
            S.Sheet(m, 6, 5, 0.012f, (i, j) =>
            {
                float t = j / 5f, x = (i / 6f - 0.5f) * Mathf.Lerp(0.25f, 0.012f, t), y = Mathf.Lerp(0.372f, 0.225f, t);
                return V(x, y, Mathf.Lerp(-0.158f + Mathf.Abs(x) * 0.35f, Front(x, y, 0.045f), Mathf.Min(1f, t * 1.6f)));
            });
            m.Sphere(V(0f, 0.385f, 0.168f), V(0.024f, 0.022f, 0.02f), 8, 5);
            foreach (float s in Sides)
                S.Ribbon(m, new[] { V(s * 0.01f, 0.38f, 0.172f), V(s * 0.04f, 0.335f, 0.198f), V(s * 0.06f, 0.285f, 0.21f) }, new[] { Vector3.forward, Vector3.forward, Vector3.forward }, 0.036f, 0.01f);
            foreach (float t in new[] { 0.78f, 0.88f }) S.Sheet(m, 3, 1, 0.01f, (i, j) => Towel((i / 3f - 0.5f) * 1.04f, t + 0.05f * j, 0.004f));
        });

        // ---- 모자 (위에 붕어빵이 얹힘) ----
        private static readonly Vector3 CapCenter = new Vector3(0f, 0.735f, 0.012f);

        /// <summary>주름 잡힌 둥근 모자와 띠</summary>
        public static Mesh Cap => L.Save("HelperHeadBand", m =>
        {
            m.Loft(new[] { V(0f, 0.226f, 0.222f), V(0.004f, 0.236f, 0.232f), V(0.05f, 0.24f, 0.236f), V(0.056f, 0.23f, 0.226f) }, 20, CapCenter, capBottom: false, capTop: false);
            S.Ribbed(m, CapCenter, 11, 0.045f, true, V(0.05f, 0.228f, 0.224f), V(0.075f, 0.254f, 0.25f), V(0.115f, 0.25f, 0.246f), V(0.15f, 0.205f, 0.201f), V(0.17f, 0.11f, 0.11f));
        });

        public static Mesh CapTrim => L.Save("HelperCapTrim", m => m.Loft(new[] { V(0.045f, 0.238f, 0.234f), V(0.049f, 0.246f, 0.242f), V(0.059f, 0.246f, 0.242f), V(0.063f, 0.236f, 0.232f) }, 20, CapCenter, capBottom: false, capTop: false));
    }
}
