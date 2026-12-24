using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum CustomerState
    {
        Waiting, // 주문하고 기다리는 중 (서빙 가능)
        Leaving  // 떠나는 중 (서빙 불가, leaveDelay 뒤 사라짐)
    }

    /// <summary>붕어빵을 안 받은 까닭</summary>
    public enum RejectReason
    {
        NotOrdered, // 주문에 없는 속이거나 이미 다 받은 속
        BadQuality  // 진상 손님: 덜 익음·탐·식음
    }

    /// <summary>
    /// 손님 한 명. 주문 → 인내심 감소 → 붕어빵을 하나씩 받음 → 다 받거나 인내심이 0이면 계산하고 떠남.
    /// 붕어빵을 드래그해서 놓을 수 있게 Collider 필요. 시각 표현은 CustomerView.
    /// 특이 주문(Request): 바삭하게 / 날개 붙은 걸로. 주문대로 주면 값 × specialBonus, 아니면 보통 값.
    /// 진상 손님(IsPicky): 인내심이 빨리 줄고, 덜 익음·탐·식은 붕어빵은 안 받고, 기다리다 주문 하나를 바꿈. 다 받고 기분 좋게 떠나면 팁 × pickyTipScale.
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
        /// <summary>진상 손님</summary>
        public bool IsPicky { get; private set; }
        /// <summary>특이 주문 (None이면 보통 주문)</summary>
        public SpecialRequest Request { get; private set; }
        /// <summary>마지막으로 붕어빵을 안 받은 까닭 (Rejected 때 읽기)</summary>
        public RejectReason LastRejectReason { get; private set; }
        /// <summary>주문을 바꾼 적 있음 (진상 손님은 한 번만 바꿈)</summary>
        public bool OrderWasChanged { get; private set; }
        /// <summary>마지막으로 받은 붕어빵 품질 (Served 이벤트 때 읽으면 그 붕어빵)</summary>
        public BreadQuality LastServedQuality { get; private set; }

        public event Action<Customer> OrderPlaced;
        /// <summary>(손님, 받은 붕어빵 결과, 그 붕어빵 가격)</summary>
        public event Action<Customer, BungeoppangData, int> Served;
        /// <summary>붕어빵을 안 받음. 까닭은 LastRejectReason (주문에 없음 / 진상 손님 품질)</summary>
        public event Action<Customer, Bungeoppang> Rejected;
        /// <summary>특이 주문대로 받음 (손님, 받은 붕어빵, 그 붕어빵 가격). Served 바로 앞에 옴</summary>
        public event Action<Customer, BungeoppangData, int> RequestMet;
        /// <summary>진상 손님이 주문 하나를 바꿈 (손님, 원래 속, 바꾼 속)</summary>
        public event Action<Customer, FillingType, FillingType> OrderChanged;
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

        public void Init(Order order) => Init(order, false);

        public void Init(Order order, bool picky) => Init(order, picky, SpecialRequest.None);

        public void Init(Order order, bool picky, SpecialRequest request)
        {
            Order = order;
            IsPicky = picky;
            Request = request;
            OrderWasChanged = false;
            Patience = 1f;
            Paid = 0;
            Result = null;
            State = CustomerState.Waiting;
            OrderPlaced?.Invoke(this);
        }

        private void Update()
        {
            if (State != CustomerState.Waiting || Order == null) return;

            float scale = IsPicky ? settings.pickyPatienceScale : 1f;
            float seconds = Mathf.Max(0.01f, settings.patienceSeconds * GameModifiers.Patience * scale);
            Patience = Mathf.Max(0f, Patience - Time.deltaTime / seconds);
            if (Patience <= 0f)
            {
                Leave(false);
                return;
            }
            if (IsPicky && !OrderWasChanged && settings.pickyChangeAt > 0f && Patience <= settings.pickyChangeAt)
            {
                OrderWasChanged = true;
                if (Order.ChangeOne(out FillingType from, out FillingType to)) OrderChanged?.Invoke(this, from, to);
            }
        }

        public bool TryReceive(Bungeoppang b)
        {
            if (!enabled || b == null || State != CustomerState.Waiting || Order == null) return false;

            if (Order.Remaining(b.Filling) <= 0)
            {
                LastRejectReason = RejectReason.NotOrdered;
                Rejected?.Invoke(this, b);
                return false;
            }
            if (IsPicky && !settings.PickyAccepts(b, moldSettings))
            {
                LastRejectReason = RejectReason.BadQuality;
                Rejected?.Invoke(this, b);
                return false;
            }

            bool met = Request != SpecialRequest.None && settings.MeetsRequest(Request, b, moldSettings);
            LastServedQuality = settings.QualityOf(b, moldSettings, Request);
            int price = settings.Round(settings.PriceFor(b, moldSettings, Request) * GameModifiers.RushPrice); // 러시 타임 보너스
            BungeoppangData data = b.Data;
            Order.MarkServed(b.Filling);
            Paid += price;
            Destroy(b.gameObject);
            if (met) RequestMet?.Invoke(this, data, price);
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
                ? settings.Round(Paid * settings.tipRate * (IsPicky ? settings.pickyTipScale : 1f) * GameModifiers.ReputationTip) // 평판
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
