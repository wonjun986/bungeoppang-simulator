using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>손님·가격 조정 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Customer Settings)</summary>
    [CreateAssetMenu(fileName = "CustomerSettings", menuName = "Bungeoppang/Customer Settings")]
    public class CustomerSettings : ScriptableObject
    {
        [Header("주문")]
        public int minOrder = 1;
        public int maxOrder = 3;

        [Header("인내심")]
        [Tooltip("인내심 1 → 0까지 걸리는 초")]
        public float patienceSeconds = 45f;

        [Header("등장")]
        public float firstSpawnDelay = 1f;
        public float spawnIntervalMin = 4f;
        public float spawnIntervalMax = 9f;
        [Tooltip("떠날 때 자리에서 사라지기까지 걸리는 초 (반응 표시용)")]
        public float leaveDelay = 1.2f;

        [Header("가격")]
        public int basePrice = 1000;
        [Tooltip("가격을 이 단위로 반올림")]
        public int roundTo = 10;

        [Header("품질 배율 (앞뒤 중 더 나쁜 면 기준)")]
        public float perfectMultiplier = 1f;
        public float overcookedMultiplier = 0.8f;
        public float undercookedMultiplier = 0.5f;
        public float burntMultiplier = 0.3f;
        public float coldMultiplier = 0.7f;
        public float overflowMultiplier = 0.9f;

        [Header("팁 (주문을 다 받았을 때만)")]
        [Tooltip("인내심이 이 값 이상 남아 있으면 팁")]
        [Range(0f, 1f)] public float tipPatienceThreshold = 0.5f;
        [Tooltip("받은 금액 대비 팁 비율")]
        public float tipRate = 0.1f;

        public float CookMultiplier(CookLevel level)
        {
            switch (level)
            {
                case CookLevel.Perfect: return perfectMultiplier;
                case CookLevel.Overcooked: return overcookedMultiplier;
                case CookLevel.Undercooked: return undercookedMultiplier;
                default: return burntMultiplier;
            }
        }

        /// <summary>붕어빵 한 개 가격: 기본가 × 굽기(더 나쁜 면) × 식음 × 넘침</summary>
        public int PriceFor(Bungeoppang b, MoldSettings mold)
        {
            float m = Mathf.Min(
                CookMultiplier(mold.GetCookLevel(b.FrontDoneness)),
                CookMultiplier(mold.GetCookLevel(b.BackDoneness)));
            if (b.IsCold) m *= coldMultiplier;
            if (b.Overflowed) m *= overflowMultiplier;
            return Round(basePrice * m);
        }

        public int Round(float value)
        {
            return roundTo > 0 ? Mathf.RoundToInt(value / roundTo) * roundTo : Mathf.RoundToInt(value);
        }
    }
}
