using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>계속 장사 모드 (날짜 제한 없음) 수치. 에셋은 Assets/Data/EndlessSettings (Create > Bungeoppang > Endless Settings)</summary>
    [CreateAssetMenu(fileName = "EndlessSettings", menuName = "Bungeoppang/Endless Settings")]
    public class EndlessSettings : ScriptableObject
    {
        [Header("자릿세 (저금에서 냄. 모자라면 빚으로 남고, 빚은 다음 날 번 돈에서 먼저 갚음)")]
        public bool rentEnabled = true;
        [Tooltip("며칠마다 내는지")]
        [Min(1)] public int rentEveryDays = 7;
        [Tooltip("첫 번째 자릿세부터 차례로 (원). 다 지나면 마지막 값 그대로")]
        public int[] rents = { 30000, 40000, 50000, 60000, 70000, 80000 };

        [Header("업그레이드 카드")]
        [Tooltip("며칠마다 하나씩 고르는지 (카드가 6장뿐이라 날마다 고르면 6일 만에 끝남)")]
        [Min(1)] public int cardEveryDays = 3;

        [Header("날씨")]
        [Tooltip("둘째 날부터 눈이 올 확률")]
        [Range(0f, 1f)] public float snowChance = 0.25f;

        /// <summary>몇 번째 자릿세를 내는 때인지 (1부터). 1~7일차 = 1, 8~14일차 = 2</summary>
        public int RentNumber(int day) => (Mathf.Max(1, day) - 1) / Mathf.Max(1, rentEveryDays) + 1;

        /// <summary>그날 장사가 끝나면 자릿세를 냄</summary>
        public bool IsRentDay(int day) => day > 0 && day % Mathf.Max(1, rentEveryDays) == 0;

        /// <summary>자릿세 내는 날까지 남은 날 (0 = 그날)</summary>
        public int DaysToRent(int day) => RentNumber(day) * Mathf.Max(1, rentEveryDays) - Mathf.Max(1, day);

        /// <summary>그날 뒤로 처음 내는 자릿세 (그날이 내는 날이면 그날 것)</summary>
        public int RentFor(int day) => rents == null || rents.Length == 0 ? 0 : Mathf.Max(0, rents[Mathf.Clamp(RentNumber(day) - 1, 0, rents.Length - 1)]);

        /// <summary>그날 장사 뒤에 업그레이드 카드를 고름</summary>
        public bool IsCardDay(int day) => day > 0 && day % Mathf.Max(1, cardEveryDays) == 0;

        /// <summary>그날 눈이 오는지. 같은 게임(seed)에서는 늘 같은 답이라 전날 예보가 맞음</summary>
        public bool IsSnowDay(int day, int seed) => day > 1 && Roll(seed, day) < snowChance;

        /// <summary>0 이상 1 미만. 같은 게임·같은 날·같은 뽑기면 늘 같은 값</summary>
        public static float Roll(int seed, int day, int salt = 0)
        {
            unchecked
            {
                uint h = (uint)seed * 73856093u ^ (uint)day * 19349663u ^ (uint)salt * 83492791u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
