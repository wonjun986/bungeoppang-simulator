using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using S = BungeoppangSim.Core.EditorTools.LowPolyShapes;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>손님 모자·귀마개·목도리 메시 (손님 가운데 기준, 앞이 -Z). 머리카락은 LowPolyHair</summary>
    internal static class LowPolyOutfits
    {
        private static readonly float[] Sides = { -1f, 1f };
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---- 털모자 ----
        private static readonly Vector3 HatCenter = new Vector3(0f, 0.675f, 0.012f);

        /// <summary>골지로 짠 털모자와 접은 단</summary>
        public static Mesh Beanie => L.Save("CustomerBeanie", m =>
        {
            S.Ribbed(m, HatCenter, 16, 0.035f, true, V(0.02f, 0.238f, 0.24f), V(0.06f, 0.24f, 0.242f), V(0.105f, 0.224f, 0.228f), V(0.145f, 0.187f, 0.191f), V(0.178f, 0.125f, 0.128f), V(0.195f, 0.045f, 0.046f));
            S.Ribbed(m, HatCenter, 24, 0.035f, false, V(-0.014f, 0.226f, 0.23f), V(-0.01f, 0.248f, 0.252f), V(0.022f, 0.258f, 0.262f), V(0.054f, 0.25f, 0.254f), V(0.06f, 0.226f, 0.23f));
        });

        /// <summary>방울과 모자에 짜 넣은 줄무늬</summary>
        public static Mesh BeanieTrim => L.Save("OutfitBeanieTrim", m =>
        {
            S.Blob(m, V(0f, 0.922f, 0.008f), Vector3.one * 0.074f, new System.Random(5), 0.11f);
            S.Ribbed(m, HatCenter, 16, 0.035f, false, V(0.078f, 0.2375f, 0.24f), V(0.105f, 0.227f, 0.231f), V(0.112f, 0.2205f, 0.2245f));
        });

        // ---- 귀마개 ----
        /// <summary>귀마개: 띠 + 털 뭉치</summary>
        public static Mesh EarMuffs => L.Save("OutfitEarMuffs", m =>
        {
            const int n = 14;
            var path = new Vector3[n + 1];
            var radii = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(4f, 176f, i / (float)n) * Mathf.Deg2Rad;
                path[i] = V(Mathf.Cos(a) * 0.244f, 0.62f + Mathf.Sin(a) * 0.248f, 0.008f);
                radii[i] = 0.014f + 0.005f * Mathf.Sin(a);
            }
            S.Tube(m, path, radii, 7);
            var rng = new System.Random(11);
            foreach (float s in Sides)
            {
                S.Blob(m, V(s * 0.252f, 0.592f, -0.002f), V(0.056f, 0.082f, 0.082f), rng, 0.08f);
                m.Append(new LowPolyMesh().Cylinder(Vector3.zero, 0.05f, 0.03f, 10), V(s * 0.222f, 0.592f, -0.002f), V(0f, 0f, 90f), Vector3.one);
            }
        });

        // ---- 군밤 모자 ----
        // 귀덮개: 귀 앞뒤를 감싸며 내려오고 끝이 둥긂. 각도 90 = 귀
        private static Vector3 Flap(float side, float u, float t, float lift)
        {
            float w = 27f * Mathf.Sqrt(1f - 0.7f * t * t), a = side * (84f + u * w) * Mathf.Deg2Rad, r = 0.236f + 0.012f * Mathf.Sin(t * Mathf.PI) + lift;
            return V(Mathf.Sin(a) * r, Mathf.Lerp(0.72f, 0.435f, t) + 0.02f * u * u * t, 0.008f - Mathf.Cos(a) * r);
        }

        /// <summary>군밤 모자: 겉감 (여섯 쪽을 이은 윗부분 + 귀덮개)</summary>
        public static Mesh TrapperHat => L.Save("OutfitTrapperHat", m =>
        {
            Vector3 c = V(0f, 0.68f, 0.008f);
            m.Loft(new[] { V(0f, 0.236f, 0.236f), V(0.07f, 0.236f, 0.236f), V(0.125f, 0.21f, 0.21f), V(0.168f, 0.155f, 0.155f), V(0.19f, 0.06f, 0.06f) }, 18, c);
            for (int i = 0; i < 6; i++) // 이음새
            {
                float a = (30f + i * 60f) * Mathf.Deg2Rad;
                Vector3 At(float y, float r) => c + V(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r);
                m.Ridge(new[] { At(0.06f, 0.235f), At(0.125f, 0.208f), At(0.168f, 0.153f), At(0.19f, 0.06f), At(0.192f, 0f) }, 0.014f, 0.006f, V(Mathf.Sin(a) * 0.6f, 0.8f, -Mathf.Cos(a) * 0.6f), 0.7f);
            }
            m.Sphere(c + Vector3.up * 0.194f, V(0.022f, 0.012f, 0.022f), 8, 4);
            foreach (float s in Sides) S.Sheet(m, 6, 5, 0.022f, (i, j) => Flap(s, (i / 6f * 2f - 1f) * s, j / 5f, 0.004f));
        });

        /// <summary>군밤 모자 털: 이마 접은 단, 귀덮개 안쪽, 턱 끈의 방울</summary>
        public static Mesh TrapperFur => L.Save("OutfitTrapperFur", m =>
        {
            var rng = new System.Random(21);
            // 마디마다 굵기가 다른 관이라 털이 복슬복슬해 보임
            void Fluff(System.Collections.Generic.IList<Vector3> path, float thick, float ends, Vector3 up)
            {
                var radii = new float[path.Count];
                for (int i = 0; i < radii.Length; i++) radii[i] = thick * (i % 2 == 0 ? 1f : 0.84f) * (i == 0 || i == radii.Length - 1 ? ends : 1f) * Mathf.Lerp(0.95f, 1.05f, (float)rng.NextDouble());
                S.Tube(m, path, radii, 8, up, capStart: true);
            }
            var brim = new Vector3[25];
            for (int i = 0; i < brim.Length; i++)
            {
                float a = Mathf.Lerp(-72f, 72f, i / 24f) * Mathf.Deg2Rad;
                brim[i] = V(Mathf.Sin(a) * 0.226f, 0.727f, 0.004f - Mathf.Cos(a) * 0.226f);
            }
            Fluff(brim, 0.05f, 0.7f, Vector3.up);
            foreach (float s in Sides)
            {
                var rim = new Vector3[19]; // 귀덮개 앞쪽 가장자리를 따라 내려와서 밑을 돎
                for (int i = 0; i < rim.Length; i++)
                {
                    float k = i / 18f;
                    rim[i] = k < 0.6f ? Flap(s, -1f, Mathf.Lerp(0.1f, 0.82f, k / 0.6f), -0.004f) : Flap(s, -Mathf.Cos((k - 0.6f) / 0.4f * Mathf.PI), Mathf.Lerp(0.82f, 1.02f, Mathf.Sin((k - 0.6f) / 0.4f * Mathf.PI)), -0.004f);
                }
                Fluff(rim, 0.026f, 0.6f, V(s, 0f, 0f));
                m.Bar(V(s * 0.232f, 0.43f, -0.02f), V(s * 0.226f, 0.372f, -0.06f), 0.008f, 0.008f);
                S.Blob(m, V(s * 0.226f, 0.362f, -0.066f), Vector3.one * 0.02f, rng, 0.1f);
            }
        });

        // ---- 목도리 ----
        // 코트 앞으로 늘어진 두 자락. which 0 = 긴 쪽(위), 1 = 짧은 쪽
        private static Vector3 Tail(int which, float u, float t, float lift = 0f)
        {
            float x = which == 0 ? Mathf.Lerp(0.082f, 0.108f, t) : Mathf.Lerp(0.05f, -0.004f, t), y = which == 0 ? Mathf.Lerp(0.35f, 0.045f, t) : Mathf.Lerp(0.345f, 0.15f, t);
            float px = x + u * (which == 0 ? 0.1f : 0.088f);
            return V(px, y, LowPolyCoats.Front(px, y, (which == 0 ? 0.066f : 0.052f) + 0.005f * Mathf.Sin(t * 8f + which * 2f) + lift));
        }

        /// <summary>두 번 감은 털목도리, 매듭, 늘어진 자락과 술</summary>
        public static Mesh Scarf => L.Save("CustomerScarf", m =>
        {
            S.Hoop(m, V(0f, 0.352f, 0f), 0.176f, 0.152f, 0.05f, 0.012f, 32, 8, 0.07f);
            S.Hoop(m, V(0f, 0.41f, 0f), 0.158f, 0.136f, 0.043f, 0.02f, 32, 8, 0.07f);
            m.Sphere(V(0.075f, 0.345f, -0.206f), V(0.054f, 0.045f, 0.034f), 10, 7);
            for (int w = 0; w < 2; w++)
            {
                int which = w;
                S.Sheet(m, 4, 7, 0.016f, (i, j) => Tail(which, i / 4f - 0.5f, j / 7f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 p = Tail(which, i / 5f - 0.4f, 1f, -0.006f);
                    m.Bar(p + Vector3.up * 0.006f, p + V(0.003f * (i - 2), -0.038f, 0f), 0.013f, 0.01f, Vector3.back);
                }
            }
        });

        /// <summary>목도리 자락의 줄무늬</summary>
        public static Mesh ScarfStripes => L.Save("OutfitScarfStripes", m =>
        {
            foreach ((int which, float from, float to) in new[] { (0, 0.66f, 0.73f), (0, 0.8f, 0.87f), (1, 0.6f, 0.71f) })
                S.Sheet(m, 4, 1, 0.012f, (i, j) => Tail(which, (i / 4f - 0.5f) * 1.03f, Mathf.Lerp(from, to, j), 0.004f));
        });
    }
}
