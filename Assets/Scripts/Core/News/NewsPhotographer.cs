using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 신문에 실을 포장마차 사진을 한 장 찍음 (손님 쪽에서, 지금 장비 그대로). 찍는 순간에만 포즈 모델(조수, 고양이)을 켜고,
    /// 그때 돌아다니던 손님·조수·고양이와 연기(눈은 빼고)는 잠깐 안 보이게 함. 게임 상태는 안 바뀜.
    /// </summary>
    public class NewsPhotographer : MonoBehaviour
    {
        [Tooltip("사진 찍는 카메라 (늘 꺼져 있고 찍을 때만 그림)")]
        [SerializeField] private Camera photoCamera;
        [Tooltip("사진에만 나오는 모델 전체 (평소에는 꺼짐)")]
        [SerializeField] private GameObject poses;
        [Tooltip("그중 손 흔드는 조수 (클리어)")]
        [SerializeField] private GameObject wavePose;
        [Tooltip("그중 인사 팻말을 든 조수 (폐업)")]
        [SerializeField] private GameObject closingPose;
        [Tooltip("그중 고양이 (친구가 됐을 때만)")]
        [SerializeField] private GameObject catPose;
        [Tooltip("단골 선물 (RegularSettings.regulars 순서, 받은 것만)")]
        [SerializeField] private GameObject[] giftPoses = new GameObject[0];
        [SerializeField] private Renderer[] catFur;
        [SerializeField] private Renderer[] catMark;
        [SerializeField] private StreetCatView streetCat;
        [SerializeField] private StallHelper helper;
        [SerializeField] private Vector2Int size = new Vector2Int(920, 496);
        [Header("흑백 사진 색")]
        [SerializeField] private Color ink = new Color(0.12f, 0.1f, 0.09f);
        [SerializeField] private Color paper = new Color(0.93f, 0.9f, 0.82f);

        /// <summary>한 장 찍기. gotGift: 몇 번째 단골의 선물을 받았는지, closing: 폐업 신문. 돌려준 그림은 받은 쪽이 지움</summary>
        public Texture2D Shoot(bool withCat, Func<int, bool> gotGift = null, bool closing = false)
        {
            if (photoCamera == null) return null;

            var hidden = new List<Renderer>();
            foreach (Customer c in FindObjectsByType<Customer>(FindObjectsInactive.Exclude)) Hide(c.gameObject, hidden);
            foreach (ParticleSystem p in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            {
                if (p.GetComponentInParent<SnowFall>() == null) Hide(p.gameObject, hidden);
            }
            if (helper != null) Hide(helper.gameObject, hidden); // 돈을 주우러 앞에 나와 있을 수 있음
            if (streetCat != null)
            {
                Hide(streetCat.gameObject, hidden);
                if (withCat) streetCat.Paint(catFur, catMark);
            }
            if (wavePose != null) wavePose.SetActive(!closing);
            if (closingPose != null) closingPose.SetActive(closing);
            if (catPose != null) catPose.SetActive(withCat);
            for (int i = 0; i < giftPoses.Length; i++) giftPoses[i].SetActive(gotGift != null && gotGift(i));
            if (poses != null) poses.SetActive(true);

            RenderTexture target = RenderTexture.GetTemporary(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            photoCamera.targetTexture = target;
            photoCamera.Render();
            photoCamera.targetTexture = null;

            if (poses != null) poses.SetActive(false);
            foreach (Renderer r in hidden)
            {
                if (r != null) r.forceRenderingOff = false;
            }

            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            var photo = new Texture2D(size.x, size.y, TextureFormat.RGB24, false) { name = "NewsPhoto", wrapMode = TextureWrapMode.Clamp };
            photo.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            Develop(photo);
            return photo;
        }

        private static void Hide(GameObject root, List<Renderer> hidden)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.forceRenderingOff) continue;
                r.forceRenderingOff = true;
                hidden.Add(r);
            }
        }

        // 흑백으로: 가장 어두운 1% ~ 가장 밝은 1%를 잉크 ~ 종이 색으로 펴서, 밤에 찍어도 잘 보이게
        private void Develop(Texture2D photo)
        {
            Color32[] px = photo.GetPixels32();
            var count = new int[256];
            foreach (Color32 c in px) count[Gray(c)]++;
            int low = Percentile(count, px.Length / 100), high = Percentile(count, px.Length - px.Length / 100);
            var tone = new Color32[256];
            for (int i = 0; i < 256; i++)
            {
                float t = Mathf.Clamp01((i - low) / (float)Mathf.Max(1, high - low));
                tone[i] = Color.Lerp(ink, paper, Mathf.Pow(t, 0.85f));
            }
            for (int i = 0; i < px.Length; i++) px[i] = tone[Gray(px[i])];
            photo.SetPixels32(px);
            photo.Apply(false);
        }

        private static int Gray(Color32 c) => (c.r * 77 + c.g * 150 + c.b * 29) >> 8;

        private static int Percentile(int[] count, int at)
        {
            int sum = 0;
            for (int i = 0; i < count.Length; i++)
            {
                sum += count[i];
                if (sum >= at) return i;
            }
            return count.Length - 1;
        }
    }
}
