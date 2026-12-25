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
            // (높이, 가로 반지름, 앞뒤 반지름). CustomerBody보다 조금 바깥
            Wrap(m, 78f, new Vector3(-0.56f, 0.35f, 0.27f), new Vector3(-0.42f, 0.335f, 0.255f), new Vector3(-0.2f, 0.315f, 0.24f), new Vector3(-0.02f, 0.305f, 0.235f));
            Wrap(m, 42f, new Vector3(-0.02f, 0.305f, 0.235f), new Vector3(0.22f, 0.295f, 0.226f), new Vector3(0.27f, 0.275f, 0.215f));
            foreach (float s in new[] { -1f, 1f })
                m.Bar(new Vector3(s * 0.16f, 0.26f, -0.2f), new Vector3(s * 0.13f, 0.4f, -0.09f), 0.045f, 0.02f, Vector3.back);
            // 허리끈 (몸을 한 바퀴)
            m.Loft(new[] { new Vector3(-0.05f, 0.312f, 0.242f), new Vector3(0f, 0.31f, 0.24f) }, 14, Vector3.zero, capBottom: false, capTop: false);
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
