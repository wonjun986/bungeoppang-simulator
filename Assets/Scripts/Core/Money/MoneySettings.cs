using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>돈·돈통 조정 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Money Settings)</summary>
    [CreateAssetMenu(fileName = "MoneySettings", menuName = "Bungeoppang/Money Settings")]
    public class MoneySettings : ScriptableObject
    {
        [Header("놓이는 위치")]
        [Tooltip("돈이 놓이는 가판대 먼 쪽 끝의 월드 Z")]
        public float dropZ = 0.95f;
        [Tooltip("같은 자리에 돈이 여러 개면 옆으로 벌리는 간격")]
        public float stackSpacing = 0.45f;

        [Header("동전 더미 (금액 표시)")]
        [Tooltip("동전 1개당 금액")]
        public int amountPerCoin = 1000;
        public int maxCoins = 6;

        [Header("돈통으로 날아가기")]
        public float flyDuration = 0.4f;
        [Tooltip("포물선 최고 높이")]
        public float flyArcHeight = 0.8f;

        public int CoinCount(int amount)
        {
            if (amountPerCoin <= 0) return 1;
            return Mathf.Clamp(Mathf.CeilToInt(amount / (float)amountPerCoin), 1, Mathf.Max(1, maxCoins));
        }
    }
}
