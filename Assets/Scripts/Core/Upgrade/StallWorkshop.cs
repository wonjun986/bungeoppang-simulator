using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 방에서 포장마차 강화: 벽의 설계도를 누르면 강화 창이 열리고, 저금(HomeShop)으로 장비를 부분마다 한 단계씩 새 것으로 바꿈.
    /// 하루 끝에 공짜로 고르는 업그레이드 카드(UpgradeManager)와 따로이고 효과는 같이 곱해짐.
    /// 창 열고 닫기는 RoomWindow, 화면은 UI(WorkshopView)가 읽어서 그림.
    /// </summary>
    public class StallWorkshop : RoomWindow, ISaved
    {
        [SerializeField] private StallUpgradeSettings settings;
        [SerializeField] private HomeShop shop;
        [SerializeField] private Warmer warmer;

        private readonly int[] levels = new int[Enum.GetValues(typeof(StallPart)).Length];

        public bool Enabled => isActiveAndEnabled && settings.workshopEnabled && shop.Enabled;
        /// <summary>지금 강화할 수 있는 때 (집에서 쉬는 중이고, 자러 가는 중이 아님)</summary>
        public override bool CanOpen => Enabled && shop.IsOpen;
        protected override bool Linked => settings != null && shop != null && warmer != null;
        public IReadOnlyList<StallPartInfo> Parts => settings.parts;

        /// <summary>(강화한 부분, 새 단계, 낸 돈)</summary>
        public event Action<StallPart, int, int> Upgraded;
        /// <summary>돈이 모자람 (부분, 모자란 돈)</summary>
        public event Action<StallPart, int> NotEnough;
        /// <summary>저장한 단계로 되돌림 (이어서 하기). 장비 모습을 한꺼번에 맞추기</summary>
        public event Action Restored;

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

        void ISaved.Save(SaveData d)
        {
            foreach (StallPartInfo p in settings.parts) d.equipment.Add(new SaveData.Count { name = p.part.ToString(), count = LevelOf(p.part) });
        }

        void ISaved.Load(SaveData d)
        {
            foreach (StallPartInfo p in settings.parts)
            {
                SaveData.Count saved = d.equipment.Find(e => e.name == p.part.ToString());
                int level = saved != null ? Mathf.Clamp(saved.count, 0, p.MaxLevel) : 0;
                while (LevelOf(p.part) < level) // 한 단계씩: 보온통 칸은 단계마다 더해짐
                {
                    levels[(int)p.part]++;
                    Apply(p);
                }
            }
            Restored?.Invoke();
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
