using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 손님 외투 메시: 코트, 패딩, 떡볶이 코트의 몸통과 소매, 장갑. 조수도 코트 몸통·소매를 같이 씀.
    /// 몸통은 손님 가운데 기준(발 y -1, 앞이 -Z), 소매·장갑은 어깨 기준(아래로 늘어지고 팔꿈치가 살짝 앞으로 굽음).
    /// 몸에 붙는 것(조끼, 앞치마, 단추, 주머니)은 At·Front로 코트 겉면을 따라감
    /// </summary>
    public static class LowPolyCoats
    {
        /// <summary>어깨 자리 (코트). 패딩은 몸이 두꺼워서 조금 더 바깥</summary>
        public const float ShoulderX = 0.28f, PufferShoulderX = 0.315f, ShoulderY = 0.243f;

        private const int Sides = 12;
        private const float Turn = 15f; // 앞면이 평평하게 오도록 돌림

        // 옆모습: (높이, 가로 반지름, 앞뒤 반지름). 밑단이 퍼지고 허리가 들어가고 어깨가 넓음
        private static readonly Vector3[] Coat =
        {
            new Vector3(-0.46f, 0.33f, 0.248f), new Vector3(-0.435f, 0.342f, 0.257f), new Vector3(-0.2f, 0.296f, 0.222f), new Vector3(-0.02f, 0.27f, 0.206f),
            new Vector3(0.12f, 0.28f, 0.21f), new Vector3(0.22f, 0.29f, 0.205f), new Vector3(0.3f, 0.272f, 0.182f), new Vector3(0.35f, 0.21f, 0.155f), new Vector3(0.39f, 0.125f, 0.11f)
        };
        private static readonly Vector3[] Duffle =
        {
            new Vector3(-0.46f, 0.352f, 0.266f), new Vector3(-0.435f, 0.364f, 0.275f), new Vector3(-0.2f, 0.32f, 0.242f), new Vector3(0f, 0.294f, 0.223f),
            new Vector3(0.2f, 0.292f, 0.21f), new Vector3(0.3f, 0.274f, 0.185f), new Vector3(0.35f, 0.21f, 0.155f), new Vector3(0.39f, 0.125f, 0.11f)
        };

        /// <summary>코트 겉면의 (높이, 가로 반지름, 앞뒤 반지름). grow = 겉으로 띄우는 정도</summary>
        public static Vector3 At(float y, float grow = 0f) => At(Coat, y, grow);

        private static Vector3 At(Vector3[] profile, float y, float grow)
        {
            int i = 0;
            while (i < profile.Length - 2 && profile[i + 1].x < y) i++;
            Vector3 v = Vector3.LerpUnclamped(profile[i], profile[i + 1], Mathf.Clamp01(Mathf.InverseLerp(profile[i].x, profile[i + 1].x, y)));
            return new Vector3(y, v.y + grow, v.z + grow);
        }

        /// <summary>코트 앞면의 z (각진 면 그대로)</summary>
        public static float Front(float x, float y, float grow = 0f) => Front(Coat, x, y, grow);

        private static float Front(Vector3[] profile, float x, float y, float grow)
        {
            Vector3 r = At(profile, y, grow);
            for (int k = 0; k < Sides; k++)
            {
                float a = (Turn + 360f * k / Sides) * Mathf.Deg2Rad, b = (Turn + 360f * (k + 1) / Sides) * Mathf.Deg2Rad;
                Vector2 p = new Vector2(Mathf.Cos(a) * r.y, Mathf.Sin(a) * r.z), q = new Vector2(Mathf.Cos(b) * r.y, Mathf.Sin(b) * r.z);
                if (p.y + q.y < 0f && x >= Mathf.Min(p.x, q.x) && x <= Mathf.Max(p.x, q.x)) return Mathf.Lerp(p.y, q.y, Mathf.InverseLerp(p.x, q.x, x));
            }
            return 0f;
        }

        /// <summary>코트 겉면을 따라가는 옷 한 겹 (아래 y → 위 y)</summary>
        public static void Layer(LowPolyMesh m, float grow, params float[] heights)
        {
            var rows = new Vector3[heights.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = At(heights[i], grow);
            m.Loft(rows, Sides, Vector3.zero, capBottom: false, capTop: false, angleOffsetDeg: Turn);
        }

        /// <summary>코트 앞을 따라 내려오는 띠 (앞섶, 조끼 가장자리)</summary>
        public static void FrontBand(LowPolyMesh m, float x, float width, float thickness, float grow, params float[] heights) => FrontBand(m, Coat, x, width, thickness, grow, heights);

        private static void FrontBand(LowPolyMesh m, Vector3[] profile, float x, float width, float thickness, float grow, params float[] heights)
        {
            // 한 장으로 이어서 (마디마다 끊으면 외곽선이 가로로 생김)
            Vector3 P(int i, float side, float outer)
            {
                float px = x + side * width * 0.5f;
                return new Vector3(px, heights[i], Front(profile, px, heights[i], grow) - outer * thickness * 0.5f);
            }
            int e = heights.Length - 1;
            for (int i = 0; i < e; i++)
            {
                m.Quad(P(i, -1f, 1f), P(i, 1f, 1f), P(i + 1, 1f, 1f), P(i + 1, -1f, 1f), Vector3.back);
                foreach (float s in new[] { -1f, 1f }) m.Quad(P(i, s, 1f), P(i, s, -1f), P(i + 1, s, -1f), P(i + 1, s, 1f), Vector3.right * s);
            }
            m.Quad(P(0, -1f, 1f), P(0, 1f, 1f), P(0, 1f, -1f), P(0, -1f, -1f), Vector3.down);
            m.Quad(P(e, -1f, 1f), P(e, 1f, 1f), P(e, 1f, -1f), P(e, -1f, -1f), Vector3.up);
        }

        // 옷 겉면에 붙는 납작한 상자 (주머니)
        private static void Patch(LowPolyMesh m, Vector3[] profile, float x, float y, Vector3 size, float grow)
        {
            float h = size.x * 0.45f;
            Vector3 a = new Vector3(x - h, y, Front(profile, x - h, y, grow)), b = new Vector3(x + h, y, Front(profile, x + h, y, grow));
            float lean = Mathf.Atan2(Front(profile, x, y - 0.05f, 0f) - Front(profile, x, y + 0.05f, 0f), 0.1f) * Mathf.Rad2Deg; // 밑단으로 갈수록 퍼지는 만큼 눕힘
            m.Append(new LowPolyMesh().Box(Vector3.zero, size), (a + b) * 0.5f, new Vector3(-lean, -Mathf.Atan2(b.z - a.z, b.x - a.x) * Mathf.Rad2Deg, 0f), Vector3.one);
        }

        // 휘어진 팔: 점마다 (자리 y·z, 반지름). 고리가 팔 방향에 수직
        private static void Limb(LowPolyMesh m, int sides, params Vector3[] path)
        {
            Vector3 P(int i) => new Vector3(0f, path[i].x, path[i].y);
            Vector3 Ring(int i, int k)
            {
                Vector3 dir = (P(Mathf.Min(i + 1, path.Length - 1)) - P(Mathf.Max(i - 1, 0))).normalized, forward = Vector3.Cross(Vector3.right, dir);
                float a = 2f * Mathf.PI * (k + 0.5f) / sides;
                return P(i) + (Vector3.right * Mathf.Cos(a) + forward * Mathf.Sin(a)) * path[i].z;
            }
            for (int i = 0; i < path.Length - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                Vector3 a = Ring(i, k), b = Ring(i, k + 1), c = Ring(i + 1, k + 1), d = Ring(i + 1, k);
                m.Quad(a, b, c, d, (a + b + c + d) * 0.25f - (P(i) + P(i + 1)) * 0.5f);
            }
            for (int k = 0; k < sides; k++)
            {
                m.Tri(P(0), Ring(0, k), Ring(0, k + 1), P(0) - P(1));
                int e = path.Length - 1;
                m.Tri(P(e), Ring(e, k), Ring(e, k + 1), P(e) - P(e - 1));
            }
        }

        // ---- 코트 ----
        public static Mesh CoatBody => L.Save("CoatBody", m => m.Loft(Coat, Sides, Vector3.zero, angleOffsetDeg: Turn));

        /// <summary>코트 깃. 셔츠를 받쳐 입으면 끔</summary>
        public static Mesh CoatCollar => L.Save("CoatCollar", m =>
            m.Loft(new[] { new Vector3(0.32f, 0.226f, 0.178f), new Vector3(0.36f, 0.207f, 0.17f), new Vector3(0.425f, 0.158f, 0.136f), new Vector3(0.41f, 0.125f, 0.11f) },
                Sides, Vector3.zero, capBottom: false, angleOffsetDeg: Turn));

        /// <summary>앞섶 (겹친 단). 셔츠나 조끼를 입으면 끔</summary>
        public static Mesh CoatPlacket => L.Save("CoatPlacket", m => FrontBand(m, 0f, 0.085f, 0.03f, 0.004f, -0.455f, -0.2f, -0.02f, 0.12f, 0.22f, 0.3f, 0.345f));

        public static Mesh CoatPockets => L.Save("CoatPockets", m =>
        {
            foreach (float s in new[] { -1f, 1f }) Patch(m, Coat, s * 0.165f, -0.19f, new Vector3(0.13f, 0.05f, 0.03f), 0.007f);
        });

        /// <summary>단추 3개 (앞섶 위)</summary>
        public static Mesh CoatButtons => L.Save("CoatButtons", m =>
        {
            foreach (float y in new[] { 0.17f, 0.02f, -0.13f }) m.Sphere(new Vector3(0f, y, Front(0f, y, 0.021f)), new Vector3(0.026f, 0.026f, 0.012f), 7, 3);
        });

        /// <summary>코트 소매: 둥근 어깨, 살짝 굽은 팔꿈치, 접은 소매 끝</summary>
        public static Mesh CoatSleeve => L.Save("CoatSleeve", m =>
        {
            Limb(m, 9, new Vector3(0.088f, 0f, 0.04f), new Vector3(0.064f, 0f, 0.08f), new Vector3(0.008f, 0f, 0.106f), new Vector3(-0.1f, 0.003f, 0.1f),
                new Vector3(-0.24f, 0.006f, 0.087f), new Vector3(-0.38f, -0.03f, 0.082f), new Vector3(-0.49f, -0.068f, 0.086f));
            Limb(m, 9, new Vector3(-0.44f, -0.05f, 0.097f), new Vector3(-0.51f, -0.076f, 0.101f));
        });

        // ---- 패딩 ----
        // 누빔 칸 사이가 들어가고 가운데가 부풂
        private static readonly Vector3[] Puffer = PufferRows();

        private static Vector3[] PufferRows()
        {
            float[] seams = { -0.43f, -0.285f, -0.14f, 0f, 0.13f, 0.245f, 0.335f };
            float[] wide = { 0.348f, 0.352f, 0.342f, 0.33f, 0.322f, 0.292f };
            var rows = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < wide.Length; i++)
            {
                float a = seams[i], h = seams[i + 1] - seams[i], w = wide[i], next = i + 1 < wide.Length ? wide[i + 1] : 0.24f;
                if (i == 0) rows.Add(new Vector3(a, w * 0.88f, w * 0.68f));
                rows.Add(new Vector3(a + h * 0.28f, w, w * 0.765f));
                rows.Add(new Vector3(a + h * 0.72f, w, w * 0.765f));
                float seam = Mathf.Min(w, next) * 0.915f;
                rows.Add(new Vector3(a + h, seam, seam * 0.76f));
            }
            rows.Add(new Vector3(0.375f, 0.15f, 0.125f));
            return rows.ToArray();
        }

        public static Mesh PufferBody => L.Save("PufferBody", m =>
        {
            m.Loft(Puffer, Sides, Vector3.zero, angleOffsetDeg: Turn);
            // 세운 깃 (턱 밑까지 두툼하게)
            m.Loft(new[] { new Vector3(0.32f, 0.18f, 0.15f), new Vector3(0.345f, 0.212f, 0.186f), new Vector3(0.395f, 0.214f, 0.19f), new Vector3(0.43f, 0.18f, 0.155f), new Vector3(0.42f, 0.14f, 0.12f) },
                Sides, Vector3.zero, capBottom: false, angleOffsetDeg: Turn);
        });

        public static Mesh PufferSleeve => L.Save("PufferSleeve", m =>
        {
            Limb(m, 9, new Vector3(0.1f, 0f, 0.045f), new Vector3(0.075f, 0f, 0.09f), new Vector3(0.01f, 0f, 0.121f), new Vector3(-0.055f, 0.002f, 0.116f), new Vector3(-0.095f, 0.004f, 0.095f),
                new Vector3(-0.13f, 0.005f, 0.114f), new Vector3(-0.195f, 0.007f, 0.11f), new Vector3(-0.235f, 0.006f, 0.089f),
                new Vector3(-0.27f, -0.001f, 0.107f), new Vector3(-0.335f, -0.018f, 0.103f), new Vector3(-0.375f, -0.029f, 0.084f),
                new Vector3(-0.41f, -0.041f, 0.1f), new Vector3(-0.465f, -0.06f, 0.097f), new Vector3(-0.505f, -0.074f, 0.078f));
        });

        /// <summary>패딩 지퍼 (이빨 줄과 손잡이)</summary>
        public static Mesh PufferZip => L.Save("PufferZip", m =>
        {
            var heights = new System.Collections.Generic.List<float>();
            foreach (Vector3 r in Puffer) if (r.x < 0.3f) heights.Add(r.x);
            heights.Add(0.325f);
            FrontBand(m, Puffer, 0f, 0.02f, 0.016f, 0.002f, heights.ToArray());
            m.Bar(new Vector3(0f, 0.41f, -0.187f), new Vector3(0f, 0.33f, -0.184f), 0.02f, 0.012f, Vector3.back);
            m.Box(new Vector3(0f, 0.315f, -0.205f), new Vector3(0.02f, 0.045f, 0.012f));
        });

        // ---- 떡볶이 코트 ----
        public static Mesh DuffleBody => L.Save("DuffleBody", m =>
        {
            m.Loft(Duffle, Sides, Vector3.zero, angleOffsetDeg: Turn);
            FrontBand(m, Duffle, 0f, 0.1f, 0.03f, 0.004f, -0.455f, -0.2f, 0f, 0.2f, 0.3f);
            // 목을 두르는 모자 단과 뒤로 늘어진 모자
            m.Loft(new[] { new Vector3(0.295f, 0.215f, 0.17f), new Vector3(0.325f, 0.245f, 0.205f), new Vector3(0.375f, 0.238f, 0.2f), new Vector3(0.415f, 0.185f, 0.152f) }, Sides, Vector3.zero, capBottom: false, angleOffsetDeg: Turn);
            m.Sphere(new Vector3(0f, 0.29f, 0.17f), new Vector3(0.205f, 0.15f, 0.12f), 10, 6);
            // 뚜껑 달린 큰 주머니
            foreach (float s in new[] { -1f, 1f })
            {
                Patch(m, Duffle, s * 0.17f, -0.24f, new Vector3(0.15f, 0.15f, 0.03f), 0.004f);
                Patch(m, Duffle, s * 0.17f, -0.175f, new Vector3(0.162f, 0.048f, 0.036f), 0.012f);
            }
        });

        /// <summary>떡볶이 단추를 거는 끈</summary>
        public static Mesh DuffleCords => L.Save("DuffleCords", m =>
        {
            foreach (float y in ToggleRows)
            {
                float z = Front(Duffle, 0f, y, 0.026f);
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Bar(new Vector3(0f, y, z), new Vector3(s * 0.095f, y, Front(Duffle, s * 0.095f, y, 0.01f)), 0.014f, 0.012f, Vector3.back);
                    m.Box(new Vector3(s * 0.1f, y, Front(Duffle, s * 0.1f, y, 0.006f)), new Vector3(0.03f, 0.04f, 0.012f));
                }
            }
        });

        /// <summary>떡볶이 단추 (가래떡 모양)</summary>
        public static Mesh DuffleToggles => L.Save("DuffleToggles", m =>
        {
            foreach (float y in ToggleRows)
                m.Append(new LowPolyMesh().Loft(new[] { new Vector3(-0.048f, 0.009f, 0.009f), new Vector3(-0.03f, 0.018f, 0.018f), new Vector3(0.03f, 0.018f, 0.018f), new Vector3(0.048f, 0.009f, 0.009f) }, 7, Vector3.zero),
                    new Vector3(0f, y, Front(Duffle, 0f, y, 0.036f)), new Vector3(0f, 0f, 84f), Vector3.one);
        });

        private static readonly float[] ToggleRows = { 0.18f, 0.03f, -0.12f };

        // ---- 손 ----
        /// <summary>벙어리장갑: 짠 손목 단 + 손 + 엄지 (앞쪽 안). side = 왼손 -1, 오른손 1</summary>
        public static Mesh Mitten(float side) => L.Save(side < 0f ? "CoatMittenL" : "CoatMittenR", m =>
        {
            Limb(m, 9, new Vector3(-0.49f, -0.068f, 0.07f), new Vector3(-0.535f, -0.084f, 0.074f));
            Limb(m, 9, new Vector3(-0.53f, -0.082f, 0.062f), new Vector3(-0.565f, -0.095f, 0.08f), new Vector3(-0.615f, -0.108f, 0.082f), new Vector3(-0.66f, -0.116f, 0.062f), new Vector3(-0.68f, -0.12f, 0.03f));
            m.Sphere(new Vector3(-0.045f * side, -0.58f, -0.168f), new Vector3(0.031f, 0.05f, 0.034f), 8, 5);
        });
    }
}
