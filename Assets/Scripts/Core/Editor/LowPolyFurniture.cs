using System.Collections.Generic;
using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>벽 쪽 가구 메시: 서랍장과 그 위 물건, 스탠드, 현관문, 옷걸이. 따로 적지 않으면 앞이 -Z. 색과 자리는 RoomBuilder</summary>
    internal static class LowPolyFurniture
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Vector2 P(float radius, float y) => new Vector2(radius, y);

        // 앞을 보는 동그란 것 (손잡이·받침). profile = (반지름, 앞으로 나온 정도)
        private static void Knob(LowPolyMesh m, Vector3 at, int sides, params Vector2[] profile) =>
            m.Append(new LowPolyMesh().Lathe(profile, sides), at, new Vector3(-90f, 0f, 0f), Vector3.one);

        // ---- 서랍장: 폭 1.34 × 깊이 0.58 × 높이 0.875 ----
        private static readonly float[] DrawerY = { 0.2f, 0.45f, 0.7f };

        public static Mesh Dresser => L.Save("RoomDresser", m =>
        {
            m.Box(V(0f, 0.455f, 0.005f), V(1.24f, 0.75f, 0.5f));
            O.Prism(m, O.Rect(1.36f, 0.6f, 0.025f), 0.832f, 0.875f, 0.014f);
            O.Prism(m, O.Rect(1.29f, 0.545f, 0.02f), 0.812f, 0.836f, 0.006f);
            O.Prism(m, O.Rect(1.3f, 0.55f, 0.02f), 0.062f, 0.1f, 0.012f); // 걸레받이
            foreach (float s in Sides)
            {
                foreach (float z in new[] { -0.225f, 0.225f }) // 모서리 기둥과 다리
                {
                    m.Box(V(s * 0.615f, 0.455f, z), V(0.05f, 0.75f, 0.06f));
                    m.Lathe(new[] { P(0f, 0f), P(0.022f, 0f), P(0.036f, 0.022f), P(0.03f, 0.045f), P(0.04f, 0.066f) }, 8, V(s * 0.59f, 0f, z));
                }
                foreach (float y in new[] { 0.125f, 0.455f, 0.79f }) m.Box(V(s * 0.622f, y, 0f), V(0.03f, 0.055f, 0.42f)); // 옆판 틀
            }
        });

        /// <summary>서랍 앞판 (안쪽이 한 번 더 도드라짐)</summary>
        public static Mesh DresserFronts => L.Save("RoomDresserFronts", m =>
        {
            foreach (float y in DrawerY)
            foreach (float x in new[] { -0.295f, 0.295f })
            {
                S.Panel(m, x, y, -0.24f, 0.565f, 0.222f, 0.032f);
                S.Panel(m, x, y, -0.268f, 0.475f, 0.138f, 0.014f, 0.012f, 0.01f);
            }
        });

        /// <summary>놋쇠 고리 손잡이</summary>
        public static Mesh DresserKnobs => L.Save("RoomDresserKnobs", m =>
        {
            foreach (float y in DrawerY)
            foreach (float x in new[] { -0.295f, 0.295f })
            {
                S.Panel(m, x, y + 0.012f, -0.28f, 0.105f, 0.03f, 0.007f, 0.012f, 0.004f);
                foreach (float s in Sides) m.Sphere(V(x + s * 0.036f, y + 0.012f, -0.292f), Vector3.one * 0.0095f, 7, 4);
                S.Tube(m, S.Smooth(new[] { V(x - 0.036f, y + 0.012f, -0.296f), V(x - 0.032f, y - 0.018f, -0.304f), V(x, y - 0.03f, -0.307f), V(x + 0.032f, y - 0.018f, -0.304f), V(x + 0.036f, y + 0.012f, -0.296f) }, 2), 0.0058f, 6);
            }
        });

        // ---- 액자: 가판대 앞에서 찍은 사진 (폭 0.28 × 높이 0.34, 가운데 기준) ----
        public static Mesh PhotoFrame => L.Save("RoomPhotoFrame", m =>
        {
            const float w = 0.14f, h = 0.17f, t = 0.034f;
            foreach (float s in Sides)
            {
                S.Panel(m, s * (w - t * 0.5f), 0f, 0.012f, t, h * 2f, 0.03f, 0.006f, 0.006f);
                S.Panel(m, 0f, s * (h - t * 0.5f), 0.012f, w * 2f - 0.004f, t, 0.0295f, 0.006f, 0.006f);
            }
            m.Box(V(0f, 0f, 0.008f), V(0.25f, 0.31f, 0.008f));
            m.Bar(V(0f, 0.06f, 0.012f), V(0f, -0.165f, 0.11f), 0.05f, 0.008f); // 뒤 받침
        });

        public static Mesh PhotoSky => L.Save("RoomPhotoSky", m => m.Box(V(0f, 0f, 0.001f), V(0.22f, 0.28f, 0.004f)));

        public static Mesh PhotoRoof => L.Save("RoomPhotoRoof", m =>
        {
            const float z = -0.003f;
            m.Quad(V(-0.098f, 0.035f, z), V(-0.062f, 0.088f, z), V(0.062f, 0.088f, z), V(0.098f, 0.035f, z), Vector3.back);
            for (int i = 0; i < 7; i++) m.Tri(V(-0.098f + i * 0.028f, 0.035f, z), V(-0.07f + i * 0.028f, 0.035f, z), V(-0.084f + i * 0.028f, 0.015f, z), Vector3.back);
        });

        public static Mesh PhotoStall => L.Save("RoomPhotoStall", m =>
        {
            m.Box(V(0f, -0.092f, -0.004f), V(0.19f, 0.096f, 0.004f));
            foreach (float s in Sides) m.Box(V(s * 0.088f, -0.005f, -0.002f), V(0.007f, 0.09f, 0.003f));
        });

        /// <summary>사진 속 두 사람의 얼굴</summary>
        public static Mesh PhotoFaces => L.Save("RoomPhotoFaces", m =>
        {
            m.Sphere(V(-0.035f, -0.012f, -0.002f), V(0.026f, 0.028f, 0.004f), 12, 4);
            m.Sphere(V(0.036f, -0.017f, -0.002f), V(0.024f, 0.025f, 0.004f), 12, 4);
        });

        /// <summary>사진 속 머리카락·눈·입</summary>
        public static Mesh PhotoLines => L.Save("RoomPhotoLines", m =>
        {
            void Line(float x0, float y0, float x1, float y1) => m.Bar(V(x0, y0, -0.0068f), V(x1, y1, -0.0068f), 0.003f, 0.002f, Vector3.back);
            foreach (Vector2 f in new[] { new Vector2(-0.035f, -0.012f), new Vector2(0.036f, -0.017f) })
            {
                m.Sphere(V(f.x, f.y + 0.023f, -0.0035f), V(0.025f, 0.011f, 0.0035f), 10, 4);
                foreach (float s in Sides) Line(f.x + s * 0.012f, f.y + 0.001f, f.x + s * 0.007f, f.y + 0.004f);
                foreach (float s in Sides) Line(f.x, f.y - 0.012f, f.x + s * 0.008f, f.y - 0.007f);
            }
        });

        // ---- 화분 ----
        /// <summary>잎이 넓은 화초 (화분 바닥 y 0, 흙 높이 0.25)</summary>
        public static Mesh PlantBroadLeaves => L.Save("PlantBroadLeaves", m =>
        {
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, k = i / (n - 1f), rise = Mathf.Lerp(0.22f, 0.5f, k), reach = Mathf.Lerp(0.24f, 0.07f, k), length = Mathf.Lerp(0.2f, 0.17f, k);
                var dir = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 root = dir * 0.025f + Vector3.up * 0.24f, joint = dir * reach * 0.6f + Vector3.up * (0.25f + rise * 0.7f);
                S.Tube(m, new[] { root, (root + joint) * 0.5f + Vector3.up * 0.03f, joint }, new[] { 0.008f, 0.007f, 0.004f }, 5, Vector3.Cross(dir, Vector3.up));
                // 잎: 가운데 잎맥을 따라 접히고 끝이 처짐
                Vector3 side = Vector3.Cross(Vector3.up, dir), lift = Vector3.up * Mathf.Lerp(0.02f, 0.11f, k);
                Vector3 mid = joint + dir * length * 0.45f + lift, tip = joint + dir * length + lift * 0.9f - Vector3.up * 0.045f;
                foreach (float s in Sides)
                {
                    Vector3 wide = Vector3.Lerp(joint, mid, 0.72f) + side * (s * length * 0.36f) + Vector3.up * 0.024f, near = Vector3.Lerp(mid, tip, 0.55f) + side * (s * length * 0.2f) + Vector3.up * 0.006f;
                    void Both(Vector3 p, Vector3 q, Vector3 r)
                    {
                        m.Tri(p, q, r, Vector3.up);
                        m.Tri(p, q, r, Vector3.down);
                    }
                    Both(joint, mid, wide);
                    Both(mid, wide, near);
                    Both(mid, near, tip);
                }
            }
        });

        // ---- 스탠드 (높이 약 1.5) ----
        public static Mesh LampStand => L.Save("RoomLampStand", m =>
        {
            m.Lathe(new[] { P(0f, 0f), P(0.155f, 0f), P(0.16f, 0.012f), P(0.15f, 0.026f), P(0.07f, 0.04f), P(0.032f, 0.07f), P(0.02f, 0.11f), P(0.017f, 0.55f), P(0.03f, 0.575f), P(0.034f, 0.6f), P(0.03f, 0.625f), P(0.016f, 0.65f), P(0.015f, 1.12f), P(0.034f, 1.14f), P(0.034f, 1.2f), P(0f, 1.2f) }, 12);
            // 갓 테두리와 꼭지
            m.Lathe(new[] { P(0.212f, 1.106f), P(0.222f, 1.106f), P(0.222f, 1.122f), P(0.21f, 1.122f) }, 24);
            m.Lathe(new[] { P(0.122f, 1.413f), P(0.132f, 1.413f), P(0.13f, 1.428f), P(0.12f, 1.428f) }, 24);
            m.Lathe(new[] { P(0.012f, 1.4f), P(0.012f, 1.44f), P(0.022f, 1.455f), P(0.018f, 1.475f), P(0f, 1.485f) }, 8);
            foreach (float s in Sides) m.Bar(V(s * 0.12f, 1.42f, 0f), V(0f, 1.42f, 0f), 0.008f, 0.008f);
            // 당기는 줄
            m.Bar(V(-0.07f, 1.13f, -0.07f), V(-0.07f, 0.965f, -0.07f), 0.004f, 0.004f, Vector3.forward);
            m.Sphere(V(-0.07f, 0.955f, -0.07f), V(0.011f, 0.017f, 0.011f), 7, 5);
        });

        /// <summary>주름 잡힌 갓 (발광)</summary>
        public static Mesh LampShade => L.Save("RoomLampShade", m =>
        {
            const int n = 40;
            Vector3 At(int k, float y, float r)
            {
                float a = Mathf.PI * 2f * (k % n) / n;
                r += k % 2 == 0 ? 0.006f : -0.006f;
                return V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }
            for (int k = 0; k < n; k++)
            {
                Vector3 a = At(k, 1.115f, 0.213f), b = At(k + 1, 1.115f, 0.213f), c = At(k + 1, 1.42f, 0.125f), d = At(k, 1.42f, 0.125f);
                m.DoubleQuad(a, b, c, d, V(a.x + b.x, 0.1f, a.z + b.z));
            }
        });

        // ---- 천장등 (폭 0.9, 천장이 y 0) ----
        public static Mesh CeilingLampFrame => L.Save("RoomCeilingLampFrame", m =>
        {
            foreach (float s in Sides)
            {
                m.Box(V(s * 0.45f, -0.05f, 0f), V(0.05f, 0.1f, 0.95f));
                m.Box(V(0f, -0.05f, s * 0.45f), V(0.85f, 0.1f, 0.05f));
                m.Box(V(s * 0.15f, -0.092f, 0f), V(0.02f, 0.016f, 0.86f));
                m.Box(V(0f, -0.09f, s * 0.15f), V(0.86f, 0.016f, 0.02f));
            }
        });

        // ---- 현관 (문 폭 0.96 × 높이 2.04, 바닥 가운데 기준) ----
        /// <summary>문짝: 위아래 판이 도드라짐</summary>
        public static Mesh DoorPanel => L.Save("RoomDoorPanel", m =>
        {
            m.Box(V(0f, 1.02f, 0f), V(0.96f, 2.04f, 0.05f));
            foreach (Vector3 p in new[] { V(-0.21f, 1.42f, 0.86f), V(0.21f, 1.42f, 0.86f), V(-0.21f, 0.5f, 0.62f), V(0.21f, 0.5f, 0.62f) }) // x, y, 높이
            {
                S.Panel(m, p.x, p.y, -0.024f, 0.33f, p.z, 0.014f, 0.006f, 0.012f);
                S.Panel(m, p.x, p.y, -0.03f, 0.2f, p.z - 0.13f, 0.016f, 0.006f, 0.012f);
            }
        });

        /// <summary>문 손잡이·열쇠 구멍 판·밖을 보는 구멍·경첩 (놋쇠)</summary>
        public static Mesh DoorHandle => L.Save("RoomDoorHandle", m =>
        {
            S.Panel(m, 0.405f, 1f, -0.025f, 0.055f, 0.2f, 0.01f, 0.015f, 0.004f);
            Knob(m, V(0.405f, 1.035f, -0.034f), 10, P(0.013f, 0f), P(0.013f, 0.03f), P(0.019f, 0.035f), P(0.019f, 0.052f), P(0f, 0.056f));
            S.Tube(m, S.Smooth(new[] { V(0.405f, 1.035f, -0.078f), V(0.35f, 1.037f, -0.081f), V(0.295f, 1.03f, -0.076f) }, 3), new[] { 0.013f, 0.0125f, 0.012f, 0.011f, 0.0105f, 0.011f, 0.009f }, 8, Vector3.up, true);
            Knob(m, V(0f, 1.62f, -0.026f), 10, P(0.02f, 0f), P(0.02f, 0.006f), P(0.012f, 0.01f), P(0.01f, 0.005f), P(0f, 0.005f));
            foreach (float y in new[] { 0.28f, 1.76f }) m.Cylinder(V(-0.487f, y, -0.03f), 0.012f, 0.12f, 8);
        });

        /// <summary>현관 깔개 (1.2 × 0.6, 바닥 y 0). border = 테두리 줄만</summary>
        public static Mesh DoorMat(bool border) => L.Save(border ? "RoomDoorMatBorder" : "RoomDoorMat", m =>
        {
            if (!border)
            {
                O.Prism(m, O.Rect(1.2f, 0.6f, 0.05f), 0f, 0.018f, 0.008f);
                return;
            }
            foreach (float inset in new[] { 0.045f, 0.095f })
            {
                float x = 0.6f - inset, z = 0.3f - inset, w = inset < 0.06f ? 0.022f : 0.01f;
                foreach (float s in Sides)
                {
                    m.Box(V(0f, 0.018f, s * z), V(x * 2f + w, 0.004f, w));
                    m.Box(V(s * x, 0.018f, 0f), V(w, 0.004f, z * 2f));
                }
            }
        });

        // 신발 바닥 외곽선 (앞이 -Z, 길이 0.27)
        private static readonly Vector2[] Sole =
        {
            new Vector2(-0.03f, 0.135f), new Vector2(-0.044f, 0.105f), new Vector2(-0.04f, 0.03f), new Vector2(-0.052f, -0.05f), new Vector2(-0.047f, -0.105f), new Vector2(-0.022f, -0.135f),
            new Vector2(0.018f, -0.132f), new Vector2(0.046f, -0.095f), new Vector2(0.05f, -0.04f), new Vector2(0.04f, 0.03f), new Vector2(0.044f, 0.105f), new Vector2(0.03f, 0.135f)
        };

        /// <summary>벗어 놓은 슬리퍼 한 켤레: 바닥</summary>
        public static Mesh SlipperSoles => L.Save("RoomSlipperSoles", m => Slippers(m, s => O.Prism(s, Sole, 0f, 0.026f, 0.007f)));

        /// <summary>슬리퍼 발등</summary>
        public static Mesh SlipperTops => L.Save("RoomSlipperTops", m => Slippers(m, s =>
        {
            // 세운 천으로 만들어 눕힘 (아래쪽이 앞코)
            var top = new LowPolyMesh();
            S.Sheet(top, 6, 3, 0.006f, (i, j) =>
            {
                float a = Mathf.Lerp(-90f, 90f, i / 6f) * Mathf.Deg2Rad;
                return V(Mathf.Sin(a) * Mathf.Lerp(0.055f, 0.05f, j / 3f), Mathf.Lerp(-0.012f, -0.112f, j / 3f), -0.02f - Mathf.Cos(a) * Mathf.Lerp(0.06f, 0.034f, j / 3f));
            });
            s.Append(top, Vector3.zero, new Vector3(90f, 0f, 0f), Vector3.one);
        }));

        private static void Slippers(LowPolyMesh m, System.Action<LowPolyMesh> build)
        {
            var one = new LowPolyMesh();
            build(one);
            m.Append(one, V(-0.07f, 0f, 0f), new Vector3(0f, 6f, 0f), Vector3.one);
            m.Append(one, V(0.075f, 0f, 0.035f), new Vector3(0f, -13f, 0f), new Vector3(-1f, 1f, 1f));
        }

        // ---- 옷걸이 (폭 1.1, 벽이 z 0) ----
        public static readonly float[] Pegs = { -0.42f, -0.14f, 0.14f, 0.42f };

        public static Mesh HookBar => L.Save("RoomHookBar", m =>
        {
            S.Panel(m, 0f, 0f, 0f, 1.12f, 0.1f, 0.028f, 0.02f, 0.008f);
            foreach (float x in Pegs)
                m.Append(new LowPolyMesh().Lathe(new[] { P(0.012f, 0f), P(0.011f, 0.05f), P(0.02f, 0.064f), P(0.021f, 0.076f), P(0.012f, 0.085f), P(0f, 0.086f) }, 8), V(x, 0f, -0.024f), new Vector3(-75f, 0f, 0f), Vector3.one);
        });

        // 옷걸이에 반으로 접어 건 목도리의 한 가닥. (위에서 내려온 비율 v, 옆 u) → 자리
        private static Vector3 ScarfPoint(int strand, float u, float v)
        {
            float length = strand == 0 ? 0.74f : 0.6f, side = strand == 0 ? -1f : 1f, spread = Mathf.SmoothStep(0f, 1f, v * 3f);
            float x = side * 0.055f * spread + (u - 0.5f) * Mathf.Lerp(0.055f, 0.135f, spread) + 0.008f * Mathf.Sin(v * 7f + strand * 2f);
            return V(x, 0.02f - v * length, -0.052f - strand * 0.016f * spread - 0.012f * Mathf.Cos(u * Mathf.PI * 3f) * spread);
        }

        public static Mesh HangingScarf => L.Save("RoomScarf", m =>
        {
            for (int strand = 0; strand < 2; strand++)
            {
                int k = strand;
                S.Sheet(m, 6, 8, 0.012f, (i, j) => ScarfPoint(k, i / 6f, j / 8f));
            }
            m.Sphere(V(0f, 0.018f, -0.058f), V(0.05f, 0.022f, 0.03f), 8, 5); // 못에 걸린 매듭
            for (int strand = 0; strand < 2; strand++)
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = ScarfPoint(strand, (i + 0.5f) / 6f, 1f) + V(0f, 0.005f, 0.006f);
                m.Bar(a, a + V(((i * 3 + strand) % 5 - 2) * 0.003f, -0.05f, 0f), 0.013f, 0.008f, Vector3.back);
            }
        });

        /// <summary>목도리 줄무늬</summary>
        public static Mesh HangingScarfStripes => L.Save("RoomScarfStripes", m =>
        {
            for (int strand = 0; strand < 2; strand++)
            foreach (float v in new[] { 0.72f, 0.8f, 0.9f })
            for (int i = 0; i < 6; i++)
            {
                float w = v > 0.85f ? 0.055f : 0.03f;
                Vector3 Q(int c, float row) => ScarfPoint(strand, c / 6f, row) + V(0f, 0f, -0.0035f);
                m.Quad(Q(i, v), Q(i + 1, v), Q(i + 1, v + w), Q(i, v + w), Vector3.back);
            }
        });

        // 앞치마: 위는 좁은 가슴판, 아래는 넓은 치마
        private static readonly Vector2[] ApronShape = // (높이, 반폭)
        {
            new Vector2(-0.17f, 0.115f), new Vector2(-0.26f, 0.118f), new Vector2(-0.34f, 0.135f), new Vector2(-0.4f, 0.19f), new Vector2(-0.5f, 0.2f), new Vector2(-0.64f, 0.205f), new Vector2(-0.8f, 0.212f), new Vector2(-0.9f, 0.215f)
        };

        private static Vector3 ApronPoint(float u, int row)
        {
            Vector2 s = ApronShape[row];
            float loose = Mathf.InverseLerp(-0.3f, -0.9f, s.x);
            return V((u - 0.5f) * 2f * s.y, s.x - (row == ApronShape.Length - 1 ? 0.008f * Mathf.Sin(u * 11f) : 0f), -0.045f - 0.018f * loose * Mathf.Sin(u * Mathf.PI * 5f) - 0.014f * loose);
        }

        public static Mesh HangingApron => L.Save("RoomApron", m =>
        {
            S.Sheet(m, 10, ApronShape.Length - 1, 0.009f, (i, j) => ApronPoint(i / 10f, j));
            // 목끈은 못에 걸리고 허리끈은 늘어짐
            S.Tube(m, S.Smooth(new[] { V(-0.1f, -0.175f, -0.045f), V(-0.06f, -0.07f, -0.055f), V(0f, 0.022f, -0.062f), V(0.06f, -0.07f, -0.055f), V(0.1f, -0.175f, -0.045f) }, 3), 0.008f, 5);
            foreach (float s in Sides)
                S.Tube(m, S.Smooth(new[] { V(s * 0.188f, -0.41f, -0.045f), V(s * 0.225f, -0.45f, -0.05f), V(s * 0.228f, -0.56f, -0.045f), V(s * 0.24f, -0.68f, -0.05f) }, 3), 0.0065f, 5);
        });

        /// <summary>앞치마 주머니와 끝단 (밝은 색)</summary>
        public static Mesh ApronTrim => L.Save("RoomApronTrim", m =>
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 Q(int c, float t) => Vector3.Lerp(ApronPoint(c / 10f, ApronShape.Length - 2), ApronPoint(c / 10f, ApronShape.Length - 1), t) + V(0f, 0f, -0.0035f);
                m.Quad(Q(i, 0.5f), Q(i + 1, 0.5f), Q(i + 1, 0.8f), Q(i, 0.8f), Vector3.back);
            }
            S.Sheet(m, 6, 2, 0.006f, (i, j) => V((i / 6f - 0.5f) * (0.22f - j * 0.012f), -0.5f - j * 0.075f, -0.082f - 0.006f * Mathf.Sin(i * 1.4f)));
        });
    }
}
