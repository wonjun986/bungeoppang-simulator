using System;
using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    public enum UpgradeType
    {
        WarmerSlots,      // 보온통 칸 +value
        WarmerInsulation, // 보온통 안에서 식는 시간 ×value
        BakeSpeed,        // 굽는 속도 ×value
        PourSpeed,        // 반죽 붓는 속도 ×value
        Patience,         // 손님 인내심 시간 ×value
        CustomerRate      // 손님 등장 간격 ×value (작을수록 자주)
    }

    /// <summary>업그레이드 하나 (카드 한 장)</summary>
    [Serializable]
    public class UpgradeOption
    {
        public UpgradeType type;
        [Tooltip("카드 제목")]
        public string title;
        [Tooltip("카드 설명")]
        public string description;
        [Tooltip("효과 값: 칸 수는 더하기, 나머지는 곱하기")]
        public float value;
    }

    /// <summary>업그레이드 후보 목록. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Upgrade Settings)</summary>
    [CreateAssetMenu(fileName = "UpgradeSettings", menuName = "Bungeoppang/Upgrade Settings")]
    public class UpgradeSettings : ScriptableObject
    {
        [Tooltip("하루가 끝날 때 보여줄 카드 수")]
        public int choicesPerDay = 3;

        public List<UpgradeOption> options = new List<UpgradeOption>
        {
            new UpgradeOption { type = UpgradeType.WarmerSlots, title = "큰 보온통", description = "보온통 칸 +2", value = 2f },
            new UpgradeOption { type = UpgradeType.WarmerInsulation, title = "두꺼운 보온통", description = "보온통 안에서 1.5배 천천히 식어요", value = 1.5f },
            new UpgradeOption { type = UpgradeType.BakeSpeed, title = "센 불", description = "굽는 속도 +25%", value = 1.25f },
            new UpgradeOption { type = UpgradeType.PourSpeed, title = "큰 반죽 주전자", description = "반죽 붓는 속도 +30%", value = 1.3f },
            new UpgradeOption { type = UpgradeType.Patience, title = "따뜻한 난로", description = "손님 인내심 +30%", value = 1.3f },
            new UpgradeOption { type = UpgradeType.CustomerRate, title = "입소문", description = "손님이 더 자주 와요 (등장 간격 -25%)", value = 0.75f }
        };
    }
}
