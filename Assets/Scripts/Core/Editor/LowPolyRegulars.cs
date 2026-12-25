using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>단골손님 머리·안경·옷 메시 (손님 가운데 기준, 앞이 -Z)와 선물 모델 메시 (바닥 가운데 기준, 앞이 -Z)</summary>
    public static class LowPolyRegulars
    {
        // ---- 할머니 ----
        /// <summary>뽀글 파마머리</summary>
        public static Mesh PermHair => L.Save("RegularPermHair", m =>
        {
            var c = new Vector3(0f, 0.65f, 0.03f);
            m.Sphere(c, new Vector3(0.215f, 0.195f, 0.2f), 12, 7);
            foreach ((float up, int count, float faceHalf) in new[] { (-18f, 12, 75f), (8f, 12, 62f), (34f, 10, 0f), (60f, 6, 0f), (88f, 1, 0f) })
            {
                for (int i = 0; i < count; i++)
                {
                    float az = 360f * (i + (count == 10 ? 0.5f : 0f)) / count; // 0 = 앞(-Z)
                    if (Mathf.Abs(Mathf.DeltaAngle(0f, az)) < faceHalf) continue; // 얼굴은 비움
                    float a = az * Mathf.Deg2Rad, e = up * Mathf.Deg2Rad;
                    var p = c + new Vector3(Mathf.Sin(a) * Mathf.Cos(e) * 0.215f, Mathf.Sin(e) * 0.2f, -Mathf.Cos(a) * Mathf.Cos(e) * 0.2f);
                    m.Sphere(p, Vector3.one * 0.064f, 7, 5);
                }
            }
        });

        /// <summary>동그란 안경</summary>
        public static Mesh RoundGlasses => L.Save("RegularRoundGlasses", m =>
        {
            foreach (float s in new[] { -1f, 1f })
            {
                const int n = 10;
                Vector3 At(int i)
                {
                    float a = 2f * Mathf.PI * i / n;
                    return new Vector3(s * 0.08f + Mathf.Cos(a) * 0.055f, 0.588f + Mathf.Sin(a) * 0.055f, -0.212f + 0.012f * Mathf.Cos(a) * s);
                }
                for (int i = 0; i < n; i++) m.Bar(At(i), At(i + 1), 0.012f, 0.012f, Vector3.back);
                m.Bar(new Vector3(s * 0.135f, 0.595f, -0.2f), new Vector3(s * 0.205f, 0.605f, -0.02f), 0.01f, 0.012f);
            }
            m.Bar(new Vector3(-0.025f, 0.592f, -0.217f), new Vector3(0.025f, 0.592f, -0.217f), 0.012f, 0.012f, Vector3.back);
        });

        /// <summary>누빔 조끼 (외투 위에 덧입음)</summary>
        public static Mesh Vest => L.Save("RegularVest", m =>
        {
            LowPolyCoats.Layer(m, 0.02f, -0.3f, -0.2f, -0.02f, 0.12f, 0.22f, 0.3f, 0.335f);
        });

        /// <summary>조끼 가장자리 털과 앞섶</summary>
        public static Mesh VestTrim => L.Save("RegularVestTrim", m =>
        {
            Vector3 a = LowPolyCoats.At(-0.33f, 0.018f), b = LowPolyCoats.At(-0.3f, 0.04f), c = LowPolyCoats.At(-0.27f, 0.018f);
            m.Loft(new[] { a, b, c }, 12, Vector3.zero, capBottom: false, capTop: false, angleOffsetDeg: 15f);
            LowPolyCoats.FrontBand(m, 0f, 0.05f, 0.026f, 0.022f, -0.28f, -0.2f, -0.02f, 0.12f, 0.22f, 0.3f);
        });

        /// <summary>조끼 꽃무늬</summary>
        public static Mesh VestFlowers => L.Save("RegularVestFlowers", m =>
        {
            foreach (Vector2 p in new[] { new Vector2(-0.13f, 0.14f), new Vector2(0.15f, 0.06f), new Vector2(-0.17f, -0.06f), new Vector2(0.12f, -0.14f), new Vector2(-0.1f, -0.2f) })
            {
                float z = LowPolyCoats.Front(p.x, p.y, 0.024f);
                for (int i = 0; i < 5; i++)
                {
                    float a = 2f * Mathf.PI * i / 5f;
                    m.Sphere(new Vector3(p.x + Mathf.Cos(a) * 0.02f, p.y + Mathf.Sin(a) * 0.02f, z), new Vector3(0.014f, 0.014f, 0.01f), 6, 3);
                }
            }
        });

        // ---- 학생 ----
        /// <summary>책가방 + 어깨끈</summary>
        public static Mesh Backpack => L.Save("RegularBackpack", m =>
        {
            m.TaperBox(new Vector3(0f, -0.24f, 0.31f), new Vector2(0.42f, 0.22f), new Vector2(0.36f, 0.18f), 0.56f);
            m.Sphere(new Vector3(0f, 0.32f, 0.3f), new Vector3(0.18f, 0.06f, 0.09f), 8, 4);
            m.TaperBox(new Vector3(0f, -0.2f, 0.43f), new Vector2(0.3f, 0.08f), new Vector2(0.27f, 0.05f), 0.24f); // 앞주머니
            foreach (float s in new[] { -1f, 1f })
            {
                var line = new[]
                {
                    new Vector3(s * 0.15f, 0.34f, 0.2f), new Vector3(s * 0.15f, 0.405f, 0.02f), new Vector3(s * 0.155f, 0.34f, -0.135f),
                    new Vector3(s * 0.165f, 0.2f, -0.19f), new Vector3(s * 0.185f, 0f, -0.188f), new Vector3(s * 0.23f, -0.14f, -0.165f),
                };
                for (int i = 0; i + 1 < line.Length; i++) m.Bar(line[i], line[i + 1], 0.055f, 0.022f, i < 2 ? Vector3.up : Vector3.back);
            }
        });

        /// <summary>가슴 이름표</summary>
        public static Mesh NameTag => L.Save("RegularNameTag", m => m.Box(new Vector3(-0.098f, 0.17f, LowPolyCoats.Front(-0.098f, 0.17f, 0.008f)), new Vector3(0.07f, 0.035f, 0.014f)));

        // ---- 회사원 ----
        /// <summary>옆으로 넘긴 앞머리</summary>
        public static Mesh SweptBangs => L.Save("RegularSweptBangs", m =>
        {
            m.Sphere(new Vector3(0.05f, 0.765f, -0.12f), new Vector3(0.15f, 0.06f, 0.085f), 9, 5);
            m.Sphere(new Vector3(-0.12f, 0.745f, -0.105f), new Vector3(0.075f, 0.05f, 0.07f), 8, 5);
            m.Sphere(new Vector3(0.155f, 0.72f, -0.095f), new Vector3(0.05f, 0.055f, 0.06f), 7, 5);
        });

        /// <summary>네모 안경</summary>
        public static Mesh SquareGlasses => L.Save("RegularSquareGlasses", m =>
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 P(float x, float y) => new Vector3(s * 0.08f + x, 0.59f + y, -0.21f - 0.012f * s * -x / 0.055f);
                Vector3[] c = { P(-0.055f, 0.036f), P(0.055f, 0.036f), P(0.05f, -0.04f), P(-0.05f, -0.04f) };
                for (int i = 0; i < 4; i++) m.Bar(c[i], c[(i + 1) % 4], i == 0 ? 0.018f : 0.011f, 0.012f, Vector3.back);
                m.Bar(new Vector3(s * 0.135f, 0.61f, -0.2f), new Vector3(s * 0.205f, 0.61f, -0.02f), 0.01f, 0.012f);
            }
            m.Bar(new Vector3(-0.026f, 0.612f, -0.215f), new Vector3(0.026f, 0.612f, -0.215f), 0.012f, 0.012f, Vector3.back);
        });

        /// <summary>코트 사이로 보이는 흰 셔츠와 옷깃</summary>
        public static Mesh Shirt => L.Save("RegularShirt", m =>
        {
            for (int i = 0; i < OpenRows.Length - 1; i++) // 앞이 V자로 열림
            {
                Vector3 P(int row, float s) => new Vector3(s * OpenHalf(OpenRows[row]), OpenRows[row], LowPolyCoats.Front(s * OpenHalf(OpenRows[row]), OpenRows[row], 0.008f));
                m.Quad(P(i, -1f), P(i, 0f), P(i + 1, 0f), P(i + 1, -1f), Vector3.back);
                m.Quad(P(i, 0f), P(i, 1f), P(i + 1, 1f), P(i + 1, 0f), Vector3.back);
            }
            m.Loft(new[] { new Vector3(0.315f, 0.2f, 0.172f), new Vector3(0.36f, 0.194f, 0.176f), new Vector3(0.43f, 0.145f, 0.134f) }, 12, Vector3.zero, angleOffsetDeg: 15f);
        });

        // 코트가 열린 자리: 아래 0에서 위로 갈수록 벌어짐
        private static readonly float[] OpenRows = { 0f, 0.06f, 0.12f, 0.17f, 0.22f, 0.26f, 0.3f, 0.35f };
        private static float OpenHalf(float y) => 0.115f * Mathf.InverseLerp(0f, 0.35f, y);

        /// <summary>넥타이</summary>
        public static Mesh Necktie => L.Save("RegularNecktie", m =>
        {
            m.Box(new Vector3(0f, 0.35f, -0.172f), new Vector3(0.055f, 0.05f, 0.03f));
            LowPolyCoats.FrontBand(m, 0f, 0.042f, 0.016f, 0.016f, 0.13f, 0.22f, 0.3f, 0.345f);
            LowPolyCoats.FrontBand(m, 0f, 0.056f, 0.016f, 0.018f, 0.055f, 0.12f, 0.15f);
        });

        /// <summary>코트 깃 (V자)</summary>
        public static Mesh Lapels => L.Save("RegularLapels", m =>
        {
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < OpenRows.Length - 1; i++)
                {
                    // 열린 자리 가장자리에서 바깥으로 접힌 깃 (아래로 갈수록 좁아짐)
                    Vector3 P(int row, float o) => new Vector3(s * (OpenHalf(OpenRows[row]) + o * (0.03f + 0.09f * OpenRows[row])), OpenRows[row], 0f);
                    Vector3 Z(Vector3 p) => new Vector3(p.x, p.y, LowPolyCoats.Front(p.x, p.y, 0.014f));
                    m.DoubleQuad(Z(P(i, 0f)), Z(P(i, 1f)), Z(P(i + 1, 1f)), Z(P(i + 1, 0f)), Vector3.back);
                }
        });

        // ---- 선물 ----
        /// <summary>목도리: 세 겹으로 접어 놓고 한쪽 끝을 앞으로 늘어뜨림</summary>
        public static Mesh GiftScarf => L.Save("GiftScarf", m =>
        {
            for (int i = 0; i < 3; i++)
            {
                float y = 0.05f + i * 0.095f, w = 0.33f - i * 0.012f, d = 0.21f - i * 0.01f;
                m.Append(new LowPolyMesh().Slab(new[]
                {
                    new Vector2(-w, -d + 0.05f), new Vector2(-w + 0.05f, -d), new Vector2(w - 0.05f, -d), new Vector2(w, -d + 0.05f),
                    new Vector2(w, d - 0.05f), new Vector2(w - 0.05f, d), new Vector2(-w + 0.05f, d), new Vector2(-w, d - 0.05f)
                }, Vector2.zero, 0f, 0.05f, 0.9f), new Vector3(0f, y, 0f), Vector3.zero, Vector3.one);
            }
            m.Box(new Vector3(0.12f, 0.19f, -0.215f), new Vector3(0.22f, 0.22f, 0.05f)); // 늘어뜨린 끝
        });

        /// <summary>목도리 줄무늬와 술</summary>
        public static Mesh GiftScarfStripes => L.Save("GiftScarfStripes", m =>
        {
            foreach (float x in new[] { -0.24f, -0.15f }) m.Box(new Vector3(x, 0.16f, 0f), new Vector3(0.045f, 0.262f, 0.43f));
            foreach (float y in new[] { 0.13f, 0.19f }) m.Box(new Vector3(0.12f, y, -0.216f), new Vector3(0.226f, 0.028f, 0.056f));
            for (int i = 0; i < 5; i++) m.Box(new Vector3(0.03f + i * 0.045f, 0.05f, -0.215f), new Vector3(0.024f, 0.07f, 0.03f));
        });

        /// <summary>그림 액자 (뒤로 조금 기댄 자리는 놓는 쪽에서)</summary>
        public static Mesh GiftFrame => L.Save("GiftFrame", m =>
        {
            m.Box(new Vector3(0f, 0.03f, 0f), new Vector3(0.74f, 0.06f, 0.06f));
            m.Box(new Vector3(0f, 0.57f, 0f), new Vector3(0.74f, 0.06f, 0.06f));
            m.Box(new Vector3(-0.34f, 0.3f, 0f), new Vector3(0.06f, 0.5f, 0.06f));
            m.Box(new Vector3(0.34f, 0.3f, 0f), new Vector3(0.06f, 0.5f, 0.06f));
        });
        public static Mesh GiftPaper => L.Save("GiftPaper", m => m.Box(new Vector3(0f, 0.3f, 0.01f), new Vector3(0.64f, 0.5f, 0.02f)));
        /// <summary>그림: 빨간 천막</summary>
        public static Mesh DrawingRoof => L.Save("GiftDrawingRoof", m => m.Append(new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(0.46f, 0.012f), new Vector2(0.36f, 0.012f), 0.1f), new Vector3(0f, 0.38f, -0.006f), Vector3.zero, Vector3.one));
        /// <summary>그림: 가판대와 기둥</summary>
        public static Mesh DrawingStall => L.Save("GiftDrawingStall", m =>
        {
            m.Box(new Vector3(0f, 0.16f, -0.006f), new Vector3(0.44f, 0.12f, 0.012f));
            foreach (float s in new[] { -1f, 1f }) m.Box(new Vector3(s * 0.19f, 0.3f, -0.006f), new Vector3(0.018f, 0.18f, 0.012f));
        });
        /// <summary>그림: 웃는 얼굴 (살구색 동그라미)</summary>
        public static Mesh DrawingFace => L.Save("GiftDrawingFace", m => m.Sphere(new Vector3(0f, 0.285f, -0.004f), new Vector3(0.055f, 0.055f, 0.012f), 10, 4));

        /// <summary>텀블러 몸통 (손잡이 없이 위가 조금 넓음)</summary>
        public static Mesh GiftTumbler => L.Save("GiftTumbler", m =>
            m.Loft(new[] { new Vector3(0f, 0.13f, 0.13f), new Vector3(0.04f, 0.145f, 0.145f), new Vector3(0.52f, 0.175f, 0.175f) }, 14, Vector3.zero));
        /// <summary>텀블러 뚜껑과 띠</summary>
        public static Mesh GiftTumblerLid => L.Save("GiftTumblerLid", m =>
        {
            m.Loft(new[] { new Vector3(0.52f, 0.185f, 0.185f), new Vector3(0.58f, 0.18f, 0.18f), new Vector3(0.62f, 0.13f, 0.13f) }, 14, Vector3.zero);
            m.Box(new Vector3(0f, 0.635f, -0.07f), new Vector3(0.09f, 0.03f, 0.06f));
            m.Loft(new[] { new Vector3(0.14f, 0.156f, 0.156f), new Vector3(0.22f, 0.161f, 0.161f) }, 14, Vector3.zero, capBottom: false, capTop: false);
        });
        /// <summary>텀블러 앞 하트</summary>
        public static Mesh GiftTumblerHeart => L.Save("GiftTumblerHeart", m =>
        {
            m.Sphere(new Vector3(-0.03f, 0.375f, -0.166f), new Vector3(0.04f, 0.04f, 0.018f), 8, 4);
            m.Sphere(new Vector3(0.03f, 0.375f, -0.166f), new Vector3(0.04f, 0.04f, 0.018f), 8, 4);
            m.Append(new LowPolyMesh().Box(Vector3.zero, new Vector3(0.066f, 0.066f, 0.026f)), new Vector3(0f, 0.35f, -0.163f), new Vector3(0f, 0f, 45f), Vector3.one);
        });
    }
}
