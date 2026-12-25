using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 단골이 마지막 날 준 선물을 눈앞에 잠깐 보여줌 (화면 아래 가운데에서 톡 튀어나와 천천히 돌다가 사라짐). Regulars의 이벤트만 읽음.
    /// 조준점과 틀을 안 가리게 아래쪽에 작게, Collider 없음
    /// </summary>
    public class RegularGiftView : MonoBehaviour
    {
        [SerializeField] private Regulars regulars;
        [Tooltip("선물 모델 (RegularSettings.regulars와 같은 순서). 평소에는 꺼짐")]
        [SerializeField] private GameObject[] gifts;
        [Tooltip("보이는 곳: 화면 가로·세로 비율, 카메라에서 떨어진 거리")]
        [SerializeField] private Vector3 viewPoint = new Vector3(0.5f, 0.27f, 0.75f);
        [SerializeField] private float showSeconds = 4.5f;
        [SerializeField] private float spinSpeed = 70f;
        [SerializeField] private float size = 0.3f;

        private GameObject shown;
        private float age;
        private Camera cam;

        private void OnEnable()
        {
            if (regulars != null) regulars.GiftGiven += OnGiftGiven;
        }

        private void OnDisable()
        {
            if (regulars != null) regulars.GiftGiven -= OnGiftGiven;
        }

        private void OnGiftGiven(RegularState s)
        {
            if (shown != null) shown.SetActive(false);
            shown = s.Index < gifts.Length ? gifts[s.Index] : null;
            age = 0f;
            if (shown == null) return;
            shown.SetActive(true);
            Place();
        }

        private void LateUpdate()
        {
            if (shown == null) return;
            age += Time.deltaTime;
            if (age < showSeconds)
            {
                Place();
                return;
            }
            shown.SetActive(false);
            shown = null;
        }

        private void Place()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            float pop = Mathf.Clamp01(age / 0.35f), away = Mathf.Clamp01((showSeconds - age) / 0.25f);
            float k = (1f + 0.25f * Mathf.Sin(pop * Mathf.PI)) * Mathf.SmoothStep(0f, 1f, pop) * away;
            Transform t = shown.transform;
            t.position = cam.ViewportToWorldPoint(viewPoint) + cam.transform.up * (0.012f * Mathf.Sin(age * 3f));
            t.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y + Mathf.Sin(age * spinSpeed * Mathf.Deg2Rad) * 35f, 0f);
            t.localScale = Vector3.one * (size * Mathf.Max(0.001f, k));
        }
    }
}
