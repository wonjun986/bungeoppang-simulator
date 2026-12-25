using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 방에서 포장마차 강화: 벽의 설계도를 누르면 강화 창이 열리고, 저금(HomeShop)으로 장비를 부분마다 한 단계씩 새 것으로 바꿈.
    /// 하루 끝에 공짜로 고르는 업그레이드 카드(UpgradeManager)와 따로이고 효과는 같이 곱해짐.
    /// 창이 열려 있는 동안은 조작을 꺼서 커서가 보이고, 닫으면 다시 걸어 다님. 화면은 UI(WorkshopView)가 읽어서 그림.
    /// </summary>
    public class StallWorkshop : MonoBehaviour
    {
        [SerializeField] private StallUpgradeSettings settings;
        [SerializeField] private HomeShop shop;
        [SerializeField] private InteractionController input;
        [Tooltip("누르면 강화 창이 열리는 곳 (방 벽의 설계도)")]
        [SerializeField] private ClickSpot spot;
        [SerializeField] private Warmer warmer;
        [Tooltip("설계도를 누를 수 있는 거리 (m). 방 안 어디서나 눌리게")]
        [SerializeField] private float clickDistance = 5.5f;

        private readonly int[] levels = new int[Enum.GetValues(typeof(StallPart)).Length];

        public bool Enabled => isActiveAndEnabled && settings.workshopEnabled && shop.Enabled;
        /// <summary>지금 강화할 수 있는 때 (집에서 쉬는 중이고, 자러 가는 중이 아님)</summary>
        public bool CanOpen => Enabled && shop.IsOpen;
        /// <summary>강화 창이 열려 있음</summary>
        public bool IsOpen { get; private set; }
        public ClickSpot Spot => spot;
        public IReadOnlyList<StallPartInfo> Parts => settings.parts;

        /// <summary>true = 강화 창이 열림</summary>
        public event Action<bool> OpenChanged;
        /// <summary>(강화한 부분, 새 단계, 낸 돈)</summary>
        public event Action<StallPart, int, int> Upgraded;
        /// <summary>돈이 모자람 (부분, 모자란 돈)</summary>
        public event Action<StallPart, int> NotEnough;

        public int LevelOf(StallPart part) => levels[(int)part];
        public bool IsMax(StallPart part) => LevelOf(part) >= settings.Find(part).MaxLevel;
        /// <summary>아직 안 열림 (다른 부분을 먼저 올려야 함. 자동 기계는 황금 틀)</summary>
        public bool IsLocked(StallPart part)
        {
            StallPartInfo info = settings.Find(part);
            return info != null && info.needsLevel > 0 && LevelOf(info.needs) < info.needsLevel;
        }

        /// <summary>지금까지 올린 단계 합계</summary>
        public int TotalLevel
        {
            get
            {
                int sum = 0;
                foreach (StallPartInfo p in settings.parts) sum += LevelOf(p.part);
                return sum;
            }
        }

        public int TotalMaxLevel
        {
            get
            {
                int sum = 0;
                foreach (StallPartInfo p in settings.parts) sum += p.MaxLevel;
                return sum;
            }
        }

        /// <summary>지금 저금으로 올릴 수 있는 부분이 있음</summary>
        public bool AnyAffordable
        {
            get
            {
                foreach (StallPartInfo p in settings.parts)
                {
                    if (!IsMax(p.part) && !IsLocked(p.part) && MissingFor(p.part) == 0) return true;
                }
                return false;
            }
        }

        /// <summary>다음 단계 값 (시연 모드 반영). 최고 단계면 0</summary>
        public int PriceOf(StallPart part)
        {
            StallPartInfo info = settings.Find(part);
            int level = LevelOf(part);
            if (info == null || level >= info.MaxLevel) return 0;
            bool demoPrice = shop.IsDemo && info.demoPrices != null && level < info.demoPrices.Length;
            return demoPrice ? info.demoPrices[level] : shop.ScalePrice(info.prices[level]);
        }

        /// <summary>더 필요한 돈. 올릴 수 있으면 0</summary>
        public int MissingFor(StallPart part) => Mathf.Max(0, PriceOf(part) - shop.Savings);

        private void Awake()
        {
            if (settings == null || shop == null || input == null || spot == null || warmer == null)
            {
                Debug.LogError($"[StallWorkshop] {name}: 설정·HomeShop·입력·설계도·보온통 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            spot.MaxDistance = clickDistance;
            spot.Available = false;
        }

        private void OnEnable()
        {
            if (spot != null) spot.Clicked += OnSpotClicked;
        }

        private void OnDisable()
        {
            if (spot != null) spot.Clicked -= OnSpotClicked;
        }

        private void Update()
        {
            bool can = CanOpen;
            if (IsOpen && !can) Close(); // 창을 연 채로 자러 감 (발표자 단축키 F7)
            spot.Available = can && !IsOpen;
        }

        private void OnSpotClicked(ClickSpot s) => Open();

        /// <summary>강화 창 열기 (커서가 보임). 지금 강화할 수 없으면 false</summary>
        public bool Open()
        {
            if (IsOpen || !CanOpen) return false;
            IsOpen = true;
            input.InputEnabled = false;
            OpenChanged?.Invoke(true);
            return true;
        }

        /// <summary>강화 창 닫기 (다시 걸어 다님)</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            input.InputEnabled = true;
            OpenChanged?.Invoke(false);
        }

        /// <summary>한 단계 강화. 강화할 수 있는 때가 아니거나, 아직 안 열렸거나, 최고 단계거나, 돈이 모자라면 false</summary>
        public bool TryUpgrade(StallPart part)
        {
            if (!CanOpen || settings.Find(part) == null || IsMax(part) || IsLocked(part)) return false;
            int price = PriceOf(part);
            if (!shop.TrySpend(price))
            {
                NotEnough?.Invoke(part, MissingFor(part));
                return false;
            }
            levels[(int)part]++;
            Apply(settings.Find(part));
            Upgraded?.Invoke(part, LevelOf(part), price);
            return true;
        }

        private void Apply(StallPartInfo info)
        {
            float amount = info.AmountAt(LevelOf(info.part));
            switch (info.part)
            {
                case StallPart.Warmer: warmer.AddCapacity(Mathf.RoundToInt(info.perLevel)); break;
                case StallPart.Mold: GameModifiers.BakeHold = 1f + amount * 0.01f; break;
                case StallPart.Heater: GameModifiers.StallPatience = 1f + amount * 0.01f; break;
                case StallPart.Sign: GameModifiers.StallPrice = 1f + amount * 0.01f; break;
                case StallPart.Machine: break; // AutoMachine이 단계를 읽어서 움직임
            }
        }
    }
}
