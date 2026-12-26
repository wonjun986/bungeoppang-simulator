using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 집 꾸미기: 목표를 채운 날의 매출이 저금으로 쌓이고, 집에서 쉬는 동안(AtHome) 물건을 눌러서 삼.
    /// 저금은 포장마차 강화(StallWorkshop)에도 씀. 오늘의 도전(DailyChallenge)에서 별을 받아도 쌓임.
    /// 저금을 써도 하루 매출·목표·엔딩 총매출은 그대로. 처음부터 다시 하면 씬을 다시 불러와서 전부 처음으로.
    /// 값은 HomeSettings.decorItems, 화면은 UI(HomeShopView)가 읽어서 그림.
    /// </summary>
    public class HomeShop : MonoBehaviour, ISaved
    {
        [SerializeField] private HomeSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private HomeTrip home;
        [SerializeField] private HomeDecor[] items = new HomeDecor[0];

        private bool wasOpen;

        /// <summary>집 꾸미기를 쓰는지 (HomeSettings.decorEnabled)</summary>
        public bool Enabled => isActiveAndEnabled && settings != null && settings.decorEnabled;
        /// <summary>쓸 수 있는 돈</summary>
        public int Savings { get; private set; }
        public IReadOnlyList<HomeDecor> Items => items;
        public int OwnedCount { get; private set; }
        /// <summary>지금 살 수 있는 때 (집에서 쉬는 중이고, 자러 가는 중이 아님)</summary>
        public bool IsOpen => Enabled && dayManager.Phase == GamePhase.AtHome && home.Target != null;

        /// <summary>(더해지거나 빠진 돈, 새 저금)</summary>
        public event Action<int, int> SavingsChanged;
        /// <summary>(산 물건, 낸 돈)</summary>
        public event Action<HomeDecor, int> Bought;
        /// <summary>돈이 모자람 (물건, 모자란 돈)</summary>
        public event Action<HomeDecor, int> NotEnough;

        public int PriceOf(HomeDecor item) => settings.DecorPrice(item.Id, dayManager.IsDemo);
        /// <summary>시연 모드인지 (값이 다름)</summary>
        public bool IsDemo => dayManager.IsDemo;
        /// <summary>일반 모드 값을 지금 모드 값으로 (시연 모드는 HomeSettings.demoPriceScale)</summary>
        public int ScalePrice(int price) => settings.ScalePrice(price, dayManager.IsDemo);
        /// <summary>더 필요한 돈. 살 수 있으면 0</summary>
        public int MissingFor(HomeDecor item) => Mathf.Max(0, PriceOf(item) - Savings);

        private void Awake()
        {
            if (settings == null || dayManager == null || home == null)
            {
                Debug.LogError($"[HomeShop] {name}: 설정·DayManager·HomeTrip 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            foreach (HomeDecor item in items)
            {
                item.SetOpen(false, settings.decorClickDistance);
                if (!settings.decorEnabled) item.HidePlaceholder();
            }
        }

        private void OnEnable()
        {
            if (dayManager != null) dayManager.DayEnded += OnDayEnded;
            foreach (HomeDecor item in items) item.Spot.Clicked += OnSpotClicked;
        }

        private void OnDisable()
        {
            if (dayManager != null) dayManager.DayEnded -= OnDayEnded;
            foreach (HomeDecor item in items)
            {
                if (item != null) item.Spot.Clicked -= OnSpotClicked;
            }
        }

        private void Update()
        {
            bool open = IsOpen;
            if (open == wasOpen) return;
            wasOpen = open;
            foreach (HomeDecor item in items) item.SetOpen(open, settings.decorClickDistance);
        }

        private void OnDayEnded(DayResult r)
        {
            if (!Enabled || !r.passed || r.sales <= 0) return;
            ChangeSavings(r.sales);
        }

        private void OnSpotClicked(ClickSpot spot)
        {
            foreach (HomeDecor item in items)
            {
                if (item.Spot == spot) TryBuy(item);
            }
        }

        /// <summary>사서 놓음. 살 수 있는 때가 아니거나, 이미 샀거나, 돈이 모자라면 false</summary>
        public bool TryBuy(HomeDecor item)
        {
            if (item == null || item.Owned || !IsOpen) return false;
            int price = PriceOf(item);
            if (price > Savings)
            {
                NotEnough?.Invoke(item, price - Savings);
                return false;
            }
            ChangeSavings(-price);
            OwnedCount++;
            item.Place();
            Bought?.Invoke(item, price);
            return true;
        }

        /// <summary>저금을 씀 (포장마차 강화). 모자라면 안 쓰고 false</summary>
        internal bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Savings) return false;
            ChangeSavings(-amount);
            return true;
        }

        /// <summary>저금에 더함 (오늘의 도전 보상)</summary>
        internal void AddSavings(int amount)
        {
            if (Enabled && amount > 0) ChangeSavings(amount);
        }

        void ISaved.Save(SaveData d)
        {
            d.savings = Savings;
            foreach (HomeDecor item in items)
            {
                if (item.Owned) d.decor.Add(item.Id);
            }
        }

        void ISaved.Load(SaveData d)
        {
            Savings = Mathf.Max(0, d.savings);
            foreach (HomeDecor item in items)
            {
                if (item.Owned || !d.decor.Contains(item.Id)) continue;
                OwnedCount++;
                item.Place();
            }
        }

        private void ChangeSavings(int delta)
        {
            Savings += delta;
            SavingsChanged?.Invoke(delta, Savings);
        }
    }
}
