using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using R = BungeoppangSim.Core.EditorTools.LowPolySkin.Ring;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 고양이 로우폴리 메시 (바닥 y 0, 앞(얼굴)이 -Z): 앉은 자세, 걷는 자세, 웅크리고 자는 자세. 머리는 셋이 같이 씀.
    /// 털(CatFur)과 무늬(CatMark)는 색을 바꿔 칠하므로 메시가 따로임. CatBuilder가 사용
    /// </summary>
    internal static class LowPolyCat
    {
        public static readonly Color White = new Color(0.97f, 0.95f, 0.9f);
        public static readonly Color Pink = new Color(0.95f, 0.6f, 0.6f);
        public static readonly Color CollarRed = new Color(0.85f, 0.2f, 0.2f);
        public static readonly Color Eye = new Color(0.78f, 0.86f, 0.38f);

        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 A(float angle, float y) => new Vector2(angle, y);

        // ---- 머리 (목 기준) ----
        private static readonly LowPolySkin Skull = new LowPolySkin(16,
            new R(-0.05f, 0.06f, 0.05f, -0.01f), new R(-0.026f, 0.118f, 0.098f, -0.012f), new R(0.01f, 0.158f, 0.128f, -0.01f), new R(0.05f, 0.174f, 0.142f, -0.006f),
            new R(0.1f, 0.168f, 0.142f, -0.002f), new R(0.145f, 0.145f, 0.126f, 0.004f), new R(0.18f, 0.105f, 0.092f, 0.008f), new R(0.2f, 0.055f, 0.048f, 0.01f));

        private static LowPolySkin Ear(float s) => new LowPolySkin(8,
            new R(0.09f, 0.068f, 0.05f, 0.012f, s * 0.094f), new R(0.17f, 0.049f, 0.034f, 0.01f, s * 0.106f), new R(0.24f, 0.022f, 0.016f, 0.007f, s * 0.122f),
            new R(0.268f, 0.009f, 0.008f, 0.006f, s * 0.13f), new R(0.274f, 0.003f, 0.003f, 0.006f, s * 0.131f));

        /// <summary>머리·귀</summary>
        public static Mesh Head => L.Save("CatHead", m =>
        {
            Skull.Build(m);
            foreach (float s in Sides) Ear(s).Build(m);
        });

        /// <summary>주둥이·턱</summary>
        public static Mesh HeadWhite => L.Save("CatHeadWhite", m =>
        {
            foreach (float s in Sides) m.Sphere(V(s * 0.029f, 0.022f, -0.134f), V(0.04f, 0.031f, 0.033f), 10, 6);
            m.Sphere(V(0f, -0.006f, -0.126f), V(0.03f, 0.021f, 0.027f), 8, 5);
        });

        /// <summary>코·귀 안쪽</summary>
        public static Mesh PinkParts => L.Save("CatPink", m =>
        {
            // 코: 아래로 뾰족한 세모
            Vector3 l = V(-0.017f, 0.055f, -0.156f), r = V(0.017f, 0.055f, -0.156f), low = V(0f, 0.035f, -0.163f), tip = V(0f, 0.05f, -0.175f), top = V(0f, 0.06f, -0.154f);
            m.Tri(l, tip, low, V(-0.3f, -0.2f, -1f));
            m.Tri(r, tip, low, V(0.3f, -0.2f, -1f));
            m.Tri(l, top, tip, V(-0.2f, 1f, -1f));
            m.Tri(r, top, tip, V(0.2f, 1f, -1f));
            foreach (float s in Sides) Ear(s).Patch(m, s * 6f, 0.15f, 0.244f, v => Mathf.Lerp(52f, 40f, v), 0.003f, columns: 4, rows: 4);
        });

        private const float EyeAngle = 27f, EyeY = 0.082f;

        /// <summary>눈동자 둘레·입·수염</summary>
        public static Mesh DarkParts => L.Save("CatDark", m =>
        {
            foreach (float s in Sides)
            {
                Skull.Spot(m, s * EyeAngle, EyeY, new Vector2(0.036f, 0.04f), 0.003f, points: 14);
                Skull.Spot(m, s * EyeAngle, EyeY, new Vector2(0.019f, 0.03f), 0.008f, new Vector2(s * -0.003f, 0f));
            }
            MouthAndWhiskers(m);
        });

        /// <summary>눈 색 (어두운 데서도 보이게 살짝 빛남)</summary>
        public static Mesh EyeColor => L.Save("CatEyeColor", m =>
        {
            foreach (float s in Sides) Skull.Spot(m, s * EyeAngle, EyeY, new Vector2(0.0305f, 0.0345f), 0.0055f, points: 14);
        });

        /// <summary>눈에 비친 빛</summary>
        public static Mesh EyeShine => L.Save("CatEyeShine", m =>
        {
            foreach (float s in Sides)
            {
                Skull.Spot(m, s * EyeAngle, EyeY, Vector2.one * 0.009f, 0.0105f, new Vector2(-0.009f, 0.014f), 8);
                Skull.Spot(m, s * EyeAngle, EyeY, Vector2.one * 0.0045f, 0.0105f, new Vector2(0.008f, -0.015f), 6);
            }
        });

        /// <summary>감은 눈·입·수염</summary>
        public static Mesh SleepFace => L.Save("CatSleepFace", m =>
        {
            foreach (float s in Sides)
                Skull.Stripe(m, 0.011f, 0.004f, 0.5f, A(s * 14f, 0.086f), A(s * 20f, 0.073f), A(s * 27f, 0.069f), A(s * 34f, 0.074f), A(s * 40f, 0.088f));
            MouthAndWhiskers(m);
        });

        private static void MouthAndWhiskers(LowPolyMesh m)
        {
            foreach (float s in Sides)
            {
                S.Tube(m, new[] { V(0f, 0.036f, -0.165f), V(s * 0.003f, 0.014f, -0.166f), V(s * 0.014f, 0.004f, -0.167f), V(s * 0.028f, 0.006f, -0.166f), V(s * 0.036f, 0.014f, -0.163f) }, 0.0022f, 4);
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.032f - i * 0.011f;
                    S.Tube(m, new[] { V(s * 0.052f, y, -0.156f), V(s * 0.115f, y + 0.012f - i * 0.009f, -0.158f), V(s * 0.178f, y + 0.012f - i * 0.02f, -0.142f) }, new[] { 0.0026f, 0.0019f, 0.0006f }, 3);
                }
            }
        }

        /// <summary>이마의 M자 줄무늬와 볼 줄무늬</summary>
        public static Mesh Stripes => L.Save("CatStripes", m =>
        {
            Skull.Stripe(m, 0.024f, 0.004f, 0.25f, A(0f, 0.124f), A(0f, 0.19f));
            foreach (float s in Sides)
            {
                Skull.Stripe(m, 0.022f, 0.004f, 0.25f, A(s * 13f, 0.138f), A(s * 22f, 0.168f), A(s * 30f, 0.194f));
                Skull.Stripe(m, 0.019f, 0.004f, 0.2f, A(s * 60f, 0.074f), A(s * 85f, 0.083f), A(s * 108f, 0.08f));
                Skull.Stripe(m, 0.017f, 0.004f, 0.2f, A(s * 64f, 0.034f), A(s * 86f, 0.038f), A(s * 106f, 0.034f));
                Skull.Stripe(m, 0.022f, 0.004f, 0.25f, A(s * 160f, 0.05f), A(s * 164f, 0.17f)); // 뒤통수
            }
        });

        // ---- 앉은 자세 ----
        private static readonly LowPolySkin Torso = new LowPolySkin(14,
            new R(0f, 0.13f, 0.135f, 0.05f), new R(0.03f, 0.172f, 0.178f, 0.05f), new R(0.09f, 0.187f, 0.194f, 0.05f), new R(0.16f, 0.172f, 0.18f, 0.038f),
            new R(0.23f, 0.147f, 0.153f, 0.015f), new R(0.3f, 0.122f, 0.127f, -0.01f), new R(0.36f, 0.102f, 0.104f, -0.03f), new R(0.42f, 0.085f, 0.085f, -0.04f));

        private static LowPolySkin Haunch(float s) => new LowPolySkin(10, Matrix4x4.TRS(V(s * 0.125f, 0.105f, -0.005f), Quaternion.Euler(-24f, 0f, s * 8f), Vector3.one),
            new R(-0.1f, 0.03f, 0.05f), new R(-0.07f, 0.058f, 0.098f), new R(0f, 0.077f, 0.128f), new R(0.06f, 0.06f, 0.1f), new R(0.095f, 0.025f, 0.045f));

        /// <summary>몸통·허벅지·앞다리</summary>
        public static Mesh Body => L.Save("CatBody", m =>
        {
            Torso.Build(m);
            foreach (float s in Sides)
            {
                Haunch(s).Build(m);
                S.Tube(m, new[] { V(s * 0.062f, 0.29f, -0.085f), V(s * 0.066f, 0.17f, -0.13f), V(s * 0.06f, 0.07f, -0.15f) }, new[] { 0.05f, 0.042f, 0.034f }, 8);
            }
        });

        /// <summary>가슴 털·흰 양말</summary>
        public static Mesh BodyWhite => L.Save("CatBodyWhite", m =>
        {
            float[] half = { 6f, 24f, 36f, 44f, 50f, 54f, 52f, 46f };
            Torso.Patch(m, 0f, 0.12f, 0.37f, v => half[Mathf.RoundToInt(v * 7f)], 0.003f, 0.02f);
            foreach (float s in Sides)
            {
                S.Tube(m, new[] { V(s * 0.06f, 0.092f, -0.147f), V(s * 0.059f, 0.03f, -0.155f) }, new[] { 0.0385f, 0.037f }, 8, capStart: true);
                Paw(m, V(s * 0.059f, 0f, -0.172f), 1f);
                Paw(m, V(s * 0.15f, 0f, -0.135f), 1f);
            }
        });

        // 발 (바닥 y 0): 발가락 세 개
        private static void Paw(LowPolyMesh m, Vector3 at, float size)
        {
            m.Sphere(at + V(0f, 0.024f, 0f) * size, V(0.044f, 0.028f, 0.052f) * size, 9, 5);
            for (int i = -1; i <= 1; i++) m.Sphere(at + V(i * 0.025f, 0.017f, -0.042f + Mathf.Abs(i) * 0.007f) * size, V(0.0165f, 0.017f, 0.02f) * size, 6, 4);
        }

        /// <summary>등·옆구리·허벅지 줄무늬</summary>
        public static Mesh BodyStripes => L.Save("CatBodyStripes", m =>
        {
            Torso.Stripe(m, 0.04f, 0.004f, 0.3f, A(180f, 0.07f), A(180f, 0.36f));
            foreach (float s in Sides)
            {
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.345f - i * 0.058f;
                    Torso.Stripe(m, 0.026f, 0.004f, 0.15f, A(s * 168f, y), A(s * 135f, y - 0.008f), A(s * (102f - i * 3f), y - 0.03f));
                }
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.05f - i * 0.042f;
                    Haunch(s).Stripe(m, 0.02f, 0.004f, 0.15f, A(s * 132f, y + 0.008f), A(s * 95f, y), A(s * 55f, y + 0.01f));
                }
            }
        });

        /// <summary>목걸이 띠</summary>
        public static Mesh Collar => L.Save("CatCollar", m => Band(m, V(0f, 0.362f, -0.032f), 0.114f, new Vector3(-7f, 0f, 0f)));

        private static void Band(LowPolyMesh m, Vector3 at, float radius, Vector3 euler) => m.Append(new LowPolyMesh().Lathe(new[]
        {
            new Vector2(radius - 0.012f, -0.013f), new Vector2(radius + 0.006f, -0.011f), new Vector2(radius + 0.01f, 0f), new Vector2(radius + 0.006f, 0.011f), new Vector2(radius - 0.012f, 0.013f)
        }, 16), at, euler, Vector3.one);

        /// <summary>방울 (가운데 기준)</summary>
        public static Mesh Bell => L.Save("CatBell", m =>
        {
            m.Lathe(new[] { new Vector2(0f, -0.025f), new Vector2(0.015f, -0.021f), new Vector2(0.024f, -0.008f), new Vector2(0.027f, -0.002f), new Vector2(0.027f, 0.003f), new Vector2(0.023f, 0.012f), new Vector2(0.012f, 0.021f), new Vector2(0f, 0.023f) }, 10);
            S.Tube(m, new[] { V(-0.007f, 0.02f, 0f), V(-0.006f, 0.031f, 0f), V(0.006f, 0.031f, 0f), V(0.007f, 0.02f, 0f) }, 0.003f, 4);
        });

        public static Mesh BellSlit => L.Save("CatBellSlit", m =>
        {
            m.Box(V(0f, -0.013f, -0.0185f), V(0.005f, 0.018f, 0.012f));
            m.Sphere(V(0f, -0.003f, -0.025f), V(0.005f, 0.005f, 0.004f), 6, 4);
        });

        // ---- 꼬리 (뿌리 기준). 끝과 고리 무늬는 CatMark ----
        private static readonly Vector3[] SitTail =
        {
            V(-0.05f, -0.01f, -0.05f), V(0.05f, -0.022f, 0.03f), V(0.15f, -0.018f, 0.05f), V(0.24f, 0.03f, 0.035f), V(0.282f, 0.12f, 0.015f), V(0.268f, 0.215f, 0f), V(0.21f, 0.272f, -0.01f), V(0.152f, 0.262f, -0.016f)
        };
        private static readonly Vector3[] UpTail =
        {
            V(0f, -0.03f, -0.05f), V(0f, 0.02f, 0.03f), V(0f, 0.12f, 0.075f), V(0.004f, 0.23f, 0.08f), V(0.02f, 0.325f, 0.075f), V(0.07f, 0.375f, 0.075f), V(0.118f, 0.352f, 0.075f)
        };
        private static readonly Vector3[] CurledTail =
        {
            V(0.16f, 0.05f, 0.12f), V(0.262f, 0.038f, 0.06f), V(0.292f, 0.036f, -0.05f), V(0.235f, 0.035f, -0.15f), V(0.13f, 0.034f, -0.205f), V(0.02f, 0.033f, -0.222f), V(-0.06f, 0.033f, -0.214f)
        };

        public static Mesh Tail => L.Save("CatTail", m => TailFur(m, SitTail, Vector3.forward));
        public static Mesh TailTip => L.Save("CatTailTip", m => TailMarks(m, SitTail, Vector3.forward));
        public static Mesh TailUp => L.Save("CatTailUp", m => TailFur(m, UpTail, Vector3.forward));
        public static Mesh TailUpTip => L.Save("CatTailUpTip", m => TailMarks(m, UpTail, Vector3.forward));

        private const int TailSteps = 5;

        private static float TailRadius(float t) => Mathf.Lerp(0.034f, 0.029f, t) * Mathf.Sqrt(Mathf.Clamp01((1f - t) * 9f + 0.12f));

        // 길의 from~to(0~1) 구간만
        private static void TailPart(LowPolyMesh m, Vector3[] points, float from, float to, float grow, Vector3 reference, bool capStart)
        {
            List<Vector3> path = S.Smooth(points, TailSteps);
            int a = Mathf.RoundToInt(from * (path.Count - 1)), b = Mathf.RoundToInt(to * (path.Count - 1));
            var radii = new List<float>();
            for (int i = a; i <= b; i++) radii.Add(TailRadius(i / (path.Count - 1f)) + grow);
            S.Tube(m, path.GetRange(a, b - a + 1), radii, 8, reference, capStart);
        }

        private static void TailFur(LowPolyMesh m, Vector3[] points, Vector3 reference) => TailPart(m, points, 0f, 0.8f, 0f, reference, false);

        private static void TailMarks(LowPolyMesh m, Vector3[] points, Vector3 reference)
        {
            TailPart(m, points, 0.78f, 1f, 0.0015f, reference, true);
            foreach (float t in new[] { 0.3f, 0.46f, 0.62f }) TailPart(m, points, t, t + 0.06f, 0.0025f, reference, true);
        }

        // ---- 웅크리고 자는 자세 (머리는 왼쪽 앞, 꼬리는 앞으로 감음) ----
        private static readonly LowPolySkin Loaf = new LowPolySkin(16,
            new R(0f, 0.2f, 0.15f, 0.03f, 0.03f), new R(0.022f, 0.232f, 0.178f, 0.03f, 0.03f), new R(0.07f, 0.245f, 0.19f, 0.03f, 0.03f), new R(0.12f, 0.23f, 0.176f, 0.03f, 0.03f),
            new R(0.163f, 0.186f, 0.142f, 0.03f, 0.035f), new R(0.194f, 0.125f, 0.095f, 0.03f, 0.04f), new R(0.208f, 0.055f, 0.045f, 0.03f, 0.04f));

        private static readonly LowPolySkin CurledHaunch = new LowPolySkin(10, Matrix4x4.TRS(V(0.15f, 0.075f, -0.05f), Quaternion.Euler(0f, -20f, 0f), Vector3.one),
            new R(-0.07f, 0.06f, 0.06f), new R(-0.03f, 0.108f, 0.1f), new R(0.02f, 0.112f, 0.106f), new R(0.065f, 0.082f, 0.076f), new R(0.09f, 0.032f, 0.03f));

        public static Mesh CurledBody => L.Save("CatCurledBody", m =>
        {
            Loaf.Build(m);
            CurledHaunch.Build(m);
            TailFur(m, CurledTail, Vector3.up);
        });

        /// <summary>웅크린 몸의 무늬: 꼬리 끝, 등 줄무늬</summary>
        public static Mesh CurledMarks => L.Save("CatCurledTailTip", m =>
        {
            TailMarks(m, CurledTail, Vector3.up);
            for (int i = 0; i < 8; i++)
            {
                float a = 8f + i * 32f; // 옆구리에서 등으로 (머리 쪽만 빼고 한 바퀴)
                Loaf.Stripe(m, 0.028f, 0.004f, 0.15f, A(a, i < 3 ? 0.105f : 0.06f), A(a, 0.15f), A(a, 0.196f));
            }
            for (int i = 0; i < 3; i++) CurledHaunch.Stripe(m, 0.022f, 0.004f, 0.15f, A(28f + i * 30f, -0.01f), A(32f + i * 30f, 0.068f));
        });

        /// <summary>턱 밑으로 나온 앞발</summary>
        public static Mesh CurledPaws => L.Save("CatCurledPaws", m =>
        {
            Paw(m, V(-0.235f, 0f, -0.235f), 0.95f);
            Paw(m, V(-0.13f, 0f, -0.25f), 0.95f);
        });

        /// <summary>자는 고양이 목걸이 (머리와 몸 사이)</summary>
        public static Mesh CurledCollar => L.Save("CatCurledCollar", m => Band(m, V(-0.098f, 0.1f, -0.045f), 0.118f, new Vector3(-52f, 38f, 30f)));

        // ---- 걷는 자세 (고리를 눕혀서 앞이 -Z) ----
        public const float HipHeight = 0.2f;

        private static readonly LowPolySkin Walker = new LowPolySkin(12,
            new Matrix4x4(new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, -1f, 0f, 0f), new Vector4(0f, 0.245f, 0f, 1f)),
            new R(-0.205f, 0.04f, 0.045f), new R(-0.18f, 0.082f, 0.09f), new R(-0.1f, 0.108f, 0.114f), new R(0f, 0.102f, 0.107f, 0.004f), new R(0.1f, 0.103f, 0.113f, -0.004f),
            new R(0.165f, 0.086f, 0.1f, -0.018f), new R(0.205f, 0.05f, 0.06f, -0.03f));

        public static Mesh WalkBody => L.Save("CatWalkBody", m =>
        {
            Walker.Build(m);
            S.Tube(m, new[] { V(0f, 0.25f, -0.12f), V(0f, 0.31f, -0.185f) }, new[] { 0.1f, 0.085f }, 10); // 목
        });

        public static Mesh WalkWhite => L.Save("CatWalkWhite", m => Walker.Patch(m, 180f, 0.02f, 0.19f, v => Mathf.Lerp(20f, 55f, v), 0.003f, 0.006f));

        public static Mesh WalkStripes => L.Save("CatWalkStripes", m =>
        {
            Walker.Stripe(m, 0.035f, 0.004f, 0.3f, A(0f, -0.185f), A(0f, 0.12f));
            foreach (float s in Sides)
            for (int i = 0; i < 5; i++)
            {
                float f = -0.155f + i * 0.058f;
                Walker.Stripe(m, 0.026f, 0.004f, 0.15f, A(s * 12f, f), A(s * 45f, f - 0.006f), A(s * 88f, f + 0.012f));
            }
        });

        /// <summary>다리 (엉덩이·어깨 관절 기준, 발은 아래). hind = 뒷다리</summary>
        public static Mesh Leg(bool hind) => L.Save(hind ? "CatLegHind" : "CatLegFront", m =>
        {
            if (hind) S.Tube(m, new[] { V(0f, 0.05f, -0.01f), V(0f, -0.02f, -0.012f), V(0f, -0.095f, 0.022f), V(0f, -0.15f, 0.012f) }, new[] { 0.052f, 0.06f, 0.034f, 0.031f }, 8, capStart: true);
            else S.Tube(m, new[] { V(0f, 0.05f, 0f), V(0f, -0.02f, 0f), V(0f, -0.15f, 0f) }, new[] { 0.045f, 0.046f, 0.032f }, 8, capStart: true);
        });

        /// <summary>다리의 흰 양말과 발</summary>
        public static Mesh LegWhite(bool hind) => L.Save(hind ? "CatLegHindWhite" : "CatLegFrontWhite", m =>
        {
            float z = hind ? 0.012f : 0f;
            S.Tube(m, new[] { V(0f, -0.115f, z + 0.002f), V(0f, -0.17f, z - 0.004f) }, new[] { 0.0365f, 0.036f }, 8, capStart: true);
            Paw(m, V(0f, -HipHeight, z - 0.018f), 0.95f);
        });
    }
}
