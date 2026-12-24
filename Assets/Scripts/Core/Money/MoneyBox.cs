using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>돈통. 들어온 돈을 매출로 모음. 하루 진행(T05)에서 ResetTotal로 하루 매출 초기화</summary>
    public class MoneyBox : MonoBehaviour
    {
        [Tooltip("돈이 날아와 들어가는 지점 (비워두면 돈통 위)")]
        [SerializeField] private Transform dropPoint;

        /// <summary>돈통에 들어온 금액 합계</summary>
        public int Total { get; private set; }
        public Vector3 DropPoint => dropPoint != null ? dropPoint.position : transform.position + Vector3.up * 0.3f;

        /// <summary>(돈통, 들어온 금액, 새 합계)</summary>
        public event Action<MoneyBox, int, int> Deposited;
        public event Action<MoneyBox> TotalReset;

        internal void Deposit(Money money)
        {
            Total += money.Amount;
            Deposited?.Invoke(this, money.Amount, Total);
        }

        /// <summary>돈을 바로 넣음 (발표자 단축키 "목표 채우기" 등). 0 이하면 아무것도 안 함</summary>
        public void AddDirect(int amount)
        {
            if (amount <= 0) return;
            Total += amount;
            Deposited?.Invoke(this, amount, Total);
        }

        public void ResetTotal()
        {
            Total = 0;
            TotalReset?.Invoke(this);
        }
    }
}
