using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum CustomerState
    {
        Waiting, // 주문하고 기다리는 중 (서빙 가능)
        Leaving  // 떠나는 중 (서빙 불가, leaveDelay 뒤 사라짐)
    }

    /// <summary>
    /// 손님 한 명. 주문 → 인내심 감소 → 붕어빵을 하나씩 받음 → 다 받거나 인내심이 0이면 계산하고 떠남.
    /// 붕어빵을 드래그해서 놓을 수 있게 Collider 필요. 시각 표현은 CustomerView.
    /// </summary>
    public class Customer : MonoBehaviour, IBungeoppangReceiver
    {
        [SerializeField] private CustomerSettings settings;
        [Tooltip("굽기 판정 기준")]
        [SerializeField] private MoldSettings moldSettings;

        public CustomerSettings Settings => settings;
        public CustomerState State { get; private set; } = CustomerState.Waiting;
        public Order Order { get; private set; }
        /// <summary>1 = 막 옴, 0 = 다 떨어짐</summary>
        public float Patience { get; private set; } = 1f;
        /// <summary>지금까지 받은 붕어빵 값 합계</summary>
        public int Paid { get; private set; }
        /// <summary>떠날 때 채워짐 (Waiting이면 null)</summary>
        public CustomerResult Result { get; private set; }

        public event Action<Customer> OrderPlaced;
        /// <summary>(손님, 받은 붕어빵 결과, 그 붕어빵 가격)</summary>
        public event Action<Customer, BungeoppangData, int> Served;
        /// <summary>주문에 없는 속이거나 이미 다 받은 속이라 거부했을 때</summary>
        public event Action<Customer, Bungeoppang> Rejected;
        public event Action<Customer, CustomerResult> Left;

        private void Awake()
        {
            if (settings == null || moldSettings == null)
            {
                Debug.LogError($"[Customer] {name}: CustomerSettings 또는 MoldSettings가 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            // 씬에 직접 놓은 손님도 동작하게
            if (Order == null && enabled) Init(Order.CreateRandom(settings.minOrder, settings.maxOrder));
        }

        public void Init(Order order)
        {
            Order = order;
            Patience = 1f;
            Paid = 0;
            Result = null;
            State = CustomerState.Waiting;
            OrderPlaced?.Invoke(this);
        }

        private void Update()
        {
            if (State != CustomerState.Waiting || Order == null) return;

            float seconds = Mathf.Max(0.01f, settings.patienceSeconds * GameModifiers.Patience);
            Patience = Mathf.Max(0f, Patience - Time.deltaTime / seconds);
            if (Patience <= 0f) Leave(false);
        }

        public bool TryReceive(Bungeoppang b)
        {
            if (!enabled || b == null || State != CustomerState.Waiting || Order == null) return false;

            if (Order.Remaining(b.Filling) <= 0)
            {
                Rejected?.Invoke(this, b);
                return false;
            }

            int price = settings.Round(settings.PriceFor(b, moldSettings) * GameModifiers.RushPrice); // 러시 타임 보너스
            BungeoppangData data = b.Data;
            Order.MarkServed(b.Filling);
            Paid += price;
            Destroy(b.gameObject);
            Served?.Invoke(this, data, price);

            if (Order.IsComplete) Leave(true);
            return true;
        }

        /// <summary>지금 바로 떠남 (발표자 단축키 "장사 끝내기"). 낸 돈은 그대로 놓고 감. 결과의 dismissed가 true (화난 손님으로 안 셈)</summary>
        public void Dismiss()
        {
            if (State == CustomerState.Waiting && Order != null) Leave(Order.IsComplete, true);
        }

        private void Leave(bool completed, bool dismissed = false)
        {
            State = CustomerState.Leaving;
            int tip = completed && Patience >= settings.tipPatienceThreshold
                ? settings.Round(Paid * settings.tipRate)
                : 0;

            Result = new CustomerResult
            {
                ordered = Order.TotalRequested,
                served = Order.TotalServed,
                completed = completed,
                dismissed = dismissed,
                paid = Paid,
                tip = tip
            };
            Left?.Invoke(this, Result);
            Destroy(gameObject, settings.leaveDelay);
        }
    }
}
