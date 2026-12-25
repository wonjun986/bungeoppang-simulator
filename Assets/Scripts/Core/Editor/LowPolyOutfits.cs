using UnityEngine;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>손님 머리 모양·모자 메시 (손님 가운데 기준, 앞이 -Z). 비니는 LowPolyModels.CustomerBeanie</summary>
    public static class LowPolyOutfits
    {
        /// <summary>짧은 머리: 옆·뒤를 덮고 이마가 보임</summary>
        public static Mesh ShortHair => L.Save("OutfitShortHair", m =>
        {
            m.Sphere(new Vector3(0f, 0.645f, 0.035f), new Vector3(0.222f, 0.2f, 0.205f), 12, 7);
            foreach (float s in new[] { -1f, 1f }) m.Sphere(new Vector3(s * 0.186f, 0.635f, -0.065f), new Vector3(0.022f, 0.075f, 0.04f), 7, 5); // 구레나룻
        });

        /// <summary>앞머리 (비니를 쓰면 모자에 가려지는 부분이라 따로)</summary>
        public static Mesh Bangs => L.Save("OutfitBangs", m =>
        {
            foreach (float x in new[] { -0.11f, -0.04f, 0.035f, 0.11f })
                m.Sphere(new Vector3(x, 0.735f - Mathf.Abs(x) * 0.25f, -0.15f), new Vector3(0.058f, 0.05f, 0.05f), 7, 5);
        });

        /// <summary>뒷머리만 (군밤 모자 아래로 보이는 부분)</summary>
        public static Mesh NapeHair => L.Save("OutfitNapeHair", m => m.Sphere(new Vector3(0f, 0.6f, 0.032f), new Vector3(0.205f, 0.16f, 0.2f), 12, 6));

        /// <summary>긴 단발머리</summary>
        public static Mesh LongHair => L.Save("OutfitLongHair", m =>
        {
            m.Sphere(new Vector3(0f, 0.645f, 0.035f), new Vector3(0.226f, 0.2f, 0.21f), 12, 7);
            m.Loft(new[] { new Vector3(0.36f, 0.19f, 0.1f), new Vector3(0.45f, 0.225f, 0.135f), new Vector3(0.68f, 0.222f, 0.15f) }, 12, new Vector3(0f, 0f, 0.075f));
            foreach (float s in new[] { -1f, 1f }) m.Sphere(new Vector3(s * 0.195f, 0.53f, -0.04f), new Vector3(0.045f, 0.13f, 0.07f), 7, 6);
        });

        /// <summary>귀마개: 띠 + 털 뭉치</summary>
        public static Mesh EarMuffs => L.Save("OutfitEarMuffs", m =>
        {
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.PI * i / n, a1 = Mathf.PI * (i + 1) / n;
                m.Bar(new Vector3(Mathf.Cos(a0) * 0.237f, 0.62f + Mathf.Sin(a0) * 0.245f, 0.01f), new Vector3(Mathf.Cos(a1) * 0.237f, 0.62f + Mathf.Sin(a1) * 0.245f, 0.01f), 0.03f, 0.022f);
            }
            foreach (float s in new[] { -1f, 1f }) m.Sphere(new Vector3(s * 0.24f, 0.59f, -0.005f), new Vector3(0.055f, 0.085f, 0.085f), 9, 6);
        });

        /// <summary>군밤 모자: 겉감 (둥근 윗부분 + 귀덮개)</summary>
        public static Mesh TrapperHat => L.Save("OutfitTrapperHat", m =>
        {
            m.Loft(new[]
            {
                new Vector3(0f, 0.222f, 0.222f), new Vector3(0.09f, 0.215f, 0.215f), new Vector3(0.16f, 0.17f, 0.17f), new Vector3(0.2f, 0.07f, 0.07f),
            }, 12, new Vector3(0f, 0.68f, 0.005f));
            foreach (float s in new[] { -1f, 1f })
                m.Append(new LowPolyMesh().TaperBox(Vector3.zero, new Vector2(0.05f, 0.13f), new Vector2(0.05f, 0.17f), 0.24f), new Vector3(s * 0.228f, 0.47f, 0.01f), new Vector3(0f, 0f, s * 3f), Vector3.one);
        });

        /// <summary>군밤 모자 털: 이마 접은 단 + 귀덮개 안쪽</summary>
        public static Mesh TrapperFur => L.Save("OutfitTrapperFur", m =>
        {
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-62f, 62f, i / 6f) * Mathf.Deg2Rad;
                m.Sphere(new Vector3(Mathf.Sin(a) * 0.205f, 0.715f, -Mathf.Cos(a) * 0.205f), new Vector3(0.06f, 0.058f, 0.045f), 7, 5);
            }
            foreach (float s in new[] { -1f, 1f }) m.Sphere(new Vector3(s * 0.232f, 0.5f, -0.045f), new Vector3(0.045f, 0.07f, 0.06f), 7, 5);
        });
    }
}
