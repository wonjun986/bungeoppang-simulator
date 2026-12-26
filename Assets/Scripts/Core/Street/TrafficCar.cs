using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 길을 달리는 자동차 한 대의 모습: 자리를 옮기고, 간 거리만큼 바퀴를 굴리고, 차체를 살짝 흔듦.
    /// 언제 어디로 가는지는 Traffic이 정함. 모델은 앞이 +X, 바닥이 y 0
    /// </summary>
    public class TrafficCar : MonoBehaviour
    {
        [Tooltip("흔들리는 차체 (바퀴 빼고)")]
        [SerializeField] private Transform body;
        [Tooltip("앞뒤 바퀴 축 (Z축으로 굴러감)")]
        [SerializeField] private Transform[] axles;
        [SerializeField] private float wheelRadius = 0.25f;
        [Tooltip("범퍼에서 범퍼까지 (m)")]
        [SerializeField] private float length = 2.8f;

        private float rolled; // 달린 거리

        public float Length => length;
        /// <summary>지금 속도 (m/초)</summary>
        public float Speed { get; private set; }
        /// <summary>앞이 막히지 않았을 때 속도</summary>
        public float Cruise { get; private set; }
        /// <summary>차선에서 온 거리. 들어오는 쪽 길 끝이 0</summary>
        public float Along { get; private set; }

        /// <summary>차선에 올림</summary>
        public void Enter(float along, float cruise)
        {
            Along = along;
            Speed = Cruise = cruise;
            gameObject.SetActive(true);
        }

        public void Leave() => gameObject.SetActive(false);

        /// <summary>한 프레임 달림. limit = 더 갈 수 없는 자리 (앞차 바로 뒤)</summary>
        public void Drive(float targetSpeed, float acceleration, float limit, float dt)
        {
            Speed = Mathf.MoveTowards(Speed, targetSpeed, acceleration * dt);
            float next = Mathf.Max(Along, Mathf.Min(Along + Speed * dt, limit)); // 뒤로는 안 감
            rolled += next - Along;
            Along = next;
        }

        /// <summary>자리와 방향 (direction 1 = +X로, -1 = -X로)</summary>
        public void Place(float x, float y, float z, int direction, float bounce)
        {
            transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, direction > 0 ? 0f : 180f, 0f));
            float k = Cruise > 0f ? Mathf.Clamp01(Speed / Cruise) : 0f;
            body.localPosition = new Vector3(0f, bounce * k * Mathf.Sin(rolled * 2.3f) * Mathf.Sin(rolled * 0.7f + 1f), 0f);
            float turn = -rolled / Mathf.Max(0.01f, wheelRadius) * Mathf.Rad2Deg % 360f;
            foreach (Transform axle in axles) axle.localEulerAngles = new Vector3(0f, 0f, turn);
        }
    }
}
