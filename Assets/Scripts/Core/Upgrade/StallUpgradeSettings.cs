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
        [Tooltip("단계별 장비 이름. 0번 = 강화 전 (비어 있으면 \"없음\"), 1번 = 1단계 …")]
        public string[] names;
        [Tooltip("효과 글자. {0} = 지금 단계의 효과 값")]
        public string effect;
        [Tooltip("한 단계마다 더해지는 효과 (보온통은 칸 수, 나머지는 %)")]
        public float perLevel;
        [Tooltip("단계별 값 (일반 모드, 원). 개수 = 최고 단계. 단계를 늘리면 EquipmentModels의 모델도 같이 추가")]
        public int[] prices;

        public int MaxLevel => prices != null ? prices.Length : 0;
        public float AmountAt(int level) => perLevel * level;
        public string EffectAt(int level) => string.Format(effect, Mathf.RoundToInt(AmountAt(level)));

        /// <summary>그 단계의 장비 이름 (이름이 없으면 "없음" 또는 부분 이름)</summary>
        public string NameAt(int level)
        {
            string name = names != null && level >= 0 && level < names.Length ? names[level] : null;
            return !string.IsNullOrEmpty(name) ? name : level == 0 ? "없음" : label;
        }

        public StallPartInfo(StallPart part, string label, string[] names, string effect, float perLevel, params int[] prices)
        {
            this.part = part;
            this.label = label;
            this.names = names;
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
            new StallPartInfo(StallPart.Warmer, "보온통", new[] { "양철 보온통", "2단 구리 보온통", "은빛 열선 보온통", "황금 보온통" }, "보온통 칸 +{0}", 2f, 2000, 4000, 7000),
            new StallPartInfo(StallPart.Mold, "붕어빵 틀", new[] { "무쇠 틀", "구리 틀", "은빛 틀", "황금 틀" }, "딱 좋은 시간 +{0}%", 20f, 3000, 6000, 10000),
            new StallPartInfo(StallPart.Heater, "온열등", new[] { "", "작은 온열등", "두 줄 온열등", "황금 온열등" }, "손님 인내심 +{0}%", 10f, 3000, 6000, 10000),
            new StallPartInfo(StallPart.Sign, "붕어빵 간판", new[] { "", "나무 간판", "네온 간판", "황금 간판" }, "붕어빵 값 +{0}%", 10f, 4000, 8000, 12000),
        };

        public StallPartInfo Find(StallPart part) => Array.Find(parts, p => p.part == part);
    }
}
