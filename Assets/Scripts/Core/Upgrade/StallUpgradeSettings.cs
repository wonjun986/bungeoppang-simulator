using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>방에서 저금으로 강화하는 포장마차 부분</summary>
    public enum StallPart
    {
        Warmer, // 보온통 칸 +amount
        Mold,   // 딱 좋은 시간 +amount% (다 익은 뒤로는 천천히 익음)
        Heater, // 손님 인내심 +amount%
        Sign    // 붕어빵 값 +amount%
    }

    /// <summary>강화할 부분 하나 (강화 창 한 줄)</summary>
    [Serializable]
    public class StallPartInfo
    {
        public StallPart part;
        public string label;
        [Tooltip("효과 글자. {0} = 지금 단계의 효과 값")]
        public string effect;
        [Tooltip("한 단계마다 더해지는 효과 (보온통은 칸 수, 나머지는 %)")]
        public float perLevel;
        [Tooltip("단계별 값 (일반 모드, 원). 개수 = 최고 단계. 단계를 늘리면 WorkshopBuilder의 장식도 같이 추가")]
        public int[] prices;

        public int MaxLevel => prices != null ? prices.Length : 0;
        public float AmountAt(int level) => perLevel * level;
        public string EffectAt(int level) => string.Format(effect, Mathf.RoundToInt(AmountAt(level)));

        public StallPartInfo(StallPart part, string label, string effect, float perLevel, params int[] prices)
        {
            this.part = part;
            this.label = label;
            this.effect = effect;
            this.perLevel = perLevel;
            this.prices = prices;
        }
    }

    /// <summary>
    /// 포장마차 강화 수치. 에셋은 Assets/Data/StallUpgradeSettings (Create > Bungeoppang > Stall Upgrade Settings).
    /// 시연 모드 값 배율과 반올림 단위는 집 꾸미기와 같은 HomeSettings.demoPriceScale / priceUnit
    /// </summary>
    [CreateAssetMenu(fileName = "StallUpgradeSettings", menuName = "Bungeoppang/Stall Upgrade Settings")]
    public class StallUpgradeSettings : ScriptableObject
    {
        [Tooltip("방에서 포장마차 강화를 쓰는지. 저금을 쓰는 기능이라 HomeSettings.decorEnabled가 꺼져 있으면 같이 꺼짐")]
        public bool workshopEnabled = true;

        public StallPartInfo[] parts =
        {
            new StallPartInfo(StallPart.Warmer, "보온통", "보온통 칸 +{0}", 2f, 2000, 4000, 7000),
            new StallPartInfo(StallPart.Mold, "붕어빵 틀", "딱 좋은 시간 +{0}%", 20f, 3000, 6000, 10000),
            new StallPartInfo(StallPart.Heater, "온열등", "손님 인내심 +{0}%", 10f, 3000, 6000, 10000),
            new StallPartInfo(StallPart.Sign, "붕어빵 간판", "붕어빵 값 +{0}%", 10f, 4000, 8000, 12000),
        };

        public StallPartInfo Find(StallPart part) => Array.Find(parts, p => p.part == part);
    }
}
