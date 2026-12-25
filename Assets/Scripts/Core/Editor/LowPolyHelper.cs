using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>조수 앞치마·머리띠 메시. 몸·얼굴은 손님 메시를 같이 씀 (손님 가운데 기준, 앞이 -Z)</summary>
    public static class LowPolyHelper
    {
        /// <summary>앞치마: 몸 앞을 감싸는 치마 + 가슴판 + 어깨끈 + 허리끈</summary>
        public static Mesh Apron => L.Save("HelperApron", m =>
        {
            // 셔츠(LowPolyCoats.CoatBody) 겉면보다 조금 바깥
            Vector3 Row(float y) => LowPolyCoats.At(y, 0.022f);
            Vector3 hem = Row(-0.435f);
            Wrap(m, 78f, new Vector3(-0.57f, hem.y + 0.012f, hem.z + 0.012f), hem, Row(-0.2f), Row(-0.02f));
            Wrap(m, 42f, Row(-0.02f), Row(0.12f), Row(0.22f), Row(0.27f));
            foreach (float s in new[] { -1f, 1f })
                {
                m.Bar(new Vector3(s * 0.15f, 0.26f, LowPolyCoats.Front(s * 0.15f, 0.26f, 0.022f)), new Vector3(s * 0.15f, 0.33f, LowPolyCoats.Front(s * 0.15f, 0.33f, 0.022f)), 0.045f, 0.02f, Vector3.back);
                m.Bar(new Vector3(s * 0.15f, 0.33f, LowPolyCoats.Front(s * 0.15f, 0.33f, 0.022f)), new Vector3(s * 0.14f, 0.385f, -0.02f), 0.045f, 0.02f, Vector3.up);
            }
            // 허리끈 (몸을 한 바퀴)
            LowPolyCoats.Layer(m, 0.03f, -0.05f, 0f);
        });

        /// <summary>머리띠: 앞머리 위를 두르는 띠</summary>
        public static Mesh HeadBand => L.Save("HelperHeadBand", m =>
            m.Loft(new[] { new Vector3(0f, 0.226f, 0.222f), new Vector3(0.05f, 0.224f, 0.22f), new Vector3(0.075f, 0.205f, 0.2f) },
                12, new Vector3(0f, 0.745f, 0.012f), capBottom: false));

        // 앞(-Z)을 가운데로 ±halfAngle만큼 감싸는 천
        private static void Wrap(LowPolyMesh m, float halfAngle, params Vector3[] rows)
        {
            const int n = 8;
            Vector3 At(Vector3 row, int i)
            {
                float a = Mathf.Lerp(-halfAngle, halfAngle, i / (float)n) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * row.y, row.x, -Mathf.Cos(a) * row.z);
            }
            for (int r = 0; r < rows.Length - 1; r++)
            for (int i = 0; i < n; i++)
            {
                Vector3 a = At(rows[r], i), b = At(rows[r], i + 1), c = At(rows[r + 1], i + 1), d = At(rows[r + 1], i);
                Vector3 mid = (a + b + c + d) * 0.25f;
                m.DoubleQuad(a, b, c, d, new Vector3(mid.x, 0f, mid.z));
            }
        }
    }
}
