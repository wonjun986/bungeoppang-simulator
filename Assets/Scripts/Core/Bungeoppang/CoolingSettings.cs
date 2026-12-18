using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>식는 시스템·보온통 조정 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Cooling Settings)</summary>
    [CreateAssetMenu(fileName = "CoolingSettings", menuName = "Bungeoppang/Cooling Settings")]
    public class CoolingSettings : ScriptableObject
    {
        [Header("식는 시간 (온도 1 → 0까지 걸리는 초)")]
        public float cooldownSecondsOutside = 30f;
        public float cooldownSecondsInWarmer = 90f;

        [Header("판정")]
        [Tooltip("온도가 이 값 미만이면 '식음' (가격·만족도 하락)")]
        public float coldThreshold = 0.5f;

        [Header("보온통")]
        public int warmerStartCapacity = 4;

        public float CoolRate(bool inWarmer)
        {
            float seconds = inWarmer ? cooldownSecondsInWarmer : cooldownSecondsOutside;
            return seconds > 0f ? 1f / seconds : 0f;
        }
    }
}
