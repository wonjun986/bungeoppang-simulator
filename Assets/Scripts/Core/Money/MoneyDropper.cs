using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님이 떠나면(CustomerSpawner.CustomerLeft) 그 자리 앞 가판대 끝에 돈을 놓음.
    /// 0원이면 놓지 않음. 하루가 끝날 때 ClearUncollected로 안 넣은 돈을 치움 (T05에서 호출).
    /// </summary>
    public class MoneyDropper : MonoBehaviour
    {
        [SerializeField] private MoneySettings settings;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private MoneyBox moneyBox;
        [SerializeField] private Money moneyPrefab;
        [Tooltip("가판대 윗면 높이 (월드 Y)")]
        [SerializeField] private float counterTopY = 0f;

        private readonly List<Money> onCounter = new List<Money>();
        private readonly List<Money> inFlight = new List<Money>();

        /// <summary>가판대에 놓여 있고 아직 돈통에 안 넣은 돈</summary>
        public IReadOnlyList<Money> OnCounter => onCounter;
        public int UncollectedTotal
        {
            get
            {
                int sum = 0;
                foreach (Money m in onCounter) sum += m.Amount;
                return sum;
            }
        }

        /// <summary>클릭해서 돈통으로 날아가는 중인 돈 개수</summary>
        public int InFlightCount
        {
            get
            {
                inFlight.RemoveAll(m => m == null);
                return inFlight.Count;
            }
        }

        public event Action<Money> MoneyDropped;
        /// <summary>(치운 금액 합계) 하루 끝에 못 챙긴 돈</summary>
        public event Action<int> UncollectedCleared;

        private void Awake()
        {
            if (settings == null || spawner == null || moneyBox == null || moneyPrefab == null)
            {
                Debug.LogError($"[MoneyDropper] {name}: 설정·스포너·돈통·돈 프리팹 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (spawner != null) spawner.CustomerLeft += OnCustomerLeft;
        }

        private void OnDisable()
        {
            if (spawner != null) spawner.CustomerLeft -= OnCustomerLeft;
        }

        private void OnCustomerLeft(Customer customer, CustomerResult result)
        {
            if (result == null || result.Total <= 0) return;
            // 큰 돈으로 내는 손님 (발표자가 보낸 손님은 딱 맞게)
            int bill = result.dismissed ? 0 : settings.RollBill(result.Total, spawner.CurrentDay);
            Drop(result.Total, customer.transform.position.x, bill);
        }

        /// <summary>x 위치 앞 가판대 끝에 돈을 놓음. 같은 자리에 이미 있으면 옆으로 벌림</summary>
        public Money Drop(int amount, float x) => Drop(amount, x, 0);

        /// <summary>paidWith = 손님이 낸 지폐 (0 = 딱 맞게). 지폐면 거스름돈을 줘야 돈통에 넣을 수 있음</summary>
        public Money Drop(int amount, float x, int paidWith)
        {
            int nearby = 0;
            foreach (Money m in onCounter)
            {
                if (Mathf.Abs(m.transform.position.x - x) < settings.stackSpacing * 2.5f) nearby++;
            }
            // 0, -1, +1, -2, +2 … 순서로 벌리기 (오른쪽 통과 안 겹치게 왼쪽 먼저)
            int step = (nearby + 1) / 2;
            float offset = (nearby % 2 == 1 ? -1 : 1) * step * settings.stackSpacing;

            var pos = new Vector3(x + offset, counterTopY, settings.dropZ);
            Money money = Instantiate(moneyPrefab, pos, Quaternion.identity, transform);
            money.Init(amount, moneyBox, paidWith, paidWith > 0 ? settings.ChangeFor(paidWith, amount) : 0);
            money.CollectStarted += OnCollectStarted;
            onCounter.Add(money);
            MoneyDropped?.Invoke(money);
            return money;
        }

        /// <summary>안 넣은 돈을 전부 치우고 그 금액을 돌려줌 (하루 끝, T05)</summary>
        public int ClearUncollected()
        {
            int lost = UncollectedTotal;
            foreach (Money m in onCounter)
            {
                if (m != null) Destroy(m.gameObject);
            }
            onCounter.Clear();
            UncollectedCleared?.Invoke(lost);
            return lost;
        }

        private void OnCollectStarted(Money money)
        {
            money.CollectStarted -= OnCollectStarted;
            onCounter.Remove(money);
            inFlight.Add(money);
        }
    }
}
