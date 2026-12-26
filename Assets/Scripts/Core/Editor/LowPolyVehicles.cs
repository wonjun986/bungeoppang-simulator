using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 길을 달리는 자동차 (바닥 y 0, 앞 +X). 옆모습 외곽선에 폭을 줘서 만들고, 조각은 재질 이름별로 모음.
    /// 바퀴는 굴러가게 차체와 따로. 놓는 자리와 색은 StreetBuilder, 움직임은 Traffic
    /// </summary>
    internal static class LowPolyVehicles
    {
        private const float Lift = 0.007f; // 겉면에 붙이는 조각이 뜨는 높이

        // 옆면: 높이에 따라 폭이 좁아짐 (반폭 = half - lean × (y - from))
        private readonly struct Side
        {
            private readonly float half, lean, from;
            public Side(float half, float lean, float from) { this.half = half; this.lean = lean; this.from = from; }
            public float At(float y) => half - lean * (y - from);
            public Vector3 Point(Vector2 p, float s, float lift) => new Vector3(p.x, p.y, s * (At(p.y) + lift));
            /// <summary>외곽선 좌표 (X, 두께, Y)를 옆면 위로 옮기는 변환</summary>
            public Matrix4x4 Onto(float s, float lift) => new Matrix4x4(new Vector4(1f, 0f, 0f, 0f), new Vector4(0f, 0f, s, 0f),
                new Vector4(0f, 1f, -s * lean, 0f), new Vector4(0f, 0f, s * (half + lean * from + lift), 1f));
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static readonly float[] Sides = { -1f, 1f };

        /// <summary>차 한 종류: 차체와, 앞뒤에 똑같이 쓰는 바퀴 한 쌍 (축이 가운데)</summary>
        internal class Model
        {
            public readonly StreetParts body = new StreetParts(), wheels = new StreetParts();
            public float axle, wheelRadius, length; // axle = 가운데에서 바퀴 축까지 (앞뒤 같음)
        }

        // ---- 차 종류 ----
        /// <summary>작은 해치백: 지붕색이 다르고 동그란 전조등</summary>
        public static Model Hatchback()
        {
            const float axle = 0.76f, wheel = 0.235f, arch = 0.285f;
            var model = new Model { axle = axle, wheelRadius = wheel, length = 2.65f };
            StreetParts t = model.body;
            var side = new Side(0.545f, 0.05f, 0.4f);
            Shell(t["Body"], Body(new[] { V(1.15f, 0.17f), V(1.215f, 0.25f), V(1.225f, 0.45f), V(1.16f, 0.6f), V(0.98f, 0.68f), V(0.66f, 0.74f),
                V(-1.06f, 0.78f), V(-1.18f, 0.66f), V(-1.215f, 0.46f), V(-1.205f, 0.25f), V(-1.14f, 0.17f) }, axle, -axle, wheel, arch), side, 0.035f);

            Vector2[] cabin = { V(0.68f, 0.71f), V(0.33f, 1.13f), V(0.19f, 1.19f), V(-0.72f, 1.19f), V(-0.87f, 1.13f), V(-1.1f, 0.74f) };
            var top = new Side(0.5f, 0.24f, 0.75f);
            Shell(t["Roof"], cabin, top, 0.035f);
            Windshield(t, cabin[0], cabin[1], top, 0.17f, 0.93f, wipers: true);
            Windshield(t, cabin[5], cabin[4], top, 0.2f, 0.9f, wipers: false);
            Window(t, top, V(0.52f, 0.8f), V(0.27f, 1.1f), V(-0.16f, 1.1f), V(-0.16f, 0.8f));
            Window(t, top, V(-0.23f, 0.8f), V(-0.23f, 1.1f), V(-0.74f, 1.1f), V(-0.91f, 0.8f));

            // 문 하나짜리: 손잡이 하나, 크롬 줄
            foreach (float s in Sides)
            {
                Line(t["Dark"], side, s, 0.014f, V(0.42f, 0.73f), V(0.43f, 0.36f), V(0.37f, 0.25f), V(-0.32f, 0.25f), V(-0.36f, 0.36f), V(-0.2f, 0.74f));
                Line(t["Chrome"], side, s, 0.024f, V(0.4f, 0.47f), V(-0.4f, 0.48f));
                Handle(t, side, s, V(-0.08f, 0.66f));
                Mirror(t, "Roof", side, s, V(0.5f, 0.8f));
                RoundLamp(t, "Light", V(1.185f, 0.5f), s * 0.36f, 0.1f);
                t["Amber"].Box(new Vector3(1.225f, 0.35f, s * 0.38f), new Vector3(0.03f, 0.05f, 0.12f));
                Lamp(t["Tail"], V(-1.19f, 0.56f), s * 0.43f, V(0.05f, 0.18f), 0.12f);
                Wheel(model.wheels, side, s, wheel, spokes: 0);
            }
            // 웃는 듯한 그릴
            for (int i = 0; i < 3; i++) t["Chrome"].Box(new Vector3(1.225f, 0.52f - i * 0.045f, 0f), new Vector3(0.03f, 0.016f, 0.4f - i * 0.07f));
            Bumpers(t, 1.225f, -1.215f, side.At(0.26f), "Chrome");
            Plate(t, "Plate", 1.31f, 1f);
            Plate(t, "Plate", -1.3f, -1f);
            Under(t, 1.12f, axle, wheel, arch, side);
            // 안테나
            t["Chrome"].Bar(new Vector3(-0.78f, 1.17f, 0.2f), new Vector3(-0.98f, 1.42f, 0.2f), 0.012f, 0.012f);
            return model;
        }

        /// <summary>문 네 짝 승용차. taxi면 지붕등(켜 둠)과 흰 띠, 노란 번호판</summary>
        public static Model Sedan(bool taxi)
        {
            const float axle = 0.86f, wheel = 0.25f, arch = 0.3f;
            var model = new Model { axle = axle, wheelRadius = wheel, length = 3f };
            StreetParts t = model.body;
            var side = new Side(0.56f, 0.05f, 0.4f);
            Shell(t["Body"], Body(new[] { V(1.32f, 0.17f), V(1.385f, 0.25f), V(1.4f, 0.5f), V(1.34f, 0.62f), V(0.64f, 0.73f),
                V(-0.98f, 0.75f), V(-1.34f, 0.71f), V(-1.4f, 0.6f), V(-1.385f, 0.25f), V(-1.32f, 0.17f) }, axle, -axle, wheel, arch), side, 0.035f);

            Vector2[] cabin = { V(0.68f, 0.7f), V(0.24f, 1.08f), V(0.1f, 1.13f), V(-0.5f, 1.13f), V(-0.64f, 1.08f), V(-1.04f, 0.72f) };
            var top = new Side(0.51f, 0.27f, 0.74f);
            Shell(t["Body"], cabin, top, 0.035f);
            Windshield(t, cabin[0], cabin[1], top, 0.17f, 0.93f, wipers: true);
            Windshield(t, cabin[5], cabin[4], top, 0.17f, 0.9f, wipers: false);
            Window(t, top, V(0.5f, 0.785f), V(0.2f, 1.05f), V(-0.14f, 1.05f), V(-0.14f, 0.785f));
            Window(t, top, V(-0.21f, 0.785f), V(-0.21f, 1.05f), V(-0.55f, 1.05f), V(-0.83f, 0.785f));

            foreach (float s in Sides)
            {
                if (taxi) Panel(t["Stripe"], side, s, Lift, V(0.47f, 0.4f), V(0.47f, 0.47f), V(-0.47f, 0.47f), V(-0.47f, 0.4f));
                else Line(t["Chrome"], side, s, 0.022f, V(0.45f, 0.47f), V(-0.47f, 0.47f));
                Line(t["Dark"], side, s, 0.014f, V(0.47f, 0.71f), V(0.49f, 0.36f), V(0.44f, 0.25f), V(-0.46f, 0.25f), V(-0.5f, 0.4f), V(-0.78f, 0.62f), V(-0.84f, 0.73f));
                Line(t["Dark"], side, s, 0.014f, V(-0.175f, 0.73f), V(-0.175f, 0.25f));
                Handle(t, side, s, V(-0.06f, 0.65f));
                Handle(t, side, s, V(-0.66f, 0.65f));
                Mirror(t, "Body", side, s, V(0.5f, 0.79f));
                Lamp(t["Light"], V(1.39f, 0.49f), s * 0.4f, V(0.05f, 0.13f), 0.2f);
                Lamp(t["Amber"], V(1.38f, 0.49f), s * 0.52f, V(0.05f, 0.13f), 0.05f);
                Lamp(t["Tail"], V(-1.385f, 0.56f), s * 0.39f, V(0.05f, 0.11f), 0.22f);
                Wheel(model.wheels, side, s, wheel, spokes: 5);
            }
            t["Dark"].Box(new Vector3(1.395f, 0.49f, 0f), new Vector3(0.03f, 0.13f, 0.54f));
            for (int i = 0; i < 3; i++) t["Chrome"].Box(new Vector3(1.405f, 0.45f + i * 0.04f, 0f), new Vector3(0.03f, 0.014f, 0.52f));
            Bumpers(t, 1.4f, -1.4f, side.At(0.26f), taxi ? "Dark" : "Chrome");
            Plate(t, taxi ? "PlateYellow" : "Plate", 1.485f, 1f);
            Plate(t, taxi ? "PlateYellow" : "Plate", -1.485f, -1f);
            Under(t, 1.3f, axle, wheel, arch, side);
            if (!taxi) return model;

            // 지붕등: 길 쪽에서도 글자가 보이게 옆으로 길게
            t["Dark"].Box(new Vector3(-0.2f, 1.14f, 0f), new Vector3(0.4f, 0.04f, 0.2f));
            t["Sign"].TaperBox(new Vector3(-0.2f, 1.16f, 0f), new Vector2(0.52f, 0.18f), new Vector2(0.46f, 0.13f), 0.22f);
            foreach (float s in Sides)
            {
                var word = new LowPolyMesh();
                LowPolyHangul.Word(word, "택시", Vector3.zero, 0.165f, 0.02f);
                t["Letter"].Append(word, new Vector3(-0.2f, 1.268f, s * 0.082f), new Vector3(-6.5f, s > 0f ? 180f : 0f, 0f), Vector3.one);
            }
            return model;
        }

        // ---- 몸통 ----
        // 위쪽 외곽선(앞 바닥 → 위 → 뒤 바닥)에 바퀴 자리를 파서 닫음
        private static List<Vector2> Body(Vector2[] upper, float front, float rear, float wheel, float arch)
        {
            var o = new List<Vector2>(upper);
            float bottom = upper[0].y;
            float start = Mathf.Asin((wheel - bottom) / arch) * Mathf.Rad2Deg;
            foreach (float x in new[] { rear, front })
            {
                for (int i = 0; i <= 9; i++)
                {
                    float a = Mathf.Lerp(180f + start, -start, i / 9f) * Mathf.Deg2Rad;
                    o.Add(V(x + Mathf.Cos(a) * arch, wheel + Mathf.Sin(a) * arch));
                }
            }
            return o;
        }

        // 옆모습에 폭을 줌: 가운데를 가로지르는 띠 + 깎은 모서리 + 양 옆면
        private static void Shell(LowPolyMesh m, IList<Vector2> outline, Side side, float bevel)
        {
            List<Vector2> inner = LowPolyOutline.Offset(outline, -bevel);
            for (int i = 0; i < outline.Count; i++)
            {
                int j = (i + 1) % outline.Count;
                Vector2 e = outline[j] - outline[i];
                var outward = new Vector3(e.y, -e.x, 0f); // 외곽선이 반시계 방향이라 오른쪽이 바깥
                m.Quad(side.Point(outline[i], -1f, -bevel), side.Point(outline[j], -1f, -bevel), side.Point(outline[j], 1f, -bevel), side.Point(outline[i], 1f, -bevel), outward);
                foreach (float s in Sides)
                    m.Quad(side.Point(outline[i], s, -bevel), side.Point(outline[j], s, -bevel), side.Point(inner[j], s, 0f), side.Point(inner[i], s, 0f),
                        outward.normalized + Vector3.forward * s);
            }
            foreach (float s in Sides) Panel(m, side, s, 0f, inner.ToArray());
        }

        // 옆면에 붙은 납작한 조각
        private static void Panel(LowPolyMesh m, Side side, float s, float lift, params Vector2[] outline)
        {
            var flat = new LowPolyMesh();
            LowPolyOutline.Fill(flat, outline, 0f);
            m.Append(flat, side.Onto(s, lift));
        }

        private static void Line(LowPolyMesh m, Side side, float s, float width, params Vector2[] path)
        {
            for (int i = 0; i < path.Length - 1; i++)
                m.Bar(side.Point(path[i], s, 0f), side.Point(path[i + 1], s, 0f), width, 0.016f, Vector3.forward * s);
        }

        // ---- 유리 ----
        // 점 순서: 앞 아래, 앞 위, 뒤 위, 뒤 아래 (반짝이는 빗금은 앞쪽에)
        private static void Window(StreetParts t, Side side, params Vector2[] p)
        {
            List<Vector2> frame = LowPolyOutline.Offset(p, 0.02f);
            float low = p[0].y + 0.02f, high = p[1].y - 0.02f, slant = (high - low) * 0.45f;
            float back = Mathf.Max(p[2].x, p[3].x), x = Mathf.Lerp(back, Mathf.Min(p[0].x, p[1].x), 0.5f) - slant * 0.5f;
            foreach (float s in Sides)
            {
                Panel(t["Dark"], side, s, Lift, frame.ToArray());
                Panel(t["Glass"], side, s, Lift * 2f, p);
                Panel(t["Shine"], side, s, Lift * 3f, V(x, low), V(x + slant, high), V(x + slant - 0.07f, high), V(x - 0.07f, low));
                Panel(t["Shine"], side, s, Lift * 3f, V(x + 0.06f, low), V(x + slant + 0.06f, high), V(x + slant + 0.035f, high), V(x + 0.035f, low));
            }
        }

        // 앞뒤 유리: 지붕의 기운 면 위에. t0~t1 = 아래에서 위로 얼마나 덮는지
        private static void Windshield(StreetParts t, Vector2 low, Vector2 high, Side side, float t0, float t1, bool wipers)
        {
            Vector2 d = high - low;
            float dir = d.x < 0f ? 1f : -1f; // 앞유리는 +X, 뒷유리는 -X를 봄
            Vector3 normal = new Vector3(d.y * dir, -d.x * dir, 0f).normalized;
            Vector3 At(float k, float across, float lift)
            {
                Vector2 p = Vector2.LerpUnclamped(low, high, k);
                return new Vector3(p.x, p.y, across * (side.At(p.y) - 0.035f)) + normal * lift;
            }
            void Sheet(string key, float a, float b, float edge, float lift) =>
                t[key].Quad(At(a, -edge, lift), At(b, -edge, lift), At(b, edge, lift), At(a, edge, lift), normal);
            Sheet("Dark", t0 - 0.04f, t1 + 0.04f, 0.95f, Lift);
            Sheet("Glass", t0, t1, 0.89f, Lift * 2f);
            float a0 = t0 + 0.08f, b0 = t1 - 0.08f;
            t["Shine"].Quad(At(a0, 0.1f, Lift * 3f), At(b0, 0.4f, Lift * 3f), At(b0, 0.62f, Lift * 3f), At(a0, 0.32f, Lift * 3f), normal);
            if (!wipers) return;
            foreach (float z in new[] { -0.55f, 0.15f })
                t["Dark"].Bar(At(t0 - 0.03f, z, Lift * 3f), At(t0 + 0.17f, z + 0.62f, Lift * 3f), 0.014f, 0.014f, normal);
        }

        // ---- 작은 것 ----
        private static void Handle(StreetParts t, Side side, float s, Vector2 at) =>
            t["Chrome"].Box(side.Point(at, s, 0.012f), new Vector3(0.12f, 0.026f, 0.03f));

        private static void Mirror(StreetParts t, string key, Side side, float s, Vector2 at)
        {
            Vector3 p = side.Point(at, s, 0.06f);
            t["Dark"].Bar(side.Point(at + V(0f, -0.05f), s, -0.03f), p, 0.03f, 0.03f);
            t[key].TaperBox(p + new Vector3(0f, -0.045f, 0f), new Vector2(0.08f, 0.12f), new Vector2(0.06f, 0.1f), 0.095f);
        }

        private static void Lamp(LowPolyMesh m, Vector2 at, float z, Vector2 size, float width) => m.Box(new Vector3(at.x, at.y, z), new Vector3(size.x, size.y, width));

        private static void RoundLamp(StreetParts t, string key, Vector2 at, float z, float radius)
        {
            Matrix4x4 m = Matrix4x4.TRS(new Vector3(at.x, at.y, z), Quaternion.Euler(0f, 0f, -90f), Vector3.one);
            t["Chrome"].Append(new LowPolyMesh().Lathe(new[] { V(radius * 1.05f, -0.04f), V(radius * 1.22f, 0.03f), V(radius * 1.1f, 0.065f), V(radius * 0.92f, 0.05f) }, 14), m);
            t[key].Append(new LowPolyMesh().Lathe(new[] { V(radius, 0.045f), V(radius * 0.6f, 0.075f), V(0f, 0.085f) }, 14), m);
        }

        // 바퀴 하나. 축이 가운데(0, 0)라서 Z축으로 굴림
        private static void Wheel(StreetParts t, Side side, float s, float radius, int spokes)
        {
            Matrix4x4 m = Matrix4x4.TRS(new Vector3(0f, 0f, s * (side.At(radius) - 0.085f)), Quaternion.Euler(90f * s, 0f, 0f), Vector3.one);
            float r = radius;
            t["Dark"].Append(new LowPolyMesh().Lathe(new[] { V(0f, -0.08f), V(r * 0.92f, -0.08f), V(r, -0.05f), V(r, 0.05f), V(r * 0.93f, 0.08f), V(r * 0.66f, 0.085f), V(r * 0.62f, 0.05f), V(0f, 0.05f) }, 18), m);
            var hub = new LowPolyMesh();
            if (spokes == 0) // 둥근 크롬 뚜껑
            {
                hub.Lathe(new[] { V(r * 0.66f, 0.07f), V(r * 0.6f, 0.095f), V(r * 0.48f, 0.085f), V(r * 0.3f, 0.12f), V(0f, 0.13f) }, 14);
            }
            else
            {
                hub.Lathe(new[] { V(r * 0.68f, 0.075f), V(r * 0.64f, 0.095f), V(r * 0.52f, 0.095f), V(r * 0.5f, 0.05f) }, 18);
                hub.Lathe(new[] { V(r * 0.2f, 0.05f), V(r * 0.18f, 0.1f), V(0f, 0.105f) }, 8);
                for (int i = 0; i < spokes; i++)
                {
                    float a = (90f + 360f * i / spokes) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    hub.Bar(dir * r * 0.1f + Vector3.up * 0.075f, dir * r * 0.55f + Vector3.up * 0.075f, r * 0.2f, 0.03f);
                }
            }
            t["Chrome"].Append(hub, m);
        }

        private static void Bumpers(StreetParts t, float front, float rear, float half, string key)
        {
            foreach (float x in new[] { front, rear })
            {
                float dir = Mathf.Sign(x);
                var outline = new List<Vector2> { V(x - dir * 0.2f, -half - 0.015f), V(x + dir * 0.03f, -half - 0.015f), V(x + dir * 0.075f, -half + 0.06f),
                    V(x + dir * 0.075f, half - 0.06f), V(x + dir * 0.03f, half + 0.015f), V(x - dir * 0.2f, half + 0.015f) };
                LowPolyOutline.Prism(t[key], outline, 0.2f, 0.31f, 0.02f);
                LowPolyOutline.Fill(t[key], outline, 0.2f, up: false);
            }
        }

        // 번호판: 숫자는 작은 막대로 흉내만
        private static void Plate(StreetParts t, string key, float x, float dir)
        {
            t[key].Box(new Vector3(x, 0.27f, 0f), new Vector3(0.025f, 0.1f, 0.32f));
            for (int i = 0; i < 5; i++)
                t["Dark"].Box(new Vector3(x + dir * 0.013f, 0.27f, (i - 2) * 0.05f + (i > 1 ? 0.012f : -0.012f)), new Vector3(0.008f, 0.055f, 0.028f));
        }

        // 바닥과 바퀴 안쪽: 틈으로 몸통 색이 안 보이게 어둡게 채움
        private static void Under(StreetParts t, float length, float axle, float wheel, float arch, Side side)
        {
            t["Dark"].Box(new Vector3(0f, 0.16f, 0f), new Vector3(length * 2f, 0.1f, side.At(0.2f) * 1.75f));
            foreach (float x in new[] { axle, -axle })
                t["Dark"].Append(new LowPolyMesh().Cylinder(Vector3.zero, arch - 0.012f, (side.At(wheel) - 0.17f) * 2f, 16), new Vector3(x, wheel, 0f), new Vector3(90f, 0f, 0f), Vector3.one);
        }
    }
}
