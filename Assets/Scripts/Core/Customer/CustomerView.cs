using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님의 시각 표현 (색·표정). Customer의 getter만 읽음. 걷기·몸짓은 CustomerMotion.
    /// - 손님마다 머리 모양·모자, 외투(코트·패딩·떡볶이 코트)와 외투 색, 몸 폭을 무작위로 고름
    /// - 외투 색이 인내심에 따라 원래 색 → 빨강, 떠날 때 다 받았으면 초록, 못 받았으면 빨강
    /// - 단골손님: 정해진 모습 (regularLooks)
    /// - 진상 손님, 화나서 떠나는 손님: 웃는 얼굴 대신 찡그린 얼굴
    /// - 진상 손님: 머리 옆에 화남 표시(두근두근 커졌다 작아짐)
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
        [Tooltip("몸통과 같은 색으로 칠할 것 (소매, 다른 외투)")]
        [SerializeField] private Renderer[] coatRenderers = new Renderer[0];
        [SerializeField] private Transform orderAnchor;
        [SerializeField] private Transform patienceBar;
        [SerializeField] private Renderer patienceBarRenderer;
        [Header("표정 (없어도 됨)")]
        [SerializeField] private GameObject smile;
        [Tooltip("진상 손님이거나 화나서 떠날 때 웃는 얼굴 대신")]
        [SerializeField] private GameObject frown;
        [Tooltip("진상 손님 화남 표시 (기다리는 동안, 화나서 떠날 때)")]
        [SerializeField] private Transform angerMark;

        /// <summary>머리 모양 한 벌 (모자·머리카락). 손님마다 하나를 무작위로 켬</summary>
        [Serializable]
        public class Outfit
        {
            public GameObject[] parts;
        }

        /// <summary>외투 한 벌</summary>
        [Serializable]
        public class Coat
        {
            public GameObject[] parts;
            [Tooltip("어깨 자리 (가운데에서 옆으로). 두꺼운 옷은 더 바깥")]
            public float shoulderX = 0.28f;
        }

        [Header("외투와 체형")]
        [Tooltip("외투 종류. 손님마다 하나를 무작위로 입음")]
        [SerializeField] private Coat[] coats = new Coat[0];
        [Tooltip("몸 폭만큼 늘일 것 (몸통과 몸에 붙은 것)")]
        [SerializeField] private Transform figure;
        [SerializeField] private Transform armL;
        [SerializeField] private Transform armR;

        [Header("옷차림")]
        [SerializeField] private Outfit[] outfits = new Outfit[0];
        [Tooltip("외투 색 (인내심이 가득일 때). 손님마다 하나. 비우면 calmColor")]
        [SerializeField] private Color[] coatColors = new Color[0];

        /// <summary>단골손님 한 명의 모습</summary>
        [Serializable]
        public class RegularOutfit
        {
            [Tooltip("입을 외투 (coats 순서)")]
            public int coat;
            [Tooltip("켤 것 (머리, 안경, 가방 등)")]
            public GameObject[] parts;
            [Tooltip("끌 것 (목도리, 단추 등)")]
            public GameObject[] hide;
            [Tooltip("randomTints와 같은 순서 (모자·장갑, 목도리, 머리, 바지)")]
            public Color[] tints;
        }

        [Tooltip("단골손님 모습 (RegularLook 순서). 외투 색은 RegularProfile.color")]
        [SerializeField] private RegularOutfit[] regularLooks = new RegularOutfit[0];

        [Header("색")]
        [SerializeField] private Color calmColor = new Color(0.6f, 0.75f, 0.95f);
        [SerializeField] private Color angryColor = new Color(0.95f, 0.35f, 0.3f);
        [SerializeField] private Color happyColor = new Color(0.45f, 0.85f, 0.45f);
        [SerializeField] private Color redBeanColor = new Color(0.35f, 0.12f, 0.1f);
        [SerializeField] private Color custardColor = new Color(1f, 0.88f, 0.45f);
        [SerializeField] private Color sweetPotatoColor = new Color(0.6f, 0.35f, 0.65f);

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
            PickOutfit();
            ApplyRandomTints();
        }

        private void Start()
        {
            if (customer != null && customer.Regular != null) DressRegular(customer.Regular);
        }

        // 무작위로 고른 옷차림을 벗기고 단골의 모습으로
        private void DressRegular(RegularProfile who)
        {
            calmColor = who.color;
            if ((int)who.look >= regularLooks.Length) return;
            RegularOutfit look = regularLooks[(int)who.look];
            foreach (Outfit o in outfits)
            {
                foreach (GameObject part in o.parts) part.SetActive(false);
            }
            WearCoat(look.coat, who.width);
            foreach (GameObject part in look.hide) part.SetActive(false);
            foreach (GameObject part in look.parts) part.SetActive(true);
            for (int i = 0; i < look.tints.Length && i < randomTints.Length; i++)
            {
                foreach (Renderer r in randomTints[i].renderers) SetColor(r, look.tints[i]);
            }
        }

        /// <summary>이 손님의 외투 색 (후기 프로필)</summary>
        public Color CoatColor => calmColor;

        private static int lastCoat = -1, lastOutfit = -1, lastKind = -1;

        private void PickOutfit()
        {
            if (coatColors.Length > 0) calmColor = coatColors[lastCoat = PickOther(lastCoat, coatColors.Length)];
            if (coats.Length > 0)
            {
                Vector2 width = customer != null && customer.Settings != null ? customer.Settings.bodyWidth : Vector2.one;
                WearCoat(lastKind = PickOther(lastKind, coats.Length), UnityEngine.Random.Range(width.x, width.y));
            }
            int pick = outfits.Length > 0 ? lastOutfit = PickOther(lastOutfit, outfits.Length) : -1;
            for (int i = 0; i < outfits.Length; i++)
            {
                if (i == pick) continue;
                foreach (GameObject part in outfits[i].parts) part.SetActive(false);
            }
            if (pick < 0) return;
            foreach (GameObject part in outfits[pick].parts) part.SetActive(true); // 두 벌에 같이 쓰는 것
        }

        // 외투를 입고 몸 폭을 맞춤. 관절은 CustomerMotion이 돌리기만 하므로 어깨 자리는 여기서 옮겨도 됨
        private void WearCoat(int kind, float width)
        {
            if (kind < 0 || kind >= coats.Length) return;
            for (int i = 0; i < coats.Length; i++)
            {
                if (i == kind) continue;
                foreach (GameObject part in coats[i].parts) part.SetActive(false);
            }
            foreach (GameObject part in coats[kind].parts) part.SetActive(true);
            if (figure == null || armL == null || armR == null) return;
            figure.localScale = new Vector3(width, 1f, 1f + (width - 1f) * 1.2f); // 통통하면 배가 조금 더 나옴
            float x = coats[kind].shoulderX * width, thick = 1f + (width - 1f) * 0.6f;
            armL.localPosition = new Vector3(-x, armL.localPosition.y, 0f);
            armR.localPosition = new Vector3(x, armR.localPosition.y, 0f);
            armL.localScale = armR.localScale = new Vector3(thick, 1f, thick);
        }

        // 바로 앞 손님과 안 겹치게 고름
        private static int PickOther(int last, int count)
        {
            if (count < 2 || last < 0 || last >= count) return UnityEngine.Random.Range(0, count);
            return (last + UnityEngine.Random.Range(1, count)) % count;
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
        }

        private void UpdateFace()
        {
            bool picky = customer.IsPicky;
            bool leftAngry = customer.Result != null && !customer.Result.completed && !customer.Result.dismissed;
            bool upset = picky || leftAngry;
            if (smile != null && smile.activeSelf == upset) smile.SetActive(!upset);
            if (frown != null && frown.activeSelf != upset) frown.SetActive(upset);
            if (angerMark == null) return;
            bool angry = picky && (customer.State == CustomerState.Waiting || leftAngry);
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
                body = Color.Lerp(angryColor, calmColor, Mathf.InverseLerp(0f, 0.7f, customer.Patience)); // 넉넉할 때는 제 색

            if (bodyRenderer != null) SetColor(bodyRenderer, body);
            foreach (Renderer r in coatRenderers) SetColor(r, body);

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
