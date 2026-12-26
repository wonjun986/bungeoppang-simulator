using System.Collections.Generic;
using UnityEngine;
using B = BungeoppangSim.Core.EditorTools.LowPolyBread;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using O = BungeoppangSim.Core.EditorTools.LowPolyOutline;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>틀과 보온통 메시. 색과 단계별 장식은 EquipmentModels가 정함. 바닥 y 0</summary>
    internal static class LowPolyEquipment
    {
        // ---- 틀: 1 × 1.4 쇠판에 붕어빵 모양으로 파인 홈 ----
        private const float PlateTop = 0.1f, BedTop = 0.108f, LipTop = 0.118f, CavityFloor = 0.056f;
        private const float HoleSize = 0.036f; // 홈이 붕어빵 외곽선보다 넓은 정도

        /// <summary>쇠판 (모서리를 깎음, 가운데는 MoldBed가 덮음)</summary>
        public static Mesh MoldPlate => L.Save("MoldPlate", m =>
        {
            List<Vector2> outline = O.Rect(1f, 1.4f, 0.07f), foot = O.Offset(outline, -0.02f), inner = O.Offset(outline, -0.035f);
            O.Wall(m, foot, 0f, outline, 0.02f);
            O.Wall(m, outline, 0.02f, outline, PlateTop - 0.03f);
            O.Wall(m, outline, PlateTop - 0.03f, inner, PlateTop);
            O.FillWithHole(m, inner, O.Rect(0.76f, 1.16f, 0.07f), PlateTop);
            // 양옆 귀 (손잡이 받침)
            foreach (float s in new[] { -1f, 1f })
            {
                m.TaperBox(new Vector3(s * 0.52f, 0.012f, 0f), new Vector2(0.07f, 0.3f), new Vector2(0.05f, 0.24f), 0.056f);
                m.Cylinder(new Vector3(s * 0.525f, 0.072f, 0f), 0.018f, 0.016f, 8);
            }
        });

        /// <summary>반죽이 닿는 검은 판: 붕어빵 모양 구멍이 뚫림</summary>
        public static Mesh MoldBed => L.Save("MoldBed", m =>
        {
            List<Vector2> outline = O.Rect(0.78f, 1.18f, 0.07f), inner = O.Offset(outline, -0.01f);
            O.Wall(m, outline, PlateTop - 0.004f, inner, BedTop);
            O.FillWithHole(m, inner, O.Offset(B.Outline, HoleSize + 0.012f), BedTop);
        });

        /// <summary>홈 둘레의 솟은 테두리 + 홈 바닥의 비늘·아가미 무늬 (빵에 찍히는 무늬와 같은 자리)</summary>
        public static Mesh MoldLip => L.Save("MoldLip", m =>
        {
            List<Vector2> a = O.Offset(B.Outline, HoleSize + 0.021f), b = O.Offset(B.Outline, HoleSize + 0.014f), c = O.Offset(B.Outline, HoleSize);
            O.Wall(m, a, BedTop - 0.002f, b, LipTop);
            O.Wall(m, b, LipTop, c, LipTop);
            Vector3 On(float x, float z) => new Vector3(x, CavityFloor, z);
            B.Lines(m, On, Vector3.up, 0.017f, 0.012f);
            B.ScaleLines(m, On, Vector3.up, 0.015f, 0.01f);
        });

        /// <summary>파인 홈의 벽과 바닥</summary>
        public static Mesh MoldCavity => L.Save("MoldCavity", m =>
        {
            List<Vector2> top = O.Offset(B.Outline, HoleSize), bottom = O.Offset(B.Outline, 0.002f);
            O.Wall(m, top, LipTop, bottom, CavityFloor, inward: true);
            O.Fill(m, bottom, CavityFloor);
        });

        /// <summary>판 모서리 볼트 (와셔 + 육각 머리)</summary>
        public static Mesh MoldBolts => L.Save("MoldBolts", m =>
        {
            foreach (float x in new[] { -0.415f, 0.415f })
            foreach (float z in new[] { -0.612f, 0.612f })
            {
                m.Lathe(new[] { new Vector2(0.036f, PlateTop - 0.004f), new Vector2(0.036f, PlateTop + 0.004f), new Vector2(0.03f, PlateTop + 0.008f), new Vector2(0f, PlateTop + 0.008f) }, 12, new Vector3(x, 0f, z));
                m.Lathe(new[] { new Vector2(0.024f, PlateTop), new Vector2(0.024f, PlateTop + 0.02f), new Vector2(0.018f, PlateTop + 0.026f), new Vector2(0f, PlateTop + 0.026f) }, 6, new Vector3(x, 0f, z), 17f * (x + z) * 10f);
            }
        });

        /// <summary>뒤쪽 경첩 두 개: 세 마디 통 + 판에 붙은 날개</summary>
        public static Mesh MoldHinges => L.Save("MoldHinges", m =>
        {
            var barrel = new LowPolyMesh();
            barrel.Lathe(new[]
            {
                new Vector2(0f, -0.11f), new Vector2(0.018f, -0.11f), new Vector2(0.018f, -0.095f), new Vector2(0.036f, -0.095f), new Vector2(0.036f, -0.034f), new Vector2(0.028f, -0.034f),
                new Vector2(0.028f, -0.028f), new Vector2(0.036f, -0.028f), new Vector2(0.036f, 0.028f), new Vector2(0.028f, 0.028f), new Vector2(0.028f, 0.034f), new Vector2(0.036f, 0.034f),
                new Vector2(0.036f, 0.095f), new Vector2(0.018f, 0.095f), new Vector2(0.018f, 0.11f), new Vector2(0f, 0.11f),
            }, 8);
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                m.Append(barrel, new Vector3(x, 0.105f, 0.665f), new Vector3(0f, 0f, 90f), Vector3.one);
                m.TaperBox(new Vector3(x, PlateTop - 0.004f, 0.622f), new Vector2(0.15f, 0.06f), new Vector2(0.14f, 0.05f), 0.014f);
            }
        });

        /// <summary>손잡이: 반지름 0.5 · 높이 1 (Rod6과 같은 크기). 손에 잡히게 가운데가 불룩함</summary>
        public static Mesh MoldGrip => L.Save("MoldGrip", m => m.Lathe(new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.36f, -0.5f), new Vector2(0.47f, -0.47f), new Vector2(0.5f, -0.4f), new Vector2(0.44f, -0.28f), new Vector2(0.48f, -0.05f),
            new Vector2(0.52f, 0.15f), new Vector2(0.46f, 0.34f), new Vector2(0.38f, 0.42f), new Vector2(0.38f, 0.5f), new Vector2(0f, 0.5f),
        }, 10));

        /// <summary>손잡이 쇠붙이: 판에 붙은 받침과 목 고리, 손잡이 끝 고리</summary>
        public static Mesh MoldGripMetal => L.Save("MoldGripMetal", m =>
        {
            m.TaperBox(new Vector3(0f, 0.03f, -0.71f), new Vector2(0.2f, 0.05f), new Vector2(0.16f, 0.04f), 0.05f);
            m.Bar(new Vector3(0f, 0.06f, -0.7f), new Vector3(0f, 0.06f, -0.82f), 0.055f, 0.035f);
            var collar = new LowPolyMesh();
            collar.Lathe(new[] { new Vector2(0.03f, -0.03f), new Vector2(0.046f, -0.03f), new Vector2(0.052f, -0.015f), new Vector2(0.052f, 0.015f), new Vector2(0.046f, 0.03f), new Vector2(0.03f, 0.03f) }, 10);
            m.Append(collar, new Vector3(0f, 0.06f, -0.815f), new Vector3(90f, 0f, 0f), Vector3.one);
            // 걸어 두는 고리
            m.Bar(new Vector3(0f, 0.06f, -1.19f), new Vector3(0f, 0.06f, -1.22f), 0.022f, 0.022f);
            var ring = new List<Vector3>();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 2f * i / 10f;
                ring.Add(new Vector3(Mathf.Cos(a) * 0.036f, 0.06f, -1.25f + Mathf.Sin(a) * 0.036f));
            }
            m.Ridge(ring, 0.018f, 0.009f, Vector3.up, closed: true);
            m.Ridge(ring, 0.018f, 0.009f, Vector3.down, closed: true);
        });

        // ---- 보온통: 1.4 × 0.3 × 1.8, 속이 빈 철통 ----
        private const float WarmerRim = 0.3f, WarmerFloor = 0.13f;

        /// <summary>철통: 접힌 테두리, 옆면의 눌린 줄, 발. 안쪽까지 파여 있음</summary>
        public static Mesh WarmerBody => L.Save("WarmerBody", m =>
        {
            List<Vector2> outline = O.Rect(1.36f, 1.76f, 0.07f), rim = O.Rect(1.4f, 1.8f, 0.09f), inner = O.Offset(rim, -0.05f), wall = O.Offset(outline, -0.045f);
            O.Wall(m, O.Offset(outline, -0.02f), 0.02f, outline, 0.045f);
            O.Wall(m, outline, 0.045f, outline, 0.245f);
            O.Wall(m, outline, 0.245f, rim, 0.262f);
            O.Wall(m, rim, 0.262f, rim, WarmerRim - 0.012f);
            O.Wall(m, rim, WarmerRim - 0.012f, O.Offset(rim, -0.012f), WarmerRim);
            O.Wall(m, O.Offset(rim, -0.012f), WarmerRim, inner, WarmerRim);
            O.Wall(m, inner, WarmerRim, wall, WarmerFloor, inward: true);
            // 옆면을 따라 도는 눌린 줄 두 개
            foreach (float y in new[] { 0.062f, 0.222f })
            {
                List<Vector2> bead = O.Offset(outline, 0.01f);
                O.Wall(m, outline, y - 0.01f, bead, y);
                O.Wall(m, bead, y, outline, y + 0.01f);
            }
            foreach (float x in new[] { -0.56f, 0.56f })
            foreach (float z in new[] { -0.76f, 0.76f }) m.Cylinder(new Vector3(x, 0.012f, z), 0.05f, 0.024f, 10);
        });

        /// <summary>보온통 안쪽 바닥 (어두운 색)</summary>
        public static Mesh WarmerFloorMesh => L.Save("WarmerFloor", m => O.Fill(m, O.Rect(1.3f, 1.7f, 0.06f), WarmerFloor + 0.002f));

        /// <summary>철망 + 양옆 손잡이 + 못</summary>
        public static Mesh WarmerRack => L.Save("WarmerRack", m =>
        {
            const float y = 0.285f, w = 0.016f;
            for (int i = 0; i <= 14; i++)
            {
                float z = -0.8f + 1.6f * i / 14f;
                m.Bar(new Vector3(-0.645f, y, z), new Vector3(0.645f, y, z), w, w);
            }
            foreach (float x in new[] { -0.45f, -0.15f, 0.15f, 0.45f })
                m.Bar(new Vector3(x, y - w, -0.845f), new Vector3(x, y - w, 0.845f), w, w);
            var knob = new LowPolyMesh();
            knob.Lathe(new[] { new Vector2(0.034f, 0f), new Vector2(0.034f, 0.01f), new Vector2(0.024f, 0.016f), new Vector2(0f, 0.016f) }, 10);
            var bar = new LowPolyMesh();
            bar.Lathe(new[]
            {
                new Vector2(0f, -0.25f), new Vector2(0.02f, -0.25f), new Vector2(0.024f, -0.2f), new Vector2(0.026f, 0f), new Vector2(0.024f, 0.2f), new Vector2(0.02f, 0.25f), new Vector2(0f, 0.25f),
            }, 8);
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -0.22f, 0.22f })
                {
                    m.Append(knob, new Vector3(s * 0.685f, 0.15f, z), new Vector3(0f, 0f, -90f * s), Vector3.one);
                    m.Bar(new Vector3(s * 0.69f, 0.15f, z), new Vector3(s * 0.775f, 0.17f, z), 0.024f, 0.024f);
                }
                m.Append(bar, new Vector3(s * 0.78f, 0.172f, 0f), new Vector3(90f, 0f, 0f), Vector3.one);
            }
            // 앞면 못
            var rivet = new LowPolyMesh();
            rivet.Lathe(new[] { new Vector2(0.013f, 0f), new Vector2(0.009f, 0.007f), new Vector2(0f, 0.009f) }, 8);
            foreach (float x in new[] { -0.6f, -0.2f, 0.2f, 0.6f })
            foreach (float s in new[] { -1f, 1f }) m.Append(rivet, new Vector3(x, 0.281f, s * 0.9f), new Vector3(s * 90f, 0f, 0f), Vector3.one);
        });

        /// <summary>앞면 공기 구멍 (위에 처마가 달림)</summary>
        public static Mesh WarmerVents => L.Save("WarmerVents", m =>
        {
            foreach (float x in new[] { -0.44f, -0.08f })
            foreach (float y in new[] { 0.112f, 0.17f })
                m.Box(new Vector3(x, y, -0.882f), new Vector3(0.24f, 0.022f, 0.01f));
        });

        public static Mesh WarmerLouvers => L.Save("WarmerLouvers", m =>
        {
            foreach (float x in new[] { -0.44f, -0.08f })
            foreach (float y in new[] { 0.127f, 0.185f })
                m.Quad(new Vector3(x - 0.13f, y, -0.88f), new Vector3(x + 0.13f, y, -0.88f), new Vector3(x + 0.12f, y - 0.012f, -0.905f), new Vector3(x - 0.12f, y - 0.012f, -0.905f), new Vector3(0f, 1f, -0.5f));
        });

        // 온도계: 앞면 오른쪽
        private static readonly Vector3 Gauge = new Vector3(0.36f, 0.142f, -0.88f);

        public static Mesh WarmerGauge => L.Save("WarmerGauge", m =>
            m.Append(new LowPolyMesh().Lathe(new[]
            {
                new Vector2(0.074f, 0f), new Vector2(0.074f, 0.022f), new Vector2(0.066f, 0.03f), new Vector2(0.056f, 0.03f), new Vector2(0.054f, 0.02f),
            }, 16), Gauge, new Vector3(-90f, 0f, 0f), Vector3.one));

        public static Mesh WarmerGaugeFace => L.Save("WarmerGaugeFace", m =>
            m.Append(new LowPolyMesh().Lathe(new[] { new Vector2(0.056f, 0.02f), new Vector2(0f, 0.02f) }, 16), Gauge, new Vector3(-90f, 0f, 0f), Vector3.one));

        /// <summary>눈금과 바늘</summary>
        public static Mesh WarmerGaugeMarks => L.Save("WarmerGaugeMarks", m =>
        {
            Vector3 At(float deg, float r) => Gauge + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, Mathf.Cos(deg * Mathf.Deg2Rad) * r, -0.022f);
            for (int i = 0; i <= 6; i++) m.Bar(At(-120f + i * 40f, 0.038f), At(-120f + i * 40f, 0.049f), 0.006f, 0.004f, Vector3.back);
            m.Bar(At(215f, 0.012f), At(35f, 0.036f), 0.008f, 0.006f, Vector3.back);
            m.Append(new LowPolyMesh().Lathe(new[] { new Vector2(0.009f, 0f), new Vector2(0.009f, 0.006f), new Vector2(0f, 0.006f) }, 8), Gauge + Vector3.back * 0.02f, new Vector3(-90f, 0f, 0f), Vector3.one);
        });
    }
}
