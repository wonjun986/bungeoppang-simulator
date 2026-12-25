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
        [Tooltip("옆으로 벌릴 때 가운데에서 이보다 멀리는 안 놓음 (보온통·재료 통 뒤에 가려서 못 누름)")]
        public float maxDropX = 3f;

        [Header("동전 더미 (금액 표시)")]
        [Tooltip("동전 1개당 금액")]
        public int amountPerCoin = 1000;
        public int maxCoins = 6;

        [Header("돈통으로 날아가기")]
        public float flyDuration = 0.4f;
        [Tooltip("포물선 최고 높이")]
        public float flyArcHeight = 0.8f;

        [Header("거스름돈 (큰 돈으로 내는 손님)")]
        public bool changeEnabled = true;
        [Tooltip("이 날(1일차부터 셈)부터 나옴")]
        public int changeFromDay = 1;
        [Tooltip("손님이 큰 돈(지폐)으로 낼 확률")]
        [Range(0f, 1f)] public float changeChance = 0.35f;
        [Tooltip("손님이 내는 지폐 (낼 돈보다 큰 것 중 가장 작은 것)")]
        public int[] bills = { 5000, 10000 };
        [Tooltip("거스름돈 단위. 이보다 작은 잔돈은 \"잔돈은 됐어요\"로 가게가 가짐")]
        public int changeUnit = 100;
        [Tooltip("거스름돈을 딱 맞게 주면 손님이 더 주는 팁")]
        public int exactChangeTip = 100;

        /// <summary>
        /// 손님이 낼 지폐 (0 = 딱 맞게 냄). day = 오늘. 확률·날짜는 여기서 판단.
        /// 거스름돈이 changeUnit보다 작으면 지폐로 안 냄.
        /// </summary>
        public int RollBill(int total, int day)
        {
            if (!changeEnabled || day < changeFromDay || total <= 0 || Random.value >= changeChance || bills == null) return 0;
            int best = 0;
            foreach (int b in bills)
            {
                if (b > total && (best == 0 || b < best)) best = b;
            }
            return best > 0 && ChangeFor(best, total) > 0 ? best : 0;
        }

        /// <summary>지폐로 냈을 때 거슬러 줄 돈 (changeUnit 아래는 버림)</summary>
        public int ChangeFor(int paidWith, int total)
        {
            int unit = Mathf.Max(1, changeUnit);
            return Mathf.Max(0, (paidWith - total) / unit * unit);
        }

        public int CoinCount(int amount)
        {
            if (amountPerCoin <= 0) return 1;
            return Mathf.Clamp(Mathf.CeilToInt(amount / (float)amountPerCoin), 1, Mathf.Max(1, maxCoins));
        }
    }
}
