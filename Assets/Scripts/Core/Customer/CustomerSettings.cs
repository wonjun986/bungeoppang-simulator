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
        public float firstSpawnDelay = 0.3f;
        [Tooltip("다음 손님이 오기까지 걸리는 초 (이 사이에서 무작위). 평판·러시·눈·업그레이드 배율이 곱해짐")]
        public float spawnIntervalMin = 6f;
        public float spawnIntervalMax = 12f;
        [Tooltip("자리가 꽉 찼다가 한 자리가 났을 때, 새 손님이 출발하기까지 걸리는 초 (같은 배율이 곱해짐). 걸어오는 2~3초가 더해짐")]
        public float seatRefillDelay = 2f;
        [Tooltip("떠날 때 자리가 비기까지 걸리는 초 (반응 표시용). 걸어 나가면 그만큼 더 보임")]
        public float leaveDelay = 1.2f;

        [Header("걸어오고 걸어 나가기")]
        [Tooltip("끄면 자리에 바로 나타나고 바로 사라짐")]
        public bool walkEnabled = true;
        [Tooltip("나타나고 사라지는 길 끝 (월드 x, 양쪽 대칭). 정면을 볼 때 화면 밖")]
        public float walkEdgeX = 8.5f;
        [Tooltip("걷는 속도 (m/초)")]
        public float walkSpeed = 3f;

        [Header("모습")]
        [Tooltip("몸 폭 배율 (x 마른 ~ y 통통한 사이에서 손님마다 무작위). 단골은 RegularProfile.width")]
        public Vector2 bodyWidth = new Vector2(0.92f, 1.16f);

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

        [Header("새 메뉴: 고구마 (메뉴에 오르는 날은 DaySettings.newMenuDay)")]
        [Tooltip("고구마가 메뉴에 있을 때 주문 하나가 고구마일 확률")]
        [Range(0f, 1f)] public float sweetPotatoShare = 0.34f;
        [Tooltip("고구마 붕어빵 값 배율 (기본가 × 이 값)")]
        public float sweetPotatoPriceScale = 1.2f;

        [Header("황금 붕어빵 (나올 확률은 MoldSettings.goldenChance)")]
        [Tooltip("황금 붕어빵 값 배율 (보통 값 × 이 값)")]
        public float goldenPriceScale = 3f;

        [Header("팁 (주문을 다 받았을 때만)")]
        [Tooltip("인내심이 이 값 이상 남아 있으면 팁")]
        [Range(0f, 1f)] public float tipPatienceThreshold = 0.5f;
        [Tooltip("받은 금액 대비 팁 비율")]
        public float tipRate = 0.1f;

        [Header("진상 손님 (정해진 날부터 가끔)")]
        public bool pickyEnabled = true;
        [Tooltip("이 날(1일차부터 셈)부터 나옴")]
        public int pickyFromDay = 2;
        [Tooltip("손님이 올 때 진상 손님일 확률 (자리에 진상 손님은 한 명만)")]
        [Range(0f, 1f)] public float pickyChance = 0.2f;
        [Tooltip("인내심 시간 배율 (작을수록 급함)")]
        [Range(0.2f, 1f)] public float pickyPatienceScale = 0.65f;
        [Tooltip("인내심이 이만큼 남았을 때 주문 하나를 다른 속으로 바꿈 (0이면 안 바꿈)")]
        [Range(0f, 1f)] public float pickyChangeAt = 0.6f;
        [Tooltip("식은 붕어빵도 안 받음 (덜 익거나 탄 것은 늘 안 받음)")]
        public bool pickyRejectsCold = true;
        [Tooltip("주문을 다 받고 기분 좋게 떠나면 팁 배율")]
        public float pickyTipScale = 2f;

        [Header("특이 주문 (바삭하게 / 날개 붙은 걸로, 보통 손님만)")]
        public bool specialEnabled = true;
        [Tooltip("이 날(1일차부터 셈)부터 나옴")]
        public int specialFromDay = 2;
        [Tooltip("보통 손님이 특이 주문을 할 확률")]
        [Range(0f, 1f)] public float specialChance = 0.25f;
        [Tooltip("특이 주문대로 주면 값 배율 (원래 깎이는 것(조금 탐·넘침)도 안 깎음)")]
        public float specialBonus = 1.3f;

        /// <summary>자리에서 걸어오고 나갈 쪽: 옆자리는 가까운 쪽, 가운데는 무작위 (-1 왼쪽, 1 오른쪽)</summary>
        public float SideFor(float seatX) => Mathf.Abs(seatX) > 0.1f ? Mathf.Sign(seatX) : Random.value < 0.5f ? -1f : 1f;

        /// <summary>그날 특이 주문 손님이 나올 수 있는지</summary>
        public bool SpecialAllowedOn(int day) => specialEnabled && day >= specialFromDay;

        /// <summary>붕어빵이 특이 주문에 맞는지</summary>
        public bool MeetsRequest(SpecialRequest request, Bungeoppang b, MoldSettings mold)
        {
            switch (request)
            {
                case SpecialRequest.Crispy:
                    return mold.GetCookLevel(b.FrontDoneness) == CookLevel.Overcooked &&
                           mold.GetCookLevel(b.BackDoneness) == CookLevel.Overcooked;
                case SpecialRequest.Winged:
                    return b.Overflowed;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 특이 주문 손님에게 줄 때 가격. 주문대로면 원하는 것(바삭 = 조금 탐, 날개 = 넘침)은 안 깎고 × specialBonus.
        /// 주문과 다르면 보통 가격 (PriceFor).
        /// </summary>
        public int PriceFor(Bungeoppang b, MoldSettings mold, SpecialRequest request)
        {
            if (request == SpecialRequest.None || !MeetsRequest(request, b, mold)) return PriceFor(b, mold);
            float m = request == SpecialRequest.Crispy
                ? perfectMultiplier
                : Mathf.Min(CookMultiplier(mold.GetCookLevel(b.FrontDoneness)), CookMultiplier(mold.GetCookLevel(b.BackDoneness)));
            if (b.IsCold) m *= coldMultiplier;
            if (b.Overflowed && request != SpecialRequest.Winged) m *= overflowMultiplier;
            return Round(basePrice * m * specialBonus * FillingPriceScale(b.Filling) * GoldenScale(b));
        }

        /// <summary>그날 진상 손님이 나올 수 있는지</summary>
        public bool PickyAllowedOn(int day) => pickyEnabled && day >= pickyFromDay;

        /// <summary>진상 손님이 받는 붕어빵인지: 덜 익거나 탄 면이 있으면 안 받음, 식은 것도 (pickyRejectsCold)</summary>
        /// <summary>받은 붕어빵 품질 (평판). 특이 주문대로면 딱 좋음으로 침</summary>
        public BreadQuality QualityOf(Bungeoppang b, MoldSettings mold, SpecialRequest request)
        {
            if (request != SpecialRequest.None && MeetsRequest(request, b, mold)) return BreadQuality.Perfect;
            CookLevel front = mold.GetCookLevel(b.FrontDoneness), back = mold.GetCookLevel(b.BackDoneness);
            if (front == CookLevel.Undercooked || front == CookLevel.Burnt || back == CookLevel.Undercooked || back == CookLevel.Burnt)
                return BreadQuality.Bad;
            if (b.IsCold) return BreadQuality.Cold;
            if (front == CookLevel.Perfect && back == CookLevel.Perfect && !b.Overflowed) return BreadQuality.Perfect;
            return BreadQuality.Okay;
        }

        public bool PickyAccepts(Bungeoppang b, MoldSettings mold)
        {
            CookLevel front = mold.GetCookLevel(b.FrontDoneness), back = mold.GetCookLevel(b.BackDoneness);
            if (front == CookLevel.Undercooked || front == CookLevel.Burnt) return false;
            if (back == CookLevel.Undercooked || back == CookLevel.Burnt) return false;
            return !(pickyRejectsCold && b.IsCold);
        }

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

        /// <summary>붕어빵 한 개 가격: 기본가 × 굽기(더 나쁜 면) × 식음 × 넘침 × 속 × 황금</summary>
        public int PriceFor(Bungeoppang b, MoldSettings mold)
        {
            float m = Mathf.Min(
                CookMultiplier(mold.GetCookLevel(b.FrontDoneness)),
                CookMultiplier(mold.GetCookLevel(b.BackDoneness)));
            if (b.IsCold) m *= coldMultiplier;
            if (b.Overflowed) m *= overflowMultiplier;
            return Round(basePrice * m * FillingPriceScale(b.Filling) * GoldenScale(b));
        }

        private float GoldenScale(Bungeoppang b) => b.IsGolden ? goldenPriceScale : 1f;

        /// <summary>속 종류별 값 배율 (고구마 × sweetPotatoPriceScale)</summary>
        public float FillingPriceScale(FillingType f) => f == FillingType.SweetPotato ? sweetPotatoPriceScale : 1f;

        public int Round(float value)
        {
            return roundTo > 0 ? Mathf.RoundToInt(value / roundTo) * roundTo : Mathf.RoundToInt(value);
        }
    }
}
