using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 손님 자리(seats)가 비어 있으면 일정 간격으로 손님을 데려옴.
    /// 하루 진행(DayManager)이 StartSpawning / StopSpawning으로 켜고 끔.
    /// </summary>
    public class CustomerSpawner : MonoBehaviour
    {
        [SerializeField] private CustomerSettings settings;
        [SerializeField] private Customer customerPrefab;
        [SerializeField] private Transform[] seats;
        [Tooltip("시작하자마자 손님을 받을지. 하루 진행(DayManager)이 있으면 끄고 그쪽에서 StartSpawning 호출")]
        [SerializeField] private bool spawnOnStart = false;

        private Customer[] occupants;
        private float[] freeAt; // 떠나는 손님이 사라질 때까지 그 자리에 새 손님을 앉히지 않음 (겹쳐 보이지 않게)
        private float timer;
        private bool wasFull; // 자리가 꽉 차서 손님이 못 들어온 적이 있음 (자리가 나면 잠깐 쉬었다가)
        private readonly Queue<(RegularProfile who, float patience)> regulars = new Queue<(RegularProfile, float)>(); // 올 차례인 단골
        private int day; // 진상 손님이 나오는 날인지 보려고
        /// <summary>오늘 (StartSpawning(day)로 받은 날, 1일차부터)</summary>
        public int CurrentDay => day;

        public CustomerSettings Settings => settings;
        public bool IsSpawning { get; private set; }
        /// <summary>고구마가 메뉴에 있음 (NewMenu가 날마다 정함). 켜져 있으면 주문에 고구마가 섞임</summary>
        public bool SweetPotatoOnMenu { get; set; }
        public int SeatCount => seats != null ? seats.Length : 0;
        /// <summary>지금 자리에 있는 손님 수 (떠나는 중인 손님은 빠짐)</summary>
        public int ActiveCount
        {
            get
            {
                int n = 0;
                if (occupants == null) return 0;
                foreach (Customer c in occupants)
                {
                    if (c != null) n++;
                }
                return n;
            }
        }

        public event Action<Customer> CustomerArrived;
        public event Action<Customer, CustomerResult> CustomerLeft;

        private void Awake()
        {
            occupants = new Customer[SeatCount];
            freeAt = new float[SeatCount];
            if (settings == null || customerPrefab == null)
            {
                Debug.LogError($"[CustomerSpawner] {name}: CustomerSettings 또는 손님 프리팹이 연결되지 않았습니다.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            if (spawnOnStart) StartSpawning();
        }

        public void StartSpawning() => StartSpawning(0);

        /// <summary>손님 받기 시작. day = 오늘 (1일차부터, 진상 손님이 나오는 날인지 판단)</summary>
        public void StartSpawning(int today)
        {
            day = today;
            IsSpawning = true;
            timer = settings.firstSpawnDelay;
            wasFull = false;
            regulars.Clear();
        }

        /// <summary>단골손님을 부름: 다음에 올 손님 한 명 대신 옴 (손님 수는 그대로). 오늘 장사 중에만</summary>
        public void QueueRegular(RegularProfile who, float patienceScale)
        {
            if (who != null && IsSpawning) regulars.Enqueue((who, patienceScale));
        }

        public void StopSpawning()
        {
            IsSpawning = false;
        }

        /// <summary>빈자리가 있으면 지금 바로 손님을 데려옴 (발표자 단축키). picky = 진상 손님으로. 데려왔으면 true</summary>
        public bool SpawnNow(bool picky = false)
        {
            if (!enabled) return false;
            bool ok = TrySpawn(picky ? true : (bool?)null);
            if (ok && IsSpawning) timer = NextInterval();
            else if (!ok && IsSpawning) timer = Mathf.Min(timer, 0.5f); // 자리가 나면 곧 오게
            return ok;
        }

        /// <summary>자리에 있는 손님을 모두 바로 보냄 (발표자 단축키)</summary>
        public void DismissAll()
        {
            foreach (Customer c in occupants)
            {
                if (c != null) c.Dismiss();
            }
        }

        /// <summary>자리에 앉아 있는 손님 (없으면 null)</summary>
        public Customer GetCustomerAt(int seat) => occupants[seat];

        private void Update()
        {
            if (!IsSpawning) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            if (!HasFreeSeat())
            {
                // 자리가 꽉 찼으면 잠깐 뒤 다시 확인
                wasFull = true;
                timer = 0.5f;
                return;
            }
            if (wasFull)
            {
                // 방금 자리가 남: 바로 채우지 않고 숨 돌릴 시간
                wasFull = false;
                timer = settings.seatRefillDelay * IntervalScale;
                if (timer > 0f) return;
            }
            timer = TrySpawn() ? NextInterval() : 0.5f;
        }

        private bool IsFree(int seat) => occupants[seat] == null && seats[seat] != null && Time.time >= freeAt[seat];

        private bool HasFreeSeat()
        {
            for (int i = 0; i < occupants.Length; i++)
            {
                if (IsFree(i)) return true;
            }
            return false;
        }

        private float NextInterval() => UnityEngine.Random.Range(settings.spawnIntervalMin, settings.spawnIntervalMax) * IntervalScale;

        private static float IntervalScale =>
            GameModifiers.CustomerInterval * GameModifiers.RushInterval * GameModifiers.WeatherInterval * GameModifiers.ReputationInterval;

        /// <summary>자리에 진상 손님이 있음</summary>
        public bool HasPickyCustomer
        {
            get
            {
                if (occupants == null) return false;
                foreach (Customer c in occupants)
                {
                    if (c != null && c.IsPicky) return true;
                }
                return false;
            }
        }

        // 진상 손님: 나오는 날이고, 자리에 진상 손님이 없을 때 pickyChance 확률
        private bool RollPicky() =>
            settings.PickyAllowedOn(day) && !HasPickyCustomer && UnityEngine.Random.value < settings.pickyChance;

        // 특이 주문: 진상 손님이 아니고, 나오는 날이면 specialChance 확률로 바삭하게 / 날개 반반
        private SpecialRequest RollRequest(bool picky)
        {
            if (picky || !settings.SpecialAllowedOn(day) || UnityEngine.Random.value >= settings.specialChance) return SpecialRequest.None;
            return UnityEngine.Random.value < 0.5f ? SpecialRequest.Crispy : SpecialRequest.Winged;
        }

        /// <summary>빈자리가 있으면 지금 바로 특이 주문 손님을 데려옴 (발표자 단축키). 데려왔으면 true</summary>
        public bool SpawnWithRequest(SpecialRequest request)
        {
            if (!enabled) return false;
            bool ok = TrySpawn(false, request);
            if (ok && IsSpawning) timer = NextInterval();
            return ok;
        }

        private bool TrySpawn(bool? picky = null, SpecialRequest? request = null)
        {
            var free = new List<int>();
            for (int i = 0; i < occupants.Length; i++)
            {
                if (IsFree(i)) free.Add(i);
            }
            if (free.Count == 0) return false;

            int seat = free[UnityEngine.Random.Range(0, free.Count)];
            Customer c = Instantiate(customerPrefab, seats[seat].position, seats[seat].rotation, transform);
            if (picky == null && request == null && regulars.Count > 0)
            {
                (RegularProfile who, float patience) = regulars.Dequeue();
                c.SetRegular(who, patience);
                c.Init(new Order(who.redBean, who.custard));
            }
            else
            {
                bool isPicky = picky ?? RollPicky();
                c.Init(Order.CreateRandom(settings.minOrder, settings.maxOrder, SweetPotatoOnMenu, settings.sweetPotatoShare),
                    isPicky, request ?? RollRequest(isPicky));
            }
            c.WalkIn(settings.SideFor(seats[seat].position.x));
            c.Left += OnCustomerLeft;
            occupants[seat] = c;
            CustomerArrived?.Invoke(c);
            return true;
        }

        private void OnCustomerLeft(Customer c, CustomerResult result)
        {
            c.Left -= OnCustomerLeft;
            int seat = Array.IndexOf(occupants, c);
            if (seat >= 0)
            {
                occupants[seat] = null;
                freeAt[seat] = Time.time + settings.leaveDelay;
            }
            CustomerLeft?.Invoke(c, result);
        }
    }
}
