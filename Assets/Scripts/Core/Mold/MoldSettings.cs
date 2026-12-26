using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>틀 관련 조정 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Mold Settings)</summary>
    [CreateAssetMenu(fileName = "MoldSettings", menuName = "Bungeoppang/Mold Settings")]
    public class MoldSettings : ScriptableObject
    {
        [Header("반죽 (0~1 기준)")]
        [Tooltip("꾹 누르고 있을 때 초당 늘어나는 반죽량")]
        public float pourRate = 0.6f;
        public float goodBatterMin = 0.8f;
        public float goodBatterMax = 1.1f;
        [Tooltip("이 값 이상이면 넘침")]
        public float overflowThreshold = 1.2f;
        [Tooltip("반죽량 상한 (계속 눌러도 더 안 늘어남)")]
        public float maxBatter = 1.5f;

        [Header("굽기 (초당 증가량)")]
        [Tooltip("불에 닿은 면(아래쪽)")]
        public float bakeRateDown = 0.1f;
        [Tooltip("위쪽 면 (뒤집기 전까지 조금만 익음)")]
        public float bakeRateUp = 0.02f;

        [Header("굽기 판정")]
        [Tooltip("이 값 미만이면 덜 익음")]
        public float cookedMin = 0.7f;
        [Tooltip("cookedMin ~ 이 값까지 딱 좋음")]
        public float perfectMax = 1.0f;
        [Tooltip("이 값 초과면 탐")]
        public float burntThreshold = 1.2f;
        [Tooltip("굽기 정도 상한")]
        public float maxDoneness = 1.5f;

        [Header("뒤집기 콤보 (딱 좋을 때 뒤집으면 +1, 2콤보부터 보너스)")]
        public bool comboEnabled = true;
        [Tooltip("콤보 하나당 보너스 (원). 2콤보 = 1배, 3콤보 = 2배 …")]
        public int comboBonusPerStep = 100;
        [Tooltip("한 번에 받는 보너스 최대 (원)")]
        public int comboMaxBonus = 300;

        [Header("황금 붕어빵 (안 넘치고 양면 다 딱 좋을 때 꺼내면 가끔)")]
        public bool goldenEnabled = true;
        [Tooltip("황금 붕어빵이 될 확률. 값 배율은 CustomerSettings.goldenPriceScale")]
        [Range(0f, 1f)] public float goldenChance = 0.15f;

        [Header("피버 타임 (콤보를 이을 때마다 몇 초 동안 황금 붕어빵이 쏟아짐)")]
        public bool feverEnabled = true;
        [Tooltip("콤보를 이만큼 이을 때마다 피버")]
        [Min(1)] public int feverCombo = 10;
        [Tooltip("시연 모드에서 필요한 콤보")]
        [Min(1)] public int demoFeverCombo = 5;
        [Tooltip("피버가 이어지는 시간 (초)")]
        public float feverSeconds = 10f;
        [Tooltip("피버 동안 황금 붕어빵이 될 확률 (안 넘치고 양면 다 딱 좋을 때)")]
        [Range(0f, 1f)] public float feverGoldenChance = 1f;

        /// <summary>황금 붕어빵이 될 수 있는 결과인지 (안 넘치고 양면 다 딱 좋음)</summary>
        public bool CanBeGolden(BungeoppangData d) => goldenEnabled && !d.overflowed &&
            GetCookLevel(d.frontDoneness) == CookLevel.Perfect && GetCookLevel(d.backDoneness) == CookLevel.Perfect;

        public CookLevel GetCookLevel(float doneness)
        {
            if (doneness < cookedMin) return CookLevel.Undercooked;
            if (doneness <= perfectMax) return CookLevel.Perfect;
            if (doneness <= burntThreshold) return CookLevel.Overcooked;
            return CookLevel.Burnt;
        }

        public bool IsBatterGood(float amount) => amount >= goodBatterMin && amount <= goodBatterMax;
    }
}
