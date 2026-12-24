using System;
using System.Collections;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님이 놓고 간 돈. 클릭하면 돈통으로 날아가 매출에 더해짐.
    /// 클릭 판정용 Collider 필요. 금액에 따라 동전 더미 높이가 바뀜 (coinStack).
    /// 지폐로 낸 손님의 돈(NeedsChange): 클릭하면 ChangeMaker가 거스름돈 미니게임을 시작하고, 다 거슬러 주면 날아감.
    /// </summary>
    public class Money : MonoBehaviour
    {
        [SerializeField] private MoneySettings settings;
        [Tooltip("동전 더미. Y 스케일이 동전 개수만큼 커짐 (밑면 기준으로 쌓이게 위치도 조정)")]
        [SerializeField] private Transform coinStack;
        [Tooltip("지폐로 냈을 때 보이는 지폐 (없어도 됨)")]
        [SerializeField] private GameObject bill;

        private MoneyBox target;
        private Vector3 coinBaseScale;
        private Vector3 coinBasePos;

        /// <summary>돈통에 들어갈 금액 (거스름돈을 다 주면 바뀜)</summary>
        public int Amount { get; private set; }
        public bool IsCollecting { get; private set; }
        /// <summary>손님이 낸 지폐 (0 = 딱 맞게 냄)</summary>
        public int PaidWith { get; private set; }
        /// <summary>거슬러 줄 돈 (다 주면 0)</summary>
        public int ChangeDue { get; private set; }
        /// <summary>거스름돈을 줘야 해서 바로 돈통에 못 넣음</summary>
        public bool NeedsChange => ChangeDue > 0 && !IsCollecting;
        /// <summary>지금 이 돈의 거스름돈을 주는 중 (ChangeMaker)</summary>
        public bool IsMakingChange { get; internal set; }

        /// <summary>클릭해서 날아가기 시작할 때</summary>
        public event Action<Money> CollectStarted;

        private void Awake()
        {
            if (coinStack != null)
            {
                coinBaseScale = coinStack.localScale;
                coinBasePos = coinStack.localPosition;
            }
        }

        public void Init(int amount, MoneyBox box) => Init(amount, box, 0, 0);

        /// <summary>paidWith = 손님이 낸 지폐, changeDue = 거슬러 줄 돈 (둘 다 0이면 딱 맞게 낸 돈)</summary>
        public void Init(int amount, MoneyBox box, int paidWith, int changeDue)
        {
            Amount = amount;
            target = box;
            PaidWith = changeDue > 0 ? paidWith : 0;
            ChangeDue = Mathf.Max(0, changeDue);
            // 지폐로 냈으면 동전 대신 지폐가 보임
            if (bill != null) bill.SetActive(ChangeDue > 0);
            if (bill != null && coinStack != null) coinStack.gameObject.SetActive(ChangeDue <= 0);

            if (coinStack != null && settings != null)
            {
                int coins = settings.CoinCount(amount);
                coinStack.localScale = new Vector3(coinBaseScale.x, coinBaseScale.y * coins, coinBaseScale.z);
                // 원기둥은 가운데 기준이라 밑면이 그대로 있게 올려줌 (Cylinder 높이 = 2 × scale.y)
                coinStack.localPosition = coinBasePos + Vector3.up * coinBaseScale.y * (coins - 1);
            }
        }

        /// <summary>거스름돈을 다 줌 → 돈통에 들어갈 금액을 정함 (ChangeMaker가 부름)</summary>
        internal void SettleChange(int finalAmount)
        {
            Amount = Mathf.Max(0, finalAmount);
            ChangeDue = 0;
            IsMakingChange = false;
        }

        /// <summary>돈통으로 날려 보냄 (클릭). 이미 날아가는 중이면 false</summary>
        public bool Collect()
        {
            if (IsCollecting || target == null || settings == null) return false;

            IsCollecting = true;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            CollectStarted?.Invoke(this);
            StartCoroutine(FlyToBox());
            return true;
        }

        private IEnumerator FlyToBox()
        {
            Vector3 start = transform.position;
            Vector3 end = target.DropPoint;
            float duration = Mathf.Max(0.01f, settings.flyDuration);

            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += Mathf.Sin(t * Mathf.PI) * settings.flyArcHeight;
                transform.position = p;
                yield return null;
            }

            target.Deposit(this);
            Destroy(gameObject);
        }
    }
}
