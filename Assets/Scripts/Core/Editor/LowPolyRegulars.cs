using UnityEngine;
using K = BungeoppangSim.Core.EditorTools.LowPolyCoats;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>단골손님 안경·옷·가방 메시 (손님 가운데 기준, 앞이 -Z. 머리카락은 LowPolyHair)와 선물 모델 메시 (바닥 가운데 기준, 앞이 -Z)</summary>
    internal static class LowPolyRegulars
    {
        // ---- 할머니 ----
        /// <summary>동그란 안경</summary>
        public static Mesh RoundGlasses => L.Save("RegularRoundGlasses", m =>
        {
            foreach (float s in new[] { -1f, 1f })
            {
                const int n = 14;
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
            foreach ((float from, float to) in new[] { (-0.3f, -0.18f), (-0.18f, -0.06f), (-0.06f, 0.06f), (0.06f, 0.18f), (0.18f, 0.29f) }) // 칸마다 가운데가 부풂
            {
                Vector3 a = K.At(from, 0.016f), b = K.At(Mathf.Lerp(from, to, 0.25f), 0.029f), c = K.At(Mathf.Lerp(from, to, 0.75f), 0.029f), d = K.At(to, 0.016f);
                K.Rings(m, false, false, a, b, c, d);
            }
            K.Layer(m, 0.018f, 0.29f, 0.3f, 0.34f);
        });

        /// <summary>조끼 밑단 털과 앞섶, 꽃 가운데</summary>
        public static Mesh VestTrim => L.Save("RegularVestTrim", m =>
        {
            Vector3 hem = K.At(-0.3f, 0.018f);
            S.Hoop(m, new Vector3(0f, -0.3f, 0f), hem.y, hem.z, 0.026f, 0f, 36, 7, 0.16f);
            K.FrontBand(m, 0f, 0.05f, 0.03f, 0.028f, -0.29f, -0.2f, -0.02f, 0.12f, 0.22f, 0.3f);
            foreach (Vector2 p in Flowers) m.Sphere(new Vector3(p.x, p.y, K.Front(p.x, p.y, 0.036f)), new Vector3(0.012f, 0.012f, 0.009f), 7, 4);
        });

        private static readonly Vector2[] Flowers = { new Vector2(-0.14f, 0.13f), new Vector2(-0.09f, 0.01f), new Vector2(-0.19f, -0.08f), new Vector2(0.13f, -0.05f), new Vector2(-0.1f, -0.2f), new Vector2(0.18f, -0.2f), new Vector2(0.2f, 0.08f) };

        /// <summary>조끼 꽃무늬</summary>
        public static Mesh VestFlowers => L.Save("RegularVestFlowers", m =>
        {
            foreach (Vector2 p in Flowers)
                for (int i = 0; i < 5; i++)
                {
                    float a = 2f * Mathf.PI * i / 5f + p.x * 20f, x = p.x + Mathf.Cos(a) * 0.022f, y = p.y + Mathf.Sin(a) * 0.022f;
                    m.Sphere(new Vector3(x, y, K.Front(x, y, 0.03f)), new Vector3(0.016f, 0.016f, 0.01f), 7, 4);
                }
        });

        // ---- 학생 ----
        /// <summary>둥근 책가방 + 어깨끈</summary>
        public static Mesh Backpack => L.Save("RegularBackpack", m =>
        {
            S.Panel(m, 0f, 0.03f, 0.16f, 0.42f, 0.56f, 0.24f, 0.11f, 0.05f, backward: true);
            S.Panel(m, 0f, -0.11f, 0.385f, 0.32f, 0.22f, 0.075f, 0.055f, 0.03f, backward: true); // 앞주머니
            foreach (float s in new[] { -1f, 1f })
            {
                S.Panel(m, s * 0.2f, -0.13f, 0.2f, 0.07f, 0.2f, 0.14f, 0.018f, 0.012f, backward: true); // 옆주머니
                var line = new[]
                {
                    new Vector3(s * 0.15f, 0.27f, 0.215f), new Vector3(s * 0.143f, 0.355f, 0.15f), new Vector3(s * 0.13f, 0.385f, 0.02f), new Vector3(s * 0.13f, 0.345f, -0.104f),
                    new Vector3(s * 0.15f, 0.26f, -0.174f), new Vector3(s * 0.17f, 0.12f, -0.188f), new Vector3(s * 0.19f, -0.02f, -0.185f), new Vector3(s * 0.235f, -0.14f, -0.165f), new Vector3(s * 0.29f, -0.18f, -0.08f)
                };
                var up = new[]
                {
                    new Vector3(0f, 0.3f, 1f), new Vector3(0f, 0.8f, 0.6f), new Vector3(0f, 1f, -0.1f), new Vector3(0f, 0.7f, -0.7f), new Vector3(s * 0.3f, 0.1f, -1f), new Vector3(s * 0.4f, 0f, -1f), new Vector3(s * 0.5f, 0f, -1f), new Vector3(s * 0.8f, 0f, -0.8f), new Vector3(s, 0f, -0.4f)
                };
                S.Ribbon(m, line, up, 0.06f, 0.022f);
            }
        });

        /// <summary>책가방의 지퍼 줄, 손잡이, 어깨끈 조리개</summary>
        public static Mesh BackpackTrim => L.Save("RegularBackpackTrim", m =>
        {
            const int n = 12;
            var zip = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) // 위쪽을 따라 도는 지퍼
            {
                float a = Mathf.PI * i / n;
                zip[i] = new Vector3(Mathf.Cos(a) * 0.17f, 0.06f + Mathf.Sin(a) * 0.19f, 0.403f);
            }
            m.Ridge(zip, 0.02f, 0.006f, Vector3.forward, 0.9f);
            m.Ridge(new[] { new Vector3(-0.12f, -0.04f, 0.462f), new Vector3(0f, -0.036f, 0.462f), new Vector3(0.12f, -0.04f, 0.462f) }, 0.018f, 0.006f, Vector3.forward, 0.9f);
            m.Box(new Vector3(0.12f, -0.062f, 0.468f), new Vector3(0.014f, 0.04f, 0.01f));
            S.Tube(m, S.Smooth(new[] { new Vector3(-0.055f, 0.3f, 0.25f), new Vector3(-0.045f, 0.36f, 0.26f), new Vector3(0.045f, 0.36f, 0.26f), new Vector3(0.055f, 0.3f, 0.25f) }, 3), new[] { 0.012f, 0.012f, 0.012f, 0.012f, 0.012f, 0.012f, 0.012f, 0.012f, 0.012f, 0.012f }, 6);
            foreach (float s in new[] { -1f, 1f }) m.Append(new LowPolyMesh().Box(Vector3.zero, new Vector3(0.072f, 0.03f, 0.02f)), new Vector3(s * 0.172f, 0.09f, -0.194f), new Vector3(0f, -s * 22f, 0f), Vector3.one);
        });

        /// <summary>붕어빵 열쇠고리를 매단 자리</summary>
        public static readonly Vector3 KeyRing = new Vector3(-0.17f, -0.06f, 0.46f);

        /// <summary>가슴 이름표</summary>
        public static Mesh NameTag => L.Save("RegularNameTag", m => K.Patch(m, -0.105f, 0.17f, new Vector3(0.075f, 0.036f, 0.016f), 0.006f));

        // ---- 회사원 ----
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
            const int n = 6;
            for (int i = 0; i < OpenRows.Length - 1; i++) // 앞이 V자로 열림
            for (int k = 0; k < n; k++)
            {
                Vector3 P(int row, int c)
                {
                    float x = (c * 2f / n - 1f) * OpenHalf(OpenRows[row]);
                    return new Vector3(x, OpenRows[row], K.Front(x, OpenRows[row], 0.008f));
                }
                m.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), Vector3.back);
            }
            K.Rings(m, true, true, new Vector3(0.315f, 0.2f, 0.172f), new Vector3(0.355f, 0.186f, 0.166f), new Vector3(0.425f, 0.14f, 0.128f));
            foreach (float s in new[] { -1f, 1f }) // 접힌 옷깃
                S.Sheet(m, 3, 2, 0.01f, (i, j) =>
                {
                    float a = (s > 0f ? Mathf.Lerp(5f, 62f, i / 3f) : Mathf.Lerp(-62f, -5f, i / 3f)) * Mathf.Deg2Rad, t = j / 2f, near = 1f - Mathf.Abs(a) * Mathf.Rad2Deg / 62f;
                    return new Vector3(Mathf.Sin(a) * Mathf.Lerp(0.148f, 0.205f, t), Mathf.Lerp(0.43f, 0.365f - 0.045f * near, t), -Mathf.Cos(a) * Mathf.Lerp(0.136f, 0.19f, t));
                });
        });

        // 코트가 열린 자리: 아래 0에서 위로 갈수록 벌어짐
        private static readonly float[] OpenRows = { 0f, 0.06f, 0.12f, 0.17f, 0.22f, 0.26f, 0.3f, 0.35f };
        private static float OpenHalf(float y) => 0.115f * Mathf.InverseLerp(0f, 0.35f, y);

        /// <summary>넥타이</summary>
        public static Mesh Necktie => L.Save("RegularNecktie", m =>
        {
            m.TaperBox(new Vector3(0f, 0.322f, -0.186f), new Vector2(0.034f, 0.026f), new Vector2(0.054f, 0.032f), 0.046f); // 매듭
            K.FrontBand(m, 0f, 0.042f, 0.016f, 0.016f, 0.13f, 0.22f, 0.3f, 0.345f);
            K.FrontBand(m, 0f, 0.056f, 0.016f, 0.018f, 0.055f, 0.12f, 0.15f);
        });

        /// <summary>코트 깃 (V자)</summary>
        public static Mesh Lapels => L.Save("RegularLapels", m =>
        {
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < OpenRows.Length - 1; i++)
                {
                    // 열린 자리 가장자리에서 바깥으로 접힌 깃 (아래로 갈수록 좁아짐)
                    Vector3 P(int row, float o) => new Vector3(s * (OpenHalf(OpenRows[row]) + o * (0.03f + 0.09f * OpenRows[row])), OpenRows[row], 0f);
                    Vector3 Z(Vector3 p) => new Vector3(p.x, p.y, K.Front(p.x, p.y, 0.014f));
                    m.DoubleQuad(Z(P(i, 0f)), Z(P(i, 1f)), Z(P(i + 1, 1f)), Z(P(i + 1, 0f)), Vector3.back);
                }
        });

        /// <summary>목에 건 사원증 끈</summary>
        public static Mesh Lanyard => L.Save("RegularLanyard", m =>
        {
            foreach (float s in new[] { -1f, 1f })
            {
                const int n = 6;
                var line = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, x = s * Mathf.Lerp(0.15f, 0.008f, t), y = Mathf.Lerp(0.335f, -0.03f, t);
                    line[i] = new Vector3(x, y, K.Front(x, y, 0.028f));
                }
                S.Ribbon(m, line, System.Array.ConvertAll(line, _ => Vector3.back), 0.016f, 0.008f);
            }
        });

        /// <summary>사원증</summary>
        public static Mesh IdCard => L.Save("RegularIdCard", m => S.Panel(m, 0f, -0.085f, K.Front(0f, -0.085f, 0.02f), 0.078f, 0.108f, 0.016f, 0.012f, 0.005f));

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
