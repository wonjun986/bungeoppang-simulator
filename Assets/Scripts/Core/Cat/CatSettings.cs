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
    }
}
