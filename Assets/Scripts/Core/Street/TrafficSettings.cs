using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>길에 지나다니는 자동차 수치. 에셋은 Assets/Data/TrafficSettings (Create > Bungeoppang > Traffic Settings)</summary>
    [CreateAssetMenu(fileName = "TrafficSettings", menuName = "Bungeoppang/Traffic Settings")]
    public class TrafficSettings : ScriptableObject
    {
        [Tooltip("끄면 차가 안 다님 (모두 숨김)")]
        public bool trafficEnabled = true;

        [Header("차선 (월드 z). 우측통행: 가까운 차선은 오른쪽(+X)으로, 먼 차선은 왼쪽으로")]
        public float nearLaneZ = 5.75f;
        public float farLaneZ = 9.25f;
        [Tooltip("나타나고 사라지는 길 끝 (월드 x, 양쪽 대칭). 안개에 가려지는 거리")]
        public float edgeX = 47f;

        [Header("달리기")]
        [Tooltip("차마다 이 사이에서 무작위 (m/초)")]
        public Vector2 speed = new Vector2(5f, 7f);
        [Tooltip("같은 차선에 다음 차가 들어오기까지 (초, 무작위)")]
        public Vector2 interval = new Vector2(4f, 10f);
        [Tooltip("앞차와 이만큼 가까워지면 속도를 맞춤 (m, 범퍼 사이)")]
        public float followDistance = 5f;
        [Tooltip("아무리 막혀도 남기는 간격 (m, 범퍼 사이)")]
        public float minGap = 1.2f;
        [Tooltip("속도를 바꾸는 빠르기 (m/초²)")]
        public float acceleration = 4f;

        [Header("모습")]
        [Tooltip("달릴 때 차체가 위아래로 흔들리는 높이 (m)")]
        public float bounce = 0.009f;
    }
}
