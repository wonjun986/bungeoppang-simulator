using System;
using System.Collections;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님이 놓고 간 돈. 클릭하면 돈통으로 날아가 매출에 더해짐.
    /// 클릭 판정용 Collider 필요. 금액에 따라 동전 더미 높이가 바뀜 (coinStack).
    /// </summary>
    public class Money : MonoBehaviour
    {
        [SerializeField] private MoneySettings settings;
        [Tooltip("동전 더미. Y 스케일이 동전 개수만큼 커짐 (밑면 기준으로 쌓이게 위치도 조정)")]
        [SerializeField] private Transform coinStack;

        private MoneyBox target;
        private Vector3 coinBaseScale;
        private Vector3 coinBasePos;

        public int Amount { get; private set; }
        public bool IsCollecting { get; private set; }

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

        public void Init(int amount, MoneyBox box)
        {
            Amount = amount;
            target = box;

            if (coinStack != null && settings != null)
            {
                int coins = settings.CoinCount(amount);
                coinStack.localScale = new Vector3(coinBaseScale.x, coinBaseScale.y * coins, coinBaseScale.z);
                // 원기둥은 가운데 기준이라 밑면이 그대로 있게 올려줌 (Cylinder 높이 = 2 × scale.y)
                coinStack.localPosition = coinBasePos + Vector3.up * coinBaseScale.y * (coins - 1);
            }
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
