using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>앉은 길고양이 로우폴리 메시 (바닥 y 0, 앞(얼굴)이 -Z). CatBuilder가 사용</summary>
    public static class LowPolyCat
    {
        public static readonly Color White = new Color(0.97f, 0.95f, 0.9f);
        public static readonly Color Pink = new Color(0.95f, 0.6f, 0.6f);
        public static readonly Color CollarRed = new Color(0.85f, 0.2f, 0.2f);

        /// <summary>목걸이 띠 (앉은 모델 기준)</summary>
        public static Mesh Collar => L.Save("CatCollar", m =>
            m.Loft(new[] { new Vector3(0.352f, 0.122f, 0.122f), new Vector3(0.366f, 0.13f, 0.13f), new Vector3(0.382f, 0.122f, 0.122f) }, 12, new Vector3(0f, 0f, -0.035f)));

        /// <summary>웅크리고 자는 몸 (머리는 왼쪽 앞, 꼬리는 앞으로 감음)</summary>
        public static Mesh CurledBody => L.Save("CatCurledBody", m =>
        {
            m.Sphere(new Vector3(0.02f, 0.1f, 0.02f), new Vector3(0.23f, 0.115f, 0.18f), 11, 6);
            m.Sphere(new Vector3(0.12f, 0.11f, -0.02f), new Vector3(0.12f, 0.11f, 0.13f), 8, 5);
            for (int i = 0; i < CurledTail.Length - 2; i++) m.Bar(CurledTail[i], CurledTail[i + 1], 0.06f, 0.06f);
            for (int i = 1; i < CurledTail.Length - 1; i++) m.Sphere(CurledTail[i], Vector3.one * 0.036f, 6, 4);
        });

        public static Mesh CurledTailTip => L.Save("CatCurledTailTip", m =>
        {
            Vector3 a = CurledTail[CurledTail.Length - 2], b = CurledTail[CurledTail.Length - 1];
            m.Bar(a, b, 0.062f, 0.062f);
            m.Sphere(b, Vector3.one * 0.038f, 6, 4);
        });

        private static readonly Vector3[] CurledTail =
        {
            new Vector3(0.22f, 0.045f, 0.02f), new Vector3(0.24f, 0.04f, -0.1f), new Vector3(0.17f, 0.04f, -0.19f), new Vector3(0.07f, 0.04f, -0.22f), new Vector3(-0.01f, 0.04f, -0.215f)
        };

        /// <summary>감은 눈·수염 (머리 기준)</summary>
        public static Mesh SleepFace => L.Save("CatSleepFace", m =>
        {
            foreach (float x in new[] { -1f, 1f })
            {
                m.Bar(new Vector3(x * 0.042f, 0.1f, -0.131f), new Vector3(x * 0.064f, 0.09f, -0.13f), 0.009f, 0.009f);
                m.Bar(new Vector3(x * 0.064f, 0.09f, -0.13f), new Vector3(x * 0.088f, 0.1f, -0.119f), 0.009f, 0.009f);
                m.Bar(new Vector3(x * 0.075f, 0.045f, -0.135f), new Vector3(x * 0.2f, 0.065f, -0.12f), 0.005f, 0.005f);
                m.Bar(new Vector3(x * 0.075f, 0.03f, -0.135f), new Vector3(x * 0.2f, 0.022f, -0.12f), 0.005f, 0.005f);
            }
        });

        /// <summary>몸통·앞다리</summary>
        public static Mesh Body => L.Save("CatBody", m =>
        {
            m.Sphere(new Vector3(0f, 0.15f, 0.04f), new Vector3(0.17f, 0.16f, 0.19f), 9, 6);
            m.Sphere(new Vector3(0f, 0.27f, -0.03f), new Vector3(0.125f, 0.19f, 0.125f), 9, 6);
            foreach (float x in new[] { -1f, 1f })
            {
                m.Sphere(new Vector3(x * 0.135f, 0.09f, -0.02f), new Vector3(0.065f, 0.09f, 0.12f), 7, 5);
                m.Cylinder(new Vector3(x * 0.06f, 0.13f, -0.13f), 0.038f, 0.22f, 7);
            }
        });

        /// <summary>가슴 털·앞발·주둥이 말고 몸에 붙은 흰 부분</summary>
        public static Mesh BodyWhite => L.Save("CatBodyWhite", m =>
        {
            m.Sphere(new Vector3(0f, 0.28f, -0.09f), new Vector3(0.08f, 0.12f, 0.08f), 8, 5);
            foreach (float x in new[] { -1f, 1f }) m.Sphere(new Vector3(x * 0.06f, 0.028f, -0.165f), new Vector3(0.046f, 0.034f, 0.06f), 7, 4);
        });

        /// <summary>머리·귀 (목 기준)</summary>
        public static Mesh Head => L.Save("CatHead", m =>
        {
            m.Sphere(new Vector3(0f, 0.08f, 0f), new Vector3(0.155f, 0.13f, 0.135f), 10, 6);
            foreach (float x in new[] { -1f, 1f })
                m.Loft(new[] { new Vector3(0.14f, 0.066f, 0.036f), new Vector3(0.3f, 0.004f, 0.004f) }, 4, new Vector3(x * 0.092f, 0f, 0.01f));
        });

        public static Mesh HeadWhite => L.Save("CatHeadWhite", m =>
        {
            foreach (float x in new[] { -1f, 1f }) m.Sphere(new Vector3(x * 0.034f, 0.035f, -0.112f), new Vector3(0.05f, 0.038f, 0.046f), 7, 5);
        });

        /// <summary>코·귀 안쪽</summary>
        public static Mesh PinkParts => L.Save("CatPink", m =>
        {
            m.Sphere(new Vector3(0f, 0.06f, -0.155f), new Vector3(0.018f, 0.013f, 0.014f), 6, 4);
            foreach (float x in new[] { -1f, 1f })
                m.Loft(new[] { new Vector3(0.17f, 0.036f, 0.012f), new Vector3(0.265f, 0.003f, 0.003f) }, 4, new Vector3(x * 0.092f, 0f, -0.018f));
        });

        /// <summary>눈·수염</summary>
        public static Mesh DarkParts => L.Save("CatDark", m =>
        {
            foreach (float x in new[] { -1f, 1f })
            {
                m.Sphere(new Vector3(x * 0.064f, 0.098f, -0.118f), new Vector3(0.021f, 0.029f, 0.016f), 7, 5);
                m.Bar(new Vector3(x * 0.075f, 0.045f, -0.135f), new Vector3(x * 0.2f, 0.065f, -0.12f), 0.005f, 0.005f);
                m.Bar(new Vector3(x * 0.075f, 0.03f, -0.135f), new Vector3(x * 0.2f, 0.022f, -0.12f), 0.005f, 0.005f);
            }
        });

        /// <summary>이마 줄무늬 세 개</summary>
        public static Mesh Stripes => L.Save("CatStripes", m =>
        {
            foreach (float x in new[] { -0.045f, 0f, 0.045f })
            {
                float top = 0.2f - Mathf.Abs(x) * 0.35f;
                m.Bar(new Vector3(x, top - 0.032f, -0.09f), new Vector3(x, top + 0.008f, -0.01f), 0.02f, 0.016f);
            }
        });

        // 꼬리 뿌리 기준, 옆으로 말려 올라감
        private static readonly Vector3[] TailPath =
        {
            new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.01f, 0.05f), new Vector3(0.2f, 0.04f, 0.04f),
            new Vector3(0.27f, 0.13f, 0.01f), new Vector3(0.28f, 0.24f, 0f), new Vector3(0.24f, 0.32f, 0f)
        };

        public static Mesh Tail => L.Save("CatTail", m =>
        {
            for (int i = 0; i < TailPath.Length - 2; i++) m.Bar(TailPath[i], TailPath[i + 1], 0.06f, 0.06f);
            for (int i = 1; i < TailPath.Length - 1; i++) m.Sphere(TailPath[i], Vector3.one * 0.036f, 6, 4);
        });

        public static Mesh TailTip => L.Save("CatTailTip", m =>
        {
            Vector3 a = TailPath[TailPath.Length - 2], b = TailPath[TailPath.Length - 1];
            m.Bar(a, b, 0.062f, 0.062f);
            m.Sphere(b, Vector3.one * 0.038f, 6, 4);
        });
    }
}
