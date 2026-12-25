using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>조수 수치. 에셋은 Assets/Data/HelperSettings (Create > Bungeoppang > Helper Settings)</summary>
    [CreateAssetMenu(fileName = "HelperSettings", menuName = "Bungeoppang/Helper Settings")]
    public class HelperSettings : ScriptableObject
    {
        [Tooltip("끄면 조수가 안 나옴")]
        public bool helperEnabled = true;

        [Header("돈 줍기")]
        public bool collectMoney = true;
        [Tooltip("손님이 돈을 놓고 이만큼 지나면 주우러 감 (초). 그 전에 직접 눌러도 됨. 마감 뒤에는 바로")]
        public float pickDelay = 2f;
        [Tooltip("걷는 빠르기 (m/초)")]
        public float walkSpeed = 3.6f;
        [Tooltip("돈을 집는 시간 (초)")]
        public float pickSeconds = 0.35f;

        [Header("말로 알려주기")]
        public bool talk = true;
        [Tooltip("말풍선이 떠 있는 시간 (초)")]
        public float showSeconds = 2.8f;
        [Tooltip("한마디 하고 다음 말까지 쉬는 시간 (초). 급한 말은 바로")]
        public float gapSeconds = 1.5f;
        [Tooltip("같은 종류의 말(더 굽기, 건네기, 보온통)을 다시 하기까지 (초)")]
        public float repeatSeconds = 12f;

        [Header("언제 알려주는지")]
        [Tooltip("뒤집거나 꺼낼 때가 되고 이만큼 지나도 그대로면 알려줌 (초)")]
        public float moldNudgeAfter = 0.7f;
        [Tooltip("손님 인내심이 이보다 적으면 알려줌 (손님마다 한 번)")]
        [Range(0f, 1f)] public float urgentPatience = 0.4f;
        [Tooltip("거스름돈을 안 주고 이만큼 지나면 알려줌 (초)")]
        public float changeAfter = 3f;
        [Tooltip("건넬 수 있는 붕어빵이 이만큼 그대로 있으면 알려줌 (초)")]
        public float serveAfter = 4f;
        [Tooltip("보온통 밖 붕어빵 온도가 이보다 낮아지면 알려줌 (식음 판정은 CoolingSettings.coldThreshold)")]
        [Range(0f, 1f)] public float coldWarnAt = 0.7f;
    }
}
