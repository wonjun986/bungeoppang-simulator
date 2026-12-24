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
        private float timer;

        public bool IsSpawning { get; private set; }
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

        public void StartSpawning()
        {
            IsSpawning = true;
            timer = settings.firstSpawnDelay;
        }

        public void StopSpawning()
        {
            IsSpawning = false;
        }

        /// <summary>빈자리가 있으면 지금 바로 손님을 데려옴 (발표자 단축키). 데려왔으면 true</summary>
        public bool SpawnNow()
        {
            if (!enabled) return false;
            bool ok = TrySpawn();
            if (ok && IsSpawning) timer = NextInterval();
            else if (!ok && IsSpawning) timer = Mathf.Min(timer, 0.5f); // 자리가 나면 바로 오게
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

            // 자리가 꽉 찼으면 잠깐 뒤 다시 확인
            timer = TrySpawn()
                ? NextInterval()
                : 0.5f;
        }

        private float NextInterval() =>
            UnityEngine.Random.Range(settings.spawnIntervalMin, settings.spawnIntervalMax) * GameModifiers.CustomerInterval * GameModifiers.RushInterval * GameModifiers.WeatherInterval;

        private bool TrySpawn()
        {
            var free = new List<int>();
            for (int i = 0; i < occupants.Length; i++)
            {
                if (occupants[i] == null && seats[i] != null) free.Add(i);
            }
            if (free.Count == 0) return false;

            int seat = free[UnityEngine.Random.Range(0, free.Count)];
            Customer c = Instantiate(customerPrefab, seats[seat].position, seats[seat].rotation, transform);
            c.Init(Order.CreateRandom(settings.minOrder, settings.maxOrder));
            c.Left += OnCustomerLeft;
            occupants[seat] = c;
            CustomerArrived?.Invoke(c);
            return true;
        }

        private void OnCustomerLeft(Customer c, CustomerResult result)
        {
            c.Left -= OnCustomerLeft;
            int seat = Array.IndexOf(occupants, c);
            if (seat >= 0) occupants[seat] = null;
            CustomerLeft?.Invoke(c, result);
        }
    }
}
