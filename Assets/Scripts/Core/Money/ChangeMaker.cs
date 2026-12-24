using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 거스름돈 미니게임. 지폐로 낸 손님의 돈(Money.NeedsChange)을 클릭하면 시작 (InteractionController가 Begin).
    /// 거스름돈 접시의 돈 더미(ChangeCoin)를 클릭할 때마다 Give → 준 돈이 거스름돈 이상이 되면 끝:
    /// - 딱 맞게: 낸 지폐 - 거스름돈 + exactChangeTip 이 돈통으로
    /// - 더 줌: 더 준 만큼 손해
    /// 한 번에 한 손님 것만. 하루가 끝나 가판대 돈이 치워지면 취소.
    /// </summary>
    public class ChangeMaker : MonoBehaviour
    {
        [SerializeField] private MoneySettings settings;
        [SerializeField] private MoneyDropper moneyDropper;

        /// <summary>지금 거스름돈을 주는 돈 (없으면 null)</summary>
        public Money Current { get; private set; }
        public bool IsActive => Current != null;
        /// <summary>거슬러 줄 돈</summary>
        public int Due { get; private set; }
        /// <summary>지금까지 준 돈</summary>
        public int Given { get; private set; }
        public int Remaining => Due - Given;

        /// <summary>(돈, 거슬러 줄 돈)</summary>
        public event Action<Money, int> Started;
        /// <summary>(이번에 준 돈, 지금까지 준 돈)</summary>
        public event Action<int, int> CoinGiven;
        /// <summary>(돈, 거슬러 줄 돈, 준 돈). 준 돈 == 거슬러 줄 돈이면 딱 맞게</summary>
        public event Action<Money, int, int> Finished;

        public int ExactTip => settings != null ? settings.exactChangeTip : 0;

        private void Awake()
        {
            if (settings == null || moneyDropper == null)
            {
                Debug.LogError($"[ChangeMaker] {name}: MoneySettings 또는 MoneyDropper가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (moneyDropper != null) moneyDropper.UncollectedCleared += OnCleared;
        }

        private void OnDisable()
        {
            if (moneyDropper != null) moneyDropper.UncollectedCleared -= OnCleared;
        }

        /// <summary>이 돈의 거스름돈 주기 시작. 이미 다른 것을 하는 중이면 false</summary>
        public bool Begin(Money money)
        {
            if (!enabled || IsActive || money == null || !money.NeedsChange) return false;
            Current = money;
            Due = money.ChangeDue;
            Given = 0;
            money.IsMakingChange = true;
            Started?.Invoke(money, Due);
            return true;
        }

        /// <summary>거스름돈 접시에서 coin만큼 줌. 다 주면 끝</summary>
        public bool Give(int coin)
        {
            if (!IsActive || coin <= 0) return false;
            Given += coin;
            CoinGiven?.Invoke(coin, Given);
            if (Given >= Due) Finish();
            return true;
        }

        private void Finish()
        {
            Money money = Current;
            int due = Due, given = Given;
            bool exact = given == due;
            money.SettleChange(money.PaidWith - given + (exact ? settings.exactChangeTip : 0));
            Current = null;
            Due = Given = 0;
            money.Collect();
            Finished?.Invoke(money, due, given);
        }

        private void OnCleared(int lost) => Clear();

        private void Update()
        {
            // 돈이 다른 이유로 사라졌으면 (씬 정리 등) 취소
            if (Due > 0 && Current == null) Clear();
        }

        private void Clear()
        {
            Current = null;
            Due = Given = 0;
        }
    }
}
