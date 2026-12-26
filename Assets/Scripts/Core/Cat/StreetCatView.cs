using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 길고양이 모습. StreetCat의 getter만 읽음.
    /// 뛰어오르기·내려가기, 꼬리 살랑, 고개 갸웃, 먹을 때 고개 끄덕 + 앞발에 든 붕어빵이 점점 작아짐, 먹고 나면 기분 좋게 들썩.
    /// 털 색은 게임마다 하나를 무작위로 고름 (늘 같은 고양이가 옴). 집에 데려온 뒤에는 목걸이를 함.
    /// </summary>
    public class StreetCatView : MonoBehaviour, ISaved
    {
        [Serializable]
        public class Coat
        {
            public Color fur = Color.white;
            public Color mark = Color.black;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private StreetCat cat;
        [Tooltip("움직이는 모델 전체 (없을 때는 꺼짐)")]
        [SerializeField] private Transform model;
        [SerializeField] private Transform head;
        [SerializeField] private Transform tail;
        [Tooltip("먹는 붕어빵 (먹을 때만 보임)")]
        [SerializeField] private Transform snack;
        [SerializeField] private Renderer[] furRenderers;
        [SerializeField] private Renderer[] markRenderers;
        [SerializeField] private Coat[] coats;
        [Tooltip("뛰어오르기 시작하는 곳 (앉는 자리 기준)")]
        [SerializeField] private Vector3 groundOffset = new Vector3(0f, -1f, 0.95f);
        [SerializeField] private float hopArc = 0.45f;
        [Header("데려온 뒤 (없어도 됨)")]
        [SerializeField] private CatFriend friend;
        [SerializeField] private GameObject collar;

        private readonly Gradient bakedColor = DonenessColors.CreateDefault();
        private const float MaxDoneness = 1.5f;
        private CatState lastState = CatState.Away;
        private float stateTime;
        private Vector3 snackScale;
        private MaterialPropertyBlock block;
        private Coat coat; // 이번 게임 고양이

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (coats != null && coats.Length > 0) coat = coats[UnityEngine.Random.Range(0, coats.Length)];
            Paint(furRenderers, markRenderers);
            if (collar != null) collar.SetActive(false);
            snackScale = snack.localScale;
            snack.gameObject.SetActive(false);
            model.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (cat.State != lastState)
            {
                if (cat.State == CatState.Arriving && collar != null) collar.SetActive(friend != null && friend.LivesAtHome);
                if (cat.State == CatState.Eating) SetColor(snack.GetComponentInChildren<Renderer>(), bakedColor.Evaluate(cat.Snack.frontDoneness / MaxDoneness));
                lastState = cat.State;
                stateTime = 0f;
            }
            stateTime += Time.deltaTime;

            bool shown = cat.State != CatState.Away;
            if (model.gameObject.activeSelf != shown) model.gameObject.SetActive(shown);
            if (!shown) return;

            bool eating = cat.State == CatState.Eating;
            float k = cat.OnCounter01;
            Vector3 p = Vector3.Lerp(groundOffset, Vector3.zero, k) + Vector3.up * (hopArc * Mathf.Sin(k * Mathf.PI));
            if (eating) p.y += 0.02f * Mathf.Abs(Mathf.Sin(stateTime * 9f)); // 신나서 들썩
            model.localPosition = p;

            float t = Time.time;
            tail.localEulerAngles = new Vector3(0f, 14f * Mathf.Sin(t * (eating ? 9f : 2.6f)), 6f * Mathf.Sin(t * 1.7f));
            head.localEulerAngles = eating
                ? new Vector3(-22f - 12f * Mathf.Sin(stateTime * 14f), 0f, 0f) // 앞(-Z)으로 숙임
                : new Vector3(0f, 10f * Mathf.Sin(t * 0.9f), 9f * Mathf.Sin(t * 1.3f));

            if (snack.gameObject.activeSelf != eating) snack.gameObject.SetActive(eating);
            if (eating) snack.localScale = snackScale * Mathf.Clamp01(1f - stateTime / Mathf.Max(0.01f, cat.Settings.eatSeconds) * 0.9f);
        }

        // 이어서 해도 같은 고양이
        void ISaved.Save(SaveData d) => d.catCoat = Array.IndexOf(coats, coat);

        void ISaved.Load(SaveData d)
        {
            if (d.catCoat < 0 || d.catCoat >= coats.Length) return;
            coat = coats[d.catCoat];
            Paint(furRenderers, markRenderers);
        }

        /// <summary>이 고양이의 털 색으로 칠함 (집에 있는 고양이 모델도 같은 색으로)</summary>
        public void Paint(Renderer[] fur, Renderer[] mark)
        {
            if (coat == null) return;
            foreach (Renderer r in fur) SetColor(r, coat.fur);
            foreach (Renderer r in mark) SetColor(r, coat.mark);
        }

        private void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }
    }
}
