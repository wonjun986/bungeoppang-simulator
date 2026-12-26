using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 붕어빵 모양. 머리 +Z, 꼬리 -Z, 등지느러미 +X, 길이 약 0.98 · 폭 약 0.57 · 높이 약 0.19, 가운데 기준. 뒤집어도 같은 무늬.
    /// 외곽선(Outline)과 무늬 선(Lines)은 붕어빵과 틀 홈이 같이 써서, 틀에서 나온 빵처럼 딱 맞음
    /// </summary>
    internal static class LowPolyBread
    {
        // 몸통 단면: (몸 길이 방향 z, 폭 반지름, 두께 반지름)
        private static readonly Vector3[] Body =
        {
            new Vector3(-0.40f, 0f, 0f), new Vector3(-0.37f, 0.025f, 0.026f), new Vector3(-0.30f, 0.06f, 0.038f), new Vector3(-0.25f, 0.09f, 0.05f),
            new Vector3(-0.18f, 0.14f, 0.063f), new Vector3(-0.10f, 0.18f, 0.071f), new Vector3(-0.02f, 0.21f, 0.076f), new Vector3(0.06f, 0.228f, 0.079f),
            new Vector3(0.14f, 0.235f, 0.08f), new Vector3(0.22f, 0.225f, 0.078f), new Vector3(0.29f, 0.2f, 0.073f), new Vector3(0.35f, 0.165f, 0.064f),
            new Vector3(0.40f, 0.12f, 0.052f), new Vector3(0.44f, 0.07f, 0.036f), new Vector3(0.462f, 0.025f, 0.02f), new Vector3(0.468f, 0f, 0f),
        };
        private const float Puff = 2.5f;       // 단면이 네모에 가까운 정도 (2 = 타원). 통통해 보이게
        private const float FinTop = 0.022f;   // 지느러미·꼬리 두께의 절반
        private const float ScaleLift = 0.011f; // 비늘 끝이 들린 높이

        /// <summary>위에서 본 외곽선 (x, z): 몸통 + 지느러미 + 꼬리</summary>
        public static readonly Vector2[] Outline =
        {
            new Vector2(0.02f, 0.466f), new Vector2(-0.02f, 0.466f), new Vector2(-0.07f, 0.44f), new Vector2(-0.12f, 0.4f), new Vector2(-0.165f, 0.35f),
            new Vector2(-0.2f, 0.29f), new Vector2(-0.225f, 0.22f), new Vector2(-0.236f, 0.15f),
            new Vector2(-0.262f, 0.115f), new Vector2(-0.272f, 0.07f), new Vector2(-0.255f, 0.04f), new Vector2(-0.222f, 0.03f), // 배지느러미
            new Vector2(-0.21f, -0.03f),
            new Vector2(-0.238f, -0.085f), new Vector2(-0.242f, -0.125f), new Vector2(-0.216f, -0.152f), new Vector2(-0.158f, -0.158f), // 뒷지느러미
            new Vector2(-0.125f, -0.205f), new Vector2(-0.09f, -0.25f),
            new Vector2(-0.1f, -0.31f), new Vector2(-0.17f, -0.39f), new Vector2(-0.215f, -0.455f), new Vector2(-0.222f, -0.49f), // 꼬리
            new Vector2(-0.19f, -0.5f), new Vector2(-0.12f, -0.483f), new Vector2(-0.055f, -0.45f), new Vector2(0f, -0.425f),
            new Vector2(0.055f, -0.45f), new Vector2(0.12f, -0.483f), new Vector2(0.19f, -0.5f), new Vector2(0.222f, -0.49f),
            new Vector2(0.215f, -0.455f), new Vector2(0.17f, -0.39f), new Vector2(0.1f, -0.31f),
            new Vector2(0.09f, -0.25f), new Vector2(0.125f, -0.205f), new Vector2(0.158f, -0.156f),
            new Vector2(0.235f, -0.137f), new Vector2(0.272f, -0.09f), new Vector2(0.288f, -0.03f), new Vector2(0.286f, 0.03f), new Vector2(0.268f, 0.085f), // 등지느러미
            new Vector2(0.24f, 0.125f), new Vector2(0.225f, 0.22f), new Vector2(0.2f, 0.29f), new Vector2(0.165f, 0.35f), new Vector2(0.12f, 0.4f), new Vector2(0.07f, 0.44f),
        };

        private static Vector3 Section(float z)
        {
            for (int i = 0; i < Body.Length - 1; i++)
                if (z >= Body[i].x && z <= Body[i + 1].x) return Vector3.Lerp(Body[i], Body[i + 1], Mathf.InverseLerp(Body[i].x, Body[i + 1].x, z));
            return Vector3.zero;
        }

        /// <summary>윗면 높이 (몸 가운데 y 0 기준). 몸통 밖이면 지느러미 높이</summary>
        private static float Top(float x, float z)
        {
            Vector3 s = Section(z);
            float k = s.y > 0f ? 1f - Mathf.Pow(Mathf.Abs(x) / s.y, Puff) : 0f;
            return Mathf.Max(FinTop, k > 0f ? s.z * Mathf.Pow(k, 1f / Puff) : 0f);
        }

        /// <summary>붕어빵 하나 (한 가지 색)</summary>
        public static Mesh Fish => L.Save("Fish", m =>
        {
            // 통통한 몸통
            const int around = 12;
            Vector3 P(int s, int k, float sign)
            {
                float a = Mathf.PI * k / around, c = Mathf.Cos(a);
                return new Vector3(Body[s].y * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / Puff), sign * Body[s].z * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 2f / Puff), Body[s].x);
            }
            foreach (float sign in new[] { 1f, -1f })
            {
                for (int s = 0; s < Body.Length - 1; s++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 a = P(s, k, sign), b = P(s, k + 1, sign), c = P(s + 1, k + 1, sign), d = P(s + 1, k, sign);
                    m.Quad(a, b, c, d, (a + b + c + d) * 0.25f - new Vector3(0f, 0f, (Body[s].x + Body[s + 1].x) * 0.5f));
                }
                O.Fill(m, O.Offset(Outline, -0.014f), sign * FinTop, sign > 0f); // 지느러미와 꼬리
                foreach (Vector2 c in Scales) Scale(m, c, sign);
                Lines(m, (x, z) => new Vector3(x, sign * Top(x, z), z), Vector3.up * sign, 0.014f, 0.007f);
            }
            Edge(m, 0f);
        });

        /// <summary>
        /// 더 바삭하게 익은 곳: 테두리, 비늘 끝, 아가미, 지느러미 줄. Fish에 겹쳐 놓고 조금 더 진한 색으로 칠함 (붕어빵·틀 반죽)
        /// </summary>
        public static Mesh Crust => L.Save("FishCrust", m =>
        {
            foreach (float sign in new[] { 1f, -1f })
            {
                Vector3 On(float x, float z) => new Vector3(x, sign * (Top(x, z) + 0.001f), z);
                Lines(m, On, Vector3.up * sign, 0.016f, 0.008f);
                ScaleLines(m, (x, z) => On(x, z) + Vector3.up * sign * (ScaleLift - 0.002f), Vector3.up * sign, 0.012f, 0.005f);
            }
            Edge(m, 0.002f);
        });

        /// <summary>눈 (윗면·아랫면)</summary>
        public static Mesh Eyes => L.Save("FishEyes", m =>
        {
            float y = Top(Eye.x, Eye.y);
            foreach (float sign in new[] { 1f, -1f })
                m.Sphere(new Vector3(Eye.x, sign * y, Eye.y), new Vector3(0.031f, 0.014f, 0.031f), 12, 5);
        });

        private static readonly Vector2 Eye = new Vector2(0.075f, 0.325f);

        // 틀이 맞물린 자리에 생기는 얇은 테두리
        private static void Edge(LowPolyMesh m, float grow)
        {
            List<Vector2> inner = O.Offset(Outline, -0.015f), outer = O.Offset(Outline, 0.01f + grow);
            O.Wall(m, outer, -0.008f - grow, outer, 0.008f + grow);
            O.Wall(m, outer, 0.008f + grow, inner, FinTop + grow);
            var under = new LowPolyMesh();
            O.Wall(under, outer, 0.008f + grow, inner, FinTop + grow);
            m.Append(under, Matrix4x4.Scale(new Vector3(1f, -1f, 1f)));
        }

        // ---- 비늘 ----
        private const float ScaleSize = 0.052f;

        // 비늘 자리: 머리에서 꼬리로 갈수록 줄어들고, 줄마다 반 칸씩 엇갈림
        private static IEnumerable<Vector2> Scales
        {
            get
            {
                const float pitch = 0.1f;
                for (int row = 0; row < 5; row++)
                {
                    float z = 0.095f - row * 0.062f, limit = Section(z - 0.03f).y * 0.86f - 0.03f;
                    for (int i = -2; i <= 2; i++)
                    {
                        float x = (i + (row % 2 == 0 ? 0f : 0.5f)) * pitch;
                        if (Mathf.Abs(x) <= limit) yield return new Vector2(x, z);
                    }
                }
            }
        }

        // 꼬리 쪽 가장자리 (둥근 쪽)
        private static Vector2 ScaleEdge(Vector2 c, float t)
        {
            float a = Mathf.Lerp(-90f, 90f, t) * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * ScaleSize;
        }

        // 기와처럼 꼬리 쪽 끝이 들린 비늘 한 장
        private static void Scale(LowPolyMesh m, Vector2 c, float sign)
        {
            const int n = 6;
            Vector3 up = Vector3.up * sign;
            Vector3 At(Vector2 p, float lift) => new Vector3(p.x, sign * (Top(p.x, p.y) + lift), p.y);
            for (int i = 0; i < n; i++)
            {
                Vector2 e0 = ScaleEdge(c, i / (float)n), e1 = ScaleEdge(c, (i + 1f) / n);
                Vector2 r0 = new Vector2(e0.x, c.y + 0.034f), r1 = new Vector2(e1.x, c.y + 0.034f);
                m.Quad(At(e0, ScaleLift), At(e1, ScaleLift), At(r1, -0.004f), At(r0, -0.004f), up);
                Vector2 away = (e0 + e1) * 0.5f - c;
                m.Quad(At(e0, ScaleLift), At(e1, ScaleLift), At(e1, -0.006f), At(e0, -0.006f), new Vector3(away.x, 0f, away.y));
                if (i == 0) m.Tri(At(e0, ScaleLift), At(r0, -0.004f), At(e0, -0.006f), Vector3.left);
                if (i == n - 1) m.Tri(At(e1, ScaleLift), At(r1, -0.004f), At(e1, -0.006f), Vector3.right);
            }
        }

        /// <summary>비늘 끝을 따라가는 선. on(x, z) = 겉면 위의 점</summary>
        public static void ScaleLines(LowPolyMesh m, System.Func<float, float, Vector3> on, Vector3 up, float width, float height)
        {
            foreach (Vector2 c in Scales)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    Vector2 p = ScaleEdge(c, i / 6f);
                    path.Add(on(p.x, p.y));
                }
                m.Ridge(path, width, height, up);
            }
        }

        // ---- 무늬 선 ----
        /// <summary>아가미, 눈 둘레, 입, 지느러미와 꼬리의 줄. on(x, z) = 겉면 위의 점</summary>
        public static void Lines(LowPolyMesh m, System.Func<float, float, Vector3> on, Vector3 up, float width, float height)
        {
            void Line(float thick, params Vector2[] points)
            {
                var path = new List<Vector3>();
                foreach (Vector2 p in points) path.Add(on(p.x, p.y));
                m.Ridge(path, width * thick, height, up, 0.5f);
            }
            // 아가미: 꼬리 쪽으로 볼록
            var gill = new Vector2[9];
            for (int i = 0; i < gill.Length; i++)
            {
                float x = Mathf.Lerp(-0.18f, 0.18f, i / (gill.Length - 1f));
                gill[i] = new Vector2(x, 0.162f + 1.7f * x * x);
            }
            Line(1.3f, gill);
            // 눈 둘레
            var ring = new List<Vector3>();
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2f * i / 12f;
                ring.Add(on(Eye.x + Mathf.Cos(a) * 0.044f, Eye.y + Mathf.Sin(a) * 0.044f));
            }
            m.Ridge(ring, width * 0.8f, height * 0.8f, up, closed: true);
            // 입: 코끝에서 배 쪽으로 살짝 웃음
            Line(1f, new Vector2(-0.012f, 0.452f), new Vector2(-0.03f, 0.425f), new Vector2(-0.056f, 0.402f), new Vector2(-0.086f, 0.392f));
            // 등지느러미, 배지느러미, 뒷지느러미
            Vector2[] back =
            {
                new Vector2(0.232f, 0.088f), new Vector2(0.255f, 0.074f), new Vector2(0.23f, 0.035f), new Vector2(0.268f, 0.018f),
                new Vector2(0.222f, -0.02f), new Vector2(0.269f, -0.038f), new Vector2(0.207f, -0.072f), new Vector2(0.252f, -0.093f),
            };
            for (int i = 0; i < back.Length; i += 2) Line(0.8f, back[i], Vector2.Lerp(back[i], back[i + 1], 0.5f), back[i + 1]);
            Line(0.8f, new Vector2(-0.236f, 0.112f), new Vector2(-0.246f, 0.098f), new Vector2(-0.255f, 0.082f));
            Line(0.8f, new Vector2(-0.234f, 0.074f), new Vector2(-0.241f, 0.064f), new Vector2(-0.247f, 0.055f));
            Line(0.8f, new Vector2(-0.2f, -0.082f), new Vector2(-0.212f, -0.095f), new Vector2(-0.224f, -0.107f));
            Line(0.8f, new Vector2(-0.18f, -0.112f), new Vector2(-0.194f, -0.124f), new Vector2(-0.206f, -0.135f));
            // 꼬리: 부채꼴
            foreach (float s in new[] { -1f, 1f })
            {
                Line(1f, new Vector2(s * 0.064f, -0.3f), new Vector2(s * 0.115f, -0.375f), new Vector2(s * 0.185f, -0.465f));
                Line(1f, new Vector2(s * 0.036f, -0.325f), new Vector2(s * 0.07f, -0.39f), new Vector2(s * 0.115f, -0.462f));
            }
            Line(1f, new Vector2(0f, -0.335f), new Vector2(0f, -0.37f), new Vector2(0f, -0.405f));
        }
    }
}
