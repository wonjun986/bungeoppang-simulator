using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum CustomerState
    {
        Waiting, // 주문하고 기다리는 중 (서빙 가능)
        Leaving, // 떠나는 중 (서빙 불가, 걸어 나간 뒤 사라짐)
        Arriving // 자리로 걸어오는 중 (아직 주문 전: 서빙 불가, 인내심 안 줄어듦)
    }

    /// <summary>붕어빵을 안 받은 까닭</summary>
    public enum RejectReason
    {
        NotOrdered, // 주문에 없는 속이거나 이미 다 받은 속
        BadQuality  // 진상 손님: 덜 익음·탐·식음
    }

    /// <summary>
    /// 손님 한 명. (걸어옴) → 주문 → 인내심 감소 → 붕어빵을 하나씩 받음 → 다 받거나 인내심이 0이면 계산하고 떠남.
    /// 붕어빵을 드래그해서 놓을 수 있게 Collider 필요 (기다리는 동안만 켜짐). 시각 표현은 CustomerView, 움직임은 CustomerMotion.
    /// 이 오브젝트는 늘 자리에 있고, 걸어오고 나가는 것은 몸 모델(Body)만 움직임 → 돈·말풍선 자리 계산은 그대로.
    /// 특이 주문(Request): 바삭하게 / 날개 붙은 걸로. 주문대로 주면 값 × specialBonus, 아니면 보통 값.
    /// 단골손님(Regular): 이름이 있고, 늘 같은 주문을 하고, 오래 기다려 줌 (Regulars).
    /// 진상 손님(IsPicky): 인내심이 빨리 줄고, 덜 익음·탐·식은 붕어빵은 안 받고, 기다리다 주문 하나를 바꿈. 다 받고 기분 좋게 떠나면 팁 × pickyTipScale.
    /// </summary>
    public class Customer : MonoBehaviour, IBungeoppangReceiver
    {
        [SerializeField] private CustomerSettings settings;
        [Tooltip("굽기 판정 기준")]
        [SerializeField] private MoldSettings moldSettings;
        [Tooltip("걸어 다니는 몸 모델 (없으면 이 오브젝트)")]
        [SerializeField] private Transform body;
        [Tooltip("붕어빵을 놓는 영역. 기다리는 동안만 켜짐")]
        [SerializeField] private Collider dropArea;

        private float walkTimer;
        private float regularPatience = 1f;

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
        /// <summary>단골손님이면 누구인지 (보통 손님은 null)</summary>
        public RegularProfile Regular { get; private set; }
        /// <summary>특이 주문 (None이면 보통 주문)</summary>
        public SpecialRequest Request { get; private set; }
        /// <summary>마지막으로 붕어빵을 안 받은 까닭 (Rejected 때 읽기)</summary>
        public RejectReason LastRejectReason { get; private set; }
        /// <summary>주문을 바꾼 적 있음 (진상 손님은 한 번만 바꿈)</summary>
        public bool OrderWasChanged { get; private set; }
        /// <summary>마지막으로 받은 붕어빵 품질 (Served 이벤트 때 읽으면 그 붕어빵)</summary>
        public BreadQuality LastServedQuality { get; private set; }

        /// <summary>걸어오고 나가는 쪽 (-1 왼쪽, 1 오른쪽)</summary>
        public float WalkSide { get; private set; } = 1f;
        /// <summary>자리와 길 끝 사이를 걷는 시간 (초)</summary>
        public float WalkSeconds { get; private set; }
        /// <summary>걸어온 정도 0 → 1 (1 = 자리에 도착)</summary>
        public float Arrive01 => State != CustomerState.Arriving || WalkSeconds <= 0f ? 1f : Mathf.Clamp01(walkTimer / WalkSeconds);
        /// <summary>몸 모델이 지금 있는 곳 (걸어 다니는 동안은 자리와 다름)</summary>
        public Vector3 BodyPosition => body != null ? body.position : transform.position;
        /// <summary>얼굴 가운데 (키 반영, 걸음 흔들림·폴짝은 뺀 높이). 말풍선 자리</summary>
        public Vector3 FacePosition => body != null
            ? new Vector3(body.position.x, transform.position.y - 1f + 1.6f * body.localScale.y, body.position.z)
            : transform.position + Vector3.up * 0.6f;

        public event Action<Customer> OrderPlaced;
        /// <summary>자리에 도착해서 기다리기 시작함 (걸어온 손님만)</summary>
        public event Action<Customer> ReachedSeat;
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
            SetDropArea(true);
            OrderPlaced?.Invoke(this);
        }

        /// <summary>단골손님으로 만듦 (만든 바로 다음에 부름). patienceScale: 인내심 시간 배율</summary>
        public void SetRegular(RegularProfile who, float patienceScale)
        {
            Regular = who;
            regularPatience = Mathf.Max(0.1f, patienceScale);
        }

        /// <summary>자리까지 걸어오게 함 (Init 다음에 부름). side: 오는 쪽 (-1 왼쪽, 1 오른쪽). 도착할 때까지 Arriving</summary>
        public void WalkIn(float side)
        {
            if (State != CustomerState.Waiting || !settings.walkEnabled) return;
            SetWalkSide(side);
            walkTimer = 0f;
            State = CustomerState.Arriving;
            SetDropArea(false);
        }

        private void SetWalkSide(float side)
        {
            WalkSide = side < 0f ? -1f : 1f;
            WalkSeconds = Mathf.Abs(WalkSide * settings.walkEdgeX - transform.position.x) / Mathf.Max(0.1f, settings.walkSpeed);
        }

        private void SetDropArea(bool on)
        {
            if (dropArea != null) dropArea.enabled = on;
        }

        private void Update()
        {
            if (State == CustomerState.Arriving)
            {
                walkTimer += Time.deltaTime;
                if (walkTimer < WalkSeconds) return;
                State = CustomerState.Waiting;
                SetDropArea(true);
                ReachedSeat?.Invoke(this);
            }
            if (State != CustomerState.Waiting || Order == null) return;

            float scale = IsPicky ? settings.pickyPatienceScale : regularPatience;
            float seconds = Mathf.Max(0.01f, settings.patienceSeconds * GameModifiers.Patience * GameModifiers.StallPatience * scale);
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
            int price = settings.Round(settings.PriceFor(b, moldSettings, Request) * GameModifiers.RushPrice * GameModifiers.StallPrice); // 러시 타임 보너스, 간판 강화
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
            if (State != CustomerState.Leaving && Order != null) Leave(Order.IsComplete, true);
        }

        private void Leave(bool completed, bool dismissed = false)
        {
            bool walk = settings.walkEnabled;
            // 가운데 자리는 아무 쪽으로, 옆자리는 가까운 쪽으로 나감
            if (walk && State == CustomerState.Waiting) SetWalkSide(settings.SideFor(transform.position.x));
            State = CustomerState.Leaving;
            SetDropArea(false);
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
            Destroy(gameObject, settings.leaveDelay + (walk ? WalkSeconds : 0f));
        }
    }
}
