using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>길고양이 수치. 에셋은 Assets/Data/CatSettings (Create > Bungeoppang > Cat Settings)</summary>
    [CreateAssetMenu(fileName = "CatSettings", menuName = "Bungeoppang/Cat Settings")]
    public class CatSettings : ScriptableObject
    {
        public bool catEnabled = true;

        [Header("언제 오는지 (초, 이 사이에서 무작위)")]
        [Tooltip("장사 시작하고 처음 올 때까지")]
        public Vector2 firstVisitDelay = new Vector2(12f, 20f);
        [Tooltip("가고 나서 다시 올 때까지")]
        public Vector2 nextVisitDelay = new Vector2(45f, 70f);
        [Tooltip("영업 시간이 이보다 적게 남으면 새로 안 옴")]
        public float minTimeLeft = 12f;

        [Header("와서 하는 일 (초)")]
        [Tooltip("붕어빵을 기다리는 시간. 못 받아도 벌은 없음")]
        public float staySeconds = 22f;
        public float eatSeconds = 2.4f;
        [Tooltip("가판대로 뛰어오르고 내려가는 시간")]
        public float hopSeconds = 0.6f;

        [Header("데려오기 (붕어빵을 몇 번 주면 친구가 되어 집에 따라옴)")]
        public bool adoptEnabled = true;
        [Min(1)] public int feedsToAdopt = 3;
        [Tooltip("시연 모드 (하루가 짧아서 한 번쯤 옴)")]
        [Min(1)] public int demoFeedsToAdopt = 1;

        [Header("집에 같이 가기")]
        [Tooltip("월드 (x, z): 가판대 왼쪽 → 가판대 뒤 → 골목 → 집 문 옆")]
        public Vector2[] homePath =
        {
            new Vector2(-5.3f, 0.8f), new Vector2(-5.2f, -2.6f), new Vector2(0f, -3.1f), new Vector2(3.4f, -3.6f), new Vector2(5f, -4.2f), new Vector2(7.05f, -4.35f)
        };
        [Tooltip("플레이어보다 이만큼 앞장섬 (m)")]
        public float leadDistance = 1.9f;
        public float walkSpeed = 3.6f;
        public string followText = "야옹! 같이 가요";
        public float followTalkSeconds = 5f;

        [Header("집에서")]
        [Tooltip("쓰다듬을 수 있는 거리 (m)")]
        public float petDistance = 4f;
        [Tooltip("쓰다듬으면 일어나 있는 시간 (초). 그다음 다시 잠")]
        public float awakeSeconds = 3.5f;
        public string firstNightText = "여기서 같이 살래요!";
        public float firstNightSeconds = 6f;
        [Tooltip("쓰다듬을 때마다 돌아가며")]
        public string[] petTexts = { "야옹~ ♥", "골골골…", "냐아앙~", "더 쓰다듬어 달라냥" };
        public string sleepText = "쿨쿨…";
    }
}
