using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님의 시각 표현. Customer의 getter만 읽음.
    /// - 외투 색이 인내심에 따라 파랑 → 빨강, 떠날 때 다 받았으면 초록, 못 받았으면 빨강
    /// - 황금 붕어빵을 받으면 깜짝 놀라 폴짝폴짝 뜀
    /// - 진상 손님: 웃는 입 대신 뾰로통한 입, 머리 옆에 화남 표시(두근두근 커졌다 작아짐)
    /// - (선택) orderAnchor·patienceBar를 연결하면 3D 주문 아이콘·인내심 막대도 그림 (예전 임시 표시).
    ///   지금 프리팹은 연결 안 함: 주문 말풍선·인내심은 GameUI(WorldMarkersView)가 화면에 그림 (T19)
    /// </summary>
    public class CustomerView : MonoBehaviour
    {
        /// <summary>손님마다 무작위로 고르는 색 (모자·장갑, 목도리, 바지 등). 같은 그룹은 같은 색</summary>
        [Serializable]
        public class TintGroup
        {
            public Renderer[] renderers;
            public Color[] colors;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Customer customer;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Transform orderAnchor;
        [SerializeField] private Transform patienceBar;
        [SerializeField] private Renderer patienceBarRenderer;
        [Header("표정 (없어도 됨)")]
        [SerializeField] private GameObject smile;
        [Tooltip("진상 손님일 때 웃는 입 대신")]
        [SerializeField] private GameObject frown;
        [Tooltip("진상 손님 화남 표시 (기다리는 동안, 화나서 떠날 때)")]
        [SerializeField] private Transform angerMark;

        [Header("색")]
        [SerializeField] private Color calmColor = new Color(0.6f, 0.75f, 0.95f);
        [SerializeField] private Color angryColor = new Color(0.95f, 0.35f, 0.3f);
        [SerializeField] private Color happyColor = new Color(0.45f, 0.85f, 0.45f);
        [SerializeField] private Color redBeanColor = new Color(0.35f, 0.12f, 0.1f);
        [SerializeField] private Color custardColor = new Color(1f, 0.88f, 0.45f);
        [SerializeField] private Color sweetPotatoColor = new Color(0.6f, 0.35f, 0.65f);

        [Header("황금 붕어빵을 받았을 때 폴짝")]
        [SerializeField] private float hopHeight = 0.22f;
        [SerializeField] private float hopSeconds = 0.9f;
        [SerializeField] private int hopCount = 3;

        [Header("손님마다 다른 색")]
        [SerializeField] private TintGroup[] randomTints;

        [Header("주문 아이콘")]
        [SerializeField] private float iconSpacing = 0.3f;
        [SerializeField] private float iconSize = 0.22f;

        private struct Icon
        {
            public GameObject go;
            public FillingType filling;
            public int indexInType; // 같은 속 중 몇 번째인지
        }

        private readonly List<Icon> icons = new List<Icon>();
        private bool iconsBuilt;
        private Vector3 barBaseScale;
        private Vector3 angerBaseScale = Vector3.one;
        private Vector3 angerPivot;
        private MaterialPropertyBlock block;
        private float hopTime = -1f; // 0 이상이면 뛰는 중
        private float hopBaseY;

        private void Awake()
        {
            if (customer == null) customer = GetComponentInParent<Customer>();
            if (patienceBar != null) barBaseScale = patienceBar.localScale;
            if (angerMark != null)
            {
                angerBaseScale = angerMark.localScale;
                // 메시가 머리 옆에 있어서, 그 자리를 중심으로 커졌다 작아지게
                var mf = angerMark.GetComponent<MeshFilter>();
                angerPivot = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
            }
            block = new MaterialPropertyBlock();
            ApplyRandomTints();
            if (customer != null) customer.Served += OnServed;
        }

        private void OnDestroy()
        {
            if (customer != null) customer.Served -= OnServed;
        }

        private void OnServed(Customer c, BungeoppangData data, int price)
        {
            if (!data.golden) return;
            if (hopTime < 0f) hopBaseY = customer.transform.position.y;
            hopTime = 0f;
        }

        private void UpdateHop()
        {
            if (hopTime < 0f) return;
            hopTime += Time.deltaTime;
            float k = Mathf.Clamp01(hopTime / Mathf.Max(0.01f, hopSeconds));
            Vector3 p = customer.transform.position;
            p.y = hopBaseY + hopHeight * Mathf.Abs(Mathf.Sin(k * Mathf.PI * hopCount));
            if (k >= 1f)
            {
                p.y = hopBaseY;
                hopTime = -1f;
            }
            customer.transform.position = p;
        }

        private void ApplyRandomTints()
        {
            if (randomTints == null) return;
            foreach (TintGroup g in randomTints)
            {
                if (g == null || g.colors == null || g.colors.Length == 0 || g.renderers == null) continue;
                Color c = g.colors[UnityEngine.Random.Range(0, g.colors.Length)];
                foreach (Renderer r in g.renderers)
                {
                    if (r != null) SetColor(r, c);
                }
            }
        }

        private void LateUpdate()
        {
            if (customer == null || customer.Order == null) return;
            if (!iconsBuilt) BuildIcons();

            UpdateIcons();
            UpdateColors();
            UpdateFace();
            UpdateHop();
        }

        private void UpdateFace()
        {
            bool picky = customer.IsPicky;
            if (smile != null && smile.activeSelf == picky) smile.SetActive(!picky);
            if (frown != null && frown.activeSelf != picky) frown.SetActive(picky);
            if (angerMark == null) return;
            bool angry = picky && (customer.State == CustomerState.Waiting ||
                                   (customer.Result != null && !customer.Result.completed && !customer.Result.dismissed));
            if (angerMark.gameObject.activeSelf != angry) angerMark.gameObject.SetActive(angry);
            if (!angry) return;
            // 인내심이 줄수록 빨리 두근거림
            float speed = Mathf.Lerp(9f, 4f, customer.Patience);
            float k = 1f + 0.18f * Mathf.Abs(Mathf.Sin(Time.time * speed));
            angerMark.localScale = angerBaseScale * k;
            angerMark.localPosition = angerPivot * (1f - k); // 메시 가운데(angerPivot)가 제자리에 있게
        }

        private void BuildIcons()
        {
            iconsBuilt = true;
            if (orderAnchor == null) return;

            Order order = customer.Order;
            int total = order.TotalRequested;
            int n = 0;
            foreach (FillingType f in Order.AllFillings)
            {
                for (int i = 0; i < order.Requested(f); i++, n++)
                {
                    GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(go.GetComponent<Collider>());
                    go.name = $"OrderIcon_{f}_{i}";
                    go.transform.SetParent(orderAnchor, false);
                    go.transform.localPosition = new Vector3((n - (total - 1) * 0.5f) * iconSpacing, 0f, 0f);
                    go.transform.localScale = Vector3.one * iconSize;
                    var r = go.GetComponent<Renderer>();
                    if (bodyRenderer != null) r.sharedMaterial = bodyRenderer.sharedMaterial;
                    SetColor(r, f == FillingType.RedBean ? redBeanColor : f == FillingType.Custard ? custardColor : sweetPotatoColor);
                    icons.Add(new Icon { go = go, filling = f, indexInType = i });
                }
            }
        }

        private void UpdateIcons()
        {
            foreach (Icon icon in icons)
            {
                bool show = customer.State == CustomerState.Waiting &&
                            icon.indexInType >= customer.Order.Served(icon.filling);
                if (icon.go.activeSelf != show) icon.go.SetActive(show);
            }
        }

        private void UpdateColors()
        {
            Color body;
            if (customer.State == CustomerState.Leaving)
                body = customer.Result != null && (customer.Result.completed || customer.Result.dismissed) ? happyColor : angryColor;
            else
                body = Color.Lerp(angryColor, calmColor, customer.Patience);

            if (bodyRenderer != null) SetColor(bodyRenderer, body);

            if (patienceBar != null)
            {
                bool show = customer.State == CustomerState.Waiting;
                patienceBar.gameObject.SetActive(show);
                patienceBar.localScale = new Vector3(barBaseScale.x * customer.Patience, barBaseScale.y, barBaseScale.z);
                if (patienceBarRenderer != null)
                    SetColor(patienceBarRenderer, Color.Lerp(angryColor, happyColor, customer.Patience));
            }
        }

        private void SetColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }
    }
}
