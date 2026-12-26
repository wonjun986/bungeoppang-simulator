using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 손님 외투 메시: 코트, 패딩, 떡볶이 코트의 몸통과 소매, 장갑. 조수 옷(LowPolyHelper)도 여기 도구를 같이 씀.
    /// 몸통은 손님 가운데 기준(발 y -1, 앞이 -Z), 소매·장갑은 어깨 기준(아래로 늘어지고 팔꿈치가 살짝 앞으로 굽음).
    /// 몸에 붙는 것(조끼, 앞치마, 단추, 주머니)은 At·Front로 코트 겉면을 따라감
    /// </summary>
    internal static class LowPolyCoats
    {
        /// <summary>어깨 자리 (코트). 패딩은 몸이 두꺼워서 조금 더 바깥</summary>
        public const float ShoulderX = 0.28f, PufferShoulderX = 0.315f, ShoulderY = 0.243f;

        private const int Sides = 16;
        private const float Turn = 11.25f; // 앞면이 평평하게 오도록 돌림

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

        public static Vector3 At(Vector3[] profile, float y, float grow)
        {
            int i = 0;
            while (i < profile.Length - 2 && profile[i + 1].x < y) i++;
            Vector3 v = Vector3.LerpUnclamped(profile[i], profile[i + 1], Mathf.Clamp01(Mathf.InverseLerp(profile[i].x, profile[i + 1].x, y)));
            return new Vector3(y, v.y + grow, v.z + grow);
        }

        /// <summary>코트 앞면의 z (각진 면 그대로)</summary>
        public static float Front(float x, float y, float grow = 0f) => Front(Coat, x, y, grow);

        public static float Front(Vector3[] profile, float x, float y, float grow)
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
        public static void Layer(LowPolyMesh m, float grow, params float[] heights) => Layer(m, Coat, grow, heights);

        public static void Layer(LowPolyMesh m, Vector3[] profile, float grow, params float[] heights)
        {
            var rows = new Vector3[heights.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = At(profile, heights[i], grow);
            Rings(m, false, false, rows);
        }

        /// <summary>몸통과 같은 각으로 두른 통 (깃, 옷단). rows = (높이, 가로 반지름, 앞뒤 반지름)</summary>
        public static void Rings(LowPolyMesh m, bool capBottom, bool capTop, params Vector3[] rows) => m.Loft(rows, Sides, Vector3.zero, capBottom, capTop, Turn);

        /// <summary>몸통. wave(줄, 칸) = 겉면이 들쭉날쭉한 비율. 앞쪽 ±40도는 단추·주머니가 붙어서 매끈함</summary>
        public static void Body(LowPolyMesh m, Vector3[] profile, System.Func<int, int, float> wave)
        {
            Vector3 P(int r, int k)
            {
                k %= Sides;
                float a = Turn + 360f * k / Sides, s = Mathf.Abs(Mathf.DeltaAngle(a, 270f)) < 40f ? 1f : 1f + wave(r, k);
                return new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * profile[r].y * s, profile[r].x, Mathf.Sin(a * Mathf.Deg2Rad) * profile[r].z * s);
            }
            int last = profile.Length - 1;
            for (int k = 0; k < Sides; k++)
            {
                for (int r = 0; r < last; r++)
                {
                    Vector3 a = P(r, k), b = P(r, k + 1), c = P(r + 1, k + 1), d = P(r + 1, k), mid = (a + b + c + d) * 0.25f;
                    m.Quad(a, b, c, d, new Vector3(mid.x, 0f, mid.z) * 10f + Vector3.up * (profile[r].y - profile[r + 1].y));
                }
                m.Tri(new Vector3(0f, profile[0].x, 0f), P(0, k), P(0, k + 1), Vector3.down);
                m.Tri(new Vector3(0f, profile[last].x, 0f), P(last, k), P(last, k + 1), Vector3.up);
            }
        }

        // 밑단으로 갈수록 깊어지는 주름
        private static System.Func<int, int, float> Folds(Vector3[] profile, float depth) => (r, k) => (k % 2 == 0 ? depth : -depth) * Mathf.InverseLerp(-0.05f, -0.46f, profile[r].x);

        /// <summary>코트 앞을 따라 내려오는 띠 (앞섶, 조끼 가장자리)</summary>
        public static void FrontBand(LowPolyMesh m, float x, float width, float thickness, float grow, params float[] heights) => FrontBand(m, Coat, x, width, thickness, grow, heights);

        public static void FrontBand(LowPolyMesh m, Vector3[] profile, float x, float width, float thickness, float grow, params float[] heights)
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

        /// <summary>옷 겉면을 따라 휘는 납작한 조각 (주머니, 이름표)</summary>
        public static void Patch(LowPolyMesh m, float x, float y, Vector3 size, float grow) => Patch(m, Coat, x, y, size, grow);

        private static void Patch(LowPolyMesh m, Vector3[] profile, float x, float y, Vector3 size, float grow)
        {
            S.Sheet(m, 6, 2, size.z * 0.5f + grow + 0.004f, (i, j) =>
            {
                float px = x + (i / 6f - 0.5f) * size.x, py = y + (0.5f - j / 2f) * size.y;
                return new Vector3(px, py, Front(profile, px, py, grow + size.z * 0.5f));
            });
        }

        /// <summary>휘어진 팔: 점마다 (자리 y·z, 반지름). 고리가 팔 방향에 수직</summary>
        public static void Limb(LowPolyMesh m, int sides, params Vector3[] path)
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
        public static Mesh CoatBody => L.Save("CoatBody", m => Body(m, Coat, Folds(Coat, 0.03f)));

        /// <summary>코트 깃: 목을 감싸고 어깨 위로 접힘. 셔츠를 받쳐 입으면 끔</summary>
        public static Mesh CoatCollar => L.Save("CoatCollar", m =>
        {
            Rings(m, false, true, new Vector3(0.33f, 0.2f, 0.165f), new Vector3(0.38f, 0.165f, 0.14f), new Vector3(0.425f, 0.142f, 0.122f), new Vector3(0.41f, 0.12f, 0.105f));
            var rows = new[] { new Vector3(0.422f, 0.143f, 0.123f), new Vector3(0.43f, 0.158f, 0.138f), new Vector3(0.39f, 0.198f, 0.174f), new Vector3(0.335f, 0.247f, 0.205f) };
            S.Sheet(m, 18, 3, 0.014f, (i, j) =>
            {
                float a = Mathf.Lerp(9f, 351f, i / 18f), point = Mathf.Max(0f, 1f - Mathf.Min(a, 360f - a) / 45f) * j / 3f; // 앞쪽 끝이 뾰족하게 내려옴
                return new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * rows[j].y, rows[j].x - 0.05f * point, -Mathf.Cos(a * Mathf.Deg2Rad) * (rows[j].z + 0.012f * point));
            });
        });

        /// <summary>앞섶 (겹친 단). 셔츠나 조끼를 입으면 끔</summary>
        public static Mesh CoatPlacket => L.Save("CoatPlacket", m => FrontBand(m, 0f, 0.085f, 0.03f, 0.004f, -0.455f, -0.2f, -0.02f, 0.12f, 0.22f, 0.3f, 0.345f));

        /// <summary>뚜껑 달린 주머니와 뒤 허리띠</summary>
        public static Mesh CoatPockets => L.Save("CoatPockets", m =>
        {
            foreach (float s in new[] { -1f, 1f }) Patch(m, Coat, s * 0.17f, -0.17f, new Vector3(0.125f, 0.052f, 0.03f), 0.007f);
            S.Sheet(m, 8, 1, 0.018f, (i, j) => BackAt(Mathf.Lerp(0.16f, -0.16f, i / 8f), 0.03f - 0.055f * j, 0.016f));
        });

        // 등 겉면의 점 (앞뒤가 대칭)
        private static Vector3 BackAt(float x, float y, float grow) => new Vector3(x, y, -Front(x, y, grow));

        /// <summary>단추 (앞섶 셋, 뒤 허리띠 둘)</summary>
        public static Mesh CoatButtons => L.Save("CoatButtons", m =>
        {
            foreach (float y in new[] { 0.17f, 0.02f, -0.13f }) m.Sphere(new Vector3(0f, y, Front(0f, y, 0.021f)), new Vector3(0.026f, 0.026f, 0.012f), 10, 4);
            foreach (float x in new[] { -0.125f, 0.125f }) m.Sphere(BackAt(x, 0.003f, 0.019f), new Vector3(0.019f, 0.019f, 0.012f), 8, 4); // 뒤 허리띠
        });

        /// <summary>코트 소매: 둥근 어깨, 살짝 굽은 팔꿈치, 접은 소매 끝</summary>
        public static Mesh CoatSleeve => L.Save("CoatSleeve", m =>
        {
            Limb(m, 11, new Vector3(0.09f, 0f, 0.036f), new Vector3(0.068f, 0f, 0.078f), new Vector3(0.01f, 0f, 0.106f), new Vector3(-0.09f, 0.003f, 0.1f),
                new Vector3(-0.2f, 0.006f, 0.089f), new Vector3(-0.245f, 0.004f, 0.092f), new Vector3(-0.29f, -0.004f, 0.084f), new Vector3(-0.38f, -0.03f, 0.083f), new Vector3(-0.49f, -0.068f, 0.087f));
            Limb(m, 11, new Vector3(-0.435f, -0.049f, 0.094f), new Vector3(-0.443f, -0.051f, 0.1f), new Vector3(-0.505f, -0.074f, 0.104f), new Vector3(-0.512f, -0.077f, 0.096f));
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
            Body(m, Puffer, (r, k) => r == 0 || (r - 1) % 3 == 2 ? 0f : (k + (r - 1) / 3) % 2 == 0 ? 0.012f : -0.012f); // 솜이 뭉친 결
            // 세운 깃 (턱 밑까지 두툼하게)
            Rings(m, false, true, new Vector3(0.32f, 0.18f, 0.15f), new Vector3(0.345f, 0.212f, 0.186f), new Vector3(0.395f, 0.214f, 0.19f), new Vector3(0.43f, 0.18f, 0.155f), new Vector3(0.42f, 0.14f, 0.12f));
            // 뒤로 접힌 모자
            const int n = 14;
            var path = new Vector3[n + 1];
            var radii = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, a = Mathf.Lerp(82f, 278f, t) * Mathf.Deg2Rad, back = Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)); // Sin(π)가 아주 작은 음수라 Pow가 깨짐
                path[i] = new Vector3(Mathf.Sin(a) * 0.205f, 0.36f - 0.01f * back, -Mathf.Cos(a) * (0.17f + 0.03f * back));
                radii[i] = (0.018f + 0.052f * Mathf.Pow(back, 0.7f)) * (i % 2 == 0 ? 1f : 0.9f);
            }
            S.Tube(m, path, radii, 9, Vector3.up, capStart: true);
        });

        public static Mesh PufferSleeve => L.Save("PufferSleeve", m =>
        {
            Limb(m, 9, new Vector3(0.1f, 0f, 0.045f), new Vector3(0.075f, 0f, 0.09f), new Vector3(0.01f, 0f, 0.121f), new Vector3(-0.055f, 0.002f, 0.116f), new Vector3(-0.095f, 0.004f, 0.095f),
                new Vector3(-0.13f, 0.005f, 0.114f), new Vector3(-0.195f, 0.007f, 0.11f), new Vector3(-0.235f, 0.006f, 0.089f),
                new Vector3(-0.27f, -0.001f, 0.107f), new Vector3(-0.335f, -0.018f, 0.103f), new Vector3(-0.375f, -0.029f, 0.084f),
                new Vector3(-0.41f, -0.041f, 0.1f), new Vector3(-0.465f, -0.06f, 0.097f), new Vector3(-0.505f, -0.074f, 0.078f));
        });

        /// <summary>패딩 지퍼 (밑단부터 깃까지 한 줄, 손잡이)와 비스듬한 주머니</summary>
        public static Mesh PufferZip => L.Save("PufferZip", m =>
        {
            var line = new System.Collections.Generic.List<Vector3>();
            foreach (Vector3 r in Puffer) if (r.x < 0.33f) line.Add(new Vector3(0f, r.x, Front(Puffer, 0f, r.x, 0.008f)));
            foreach (Vector2 p in new[] { new Vector2(0.345f, -0.19f), new Vector2(0.395f, -0.194f), new Vector2(0.424f, -0.166f) }) line.Add(new Vector3(0f, p.x, p.y));
            S.Ribbon(m, line, System.Array.ConvertAll(line.ToArray(), _ => Vector3.back), 0.022f, 0.014f);
            m.Box(new Vector3(0f, 0.372f, -0.202f), new Vector3(0.016f, 0.05f, 0.012f));
            foreach (float s in new[] { -1f, 1f })
            {
                var pocket = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    float x = s * Mathf.Lerp(0.2f, 0.145f, i / 3f), y = Mathf.Lerp(-0.07f, -0.23f, i / 3f);
                    pocket[i] = new Vector3(x, y, Front(Puffer, x, y, 0.006f));
                }
                S.Ribbon(m, pocket, System.Array.ConvertAll(pocket, _ => new Vector3(s * 0.45f, 0f, -1f)), 0.015f, 0.012f);
            }
        });

        // ---- 떡볶이 코트 ----
        public static Mesh DuffleBody => L.Save("DuffleBody", m =>
        {
            Body(m, Duffle, Folds(Duffle, 0.03f));
            Layer(m, Duffle, 0.01f, 0.17f, 0.2f, 0.3f, 0.335f); // 어깨에 덧댄 천
            FrontBand(m, Duffle, 0f, 0.1f, 0.03f, 0.004f, -0.455f, -0.2f, 0f, 0.2f, 0.3f);
            // 목을 두르는 모자 단과 뒤로 늘어진 모자
            Rings(m, false, true, new Vector3(0.295f, 0.215f, 0.17f), new Vector3(0.325f, 0.242f, 0.203f), new Vector3(0.375f, 0.234f, 0.197f), new Vector3(0.415f, 0.183f, 0.15f));
            new LowPolySkin(12, new LowPolySkin.Ring(0.13f, 0.05f, 0.03f, 0.235f), new LowPolySkin.Ring(0.17f, 0.13f, 0.062f, 0.228f), new LowPolySkin.Ring(0.25f, 0.2f, 0.095f, 0.2f), new LowPolySkin.Ring(0.34f, 0.222f, 0.112f, 0.165f),
                new LowPolySkin.Ring(0.4f, 0.215f, 0.1f, 0.15f), new LowPolySkin.Ring(0.43f, 0.18f, 0.07f, 0.145f), new LowPolySkin.Ring(0.415f, 0.14f, 0.045f, 0.14f)).Build(m);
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
            // 골지 손목 단
            Limb(m, 12, new Vector3(-0.485f, -0.066f, 0.068f), new Vector3(-0.496f, -0.07f, 0.077f), new Vector3(-0.505f, -0.073f, 0.071f), new Vector3(-0.516f, -0.077f, 0.078f), new Vector3(-0.525f, -0.08f, 0.071f), new Vector3(-0.536f, -0.084f, 0.077f), new Vector3(-0.545f, -0.087f, 0.066f));
            Limb(m, 12, new Vector3(-0.535f, -0.083f, 0.062f), new Vector3(-0.565f, -0.095f, 0.079f), new Vector3(-0.605f, -0.106f, 0.084f), new Vector3(-0.64f, -0.113f, 0.075f), new Vector3(-0.667f, -0.118f, 0.055f), new Vector3(-0.68f, -0.12f, 0.028f));
            m.Sphere(new Vector3(-0.045f * side, -0.58f, -0.168f), new Vector3(0.031f, 0.05f, 0.034f), 8, 5);
        });
    }
}
