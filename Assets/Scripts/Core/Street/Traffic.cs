using System.Collections.Generic;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 길에 자동차가 양쪽으로 지나다니게 함. 장식이라 충돌체가 없고 손님·조준에 영향 없음.
    /// 차선마다 무작위 간격으로 쉬고 있는 차를 하나 골라 들여보내고, 길 끝에 닿으면 다시 쉼. 앞차가 가까우면 속도를 맞춤.
    /// 게임 시간으로 움직여서 일시정지하면 같이 멈춤. 타이틀에서도 달림. 씬에 하나 (StreetBuilder가 Environment에 배치)
    /// </summary>
    public class Traffic : MonoBehaviour
    {
        private class Lane
        {
            public float z;
            public int direction;
            public float wait; // 다음 차가 들어오기까지 남은 초
            public readonly List<TrafficCar> cars = new List<TrafficCar>(); // 앞서 가는 차부터
        }

        [SerializeField] private TrafficSettings settings;
        [Tooltip("돌려 쓰는 차들. 모두 달리는 중이면 하나가 빠져나갈 때까지 새로 안 들어옴")]
        [SerializeField] private TrafficCar[] cars;
        [Tooltip("차도 높이 (월드 y)")]
        [SerializeField] private float roadY = -1.1f;

        private Lane[] lanes;
        private readonly List<TrafficCar> resting = new List<TrafficCar>();

        public TrafficSettings Settings => settings;
        /// <summary>모든 차 (쉬는 차는 꺼져 있음)</summary>
        public IReadOnlyList<TrafficCar> Cars => cars;
        /// <summary>지금 달리는 차 수</summary>
        public int DrivingCount => lanes == null ? 0 : lanes[0].cars.Count + lanes[1].cars.Count;

        private float RoadLength => settings.edgeX * 2f;

        private void Awake()
        {
            if (settings == null || cars == null || cars.Length == 0)
            {
                Debug.LogError($"[Traffic] {name}: TrafficSettings 또는 자동차가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }
            foreach (TrafficCar car in cars)
            {
                car.Leave();
                resting.Add(car);
            }
            lanes = new[] { new Lane { direction = 1 }, new Lane { direction = -1 } };
            if (settings.trafficEnabled) Fill();
            Update(); // 첫 화면부터 제자리에
        }

        private void Update()
        {
            if (!settings.trafficEnabled)
            {
                foreach (Lane lane in lanes) Clear(lane);
                return;
            }
            // 매 프레임 넣음: Inspector에서 바꾸면 바로 반영
            lanes[0].z = settings.nearLaneZ;
            lanes[1].z = settings.farLaneZ;
            foreach (Lane lane in lanes)
            {
                Drive(lane, Time.deltaTime);
                lane.wait -= Time.deltaTime;
                if (lane.wait <= 0f && Enter(lane, 0f)) lane.wait = NextInterval();
            }
        }

        // 시작할 때 이미 달리고 있던 것처럼 길을 채움 (두 차선에 번갈아. 한쪽이 차를 다 쓰지 않게)
        private void Fill()
        {
            var next = new float[lanes.Length];
            for (int i = 0; i < lanes.Length; i++) next[i] = RoadLength - Random.Range(0f, 20f);
            for (int n = 0; resting.Count > 1 && n < cars.Length * 2; n++)
            {
                int i = n % lanes.Length;
                if (next[i] <= 0f) continue;
                Enter(lanes[i], next[i]);
                next[i] -= NextInterval() * settings.speed.y;
            }
            foreach (Lane lane in lanes) lane.wait = Random.Range(0f, settings.interval.x);
        }

        private bool Enter(Lane lane, float along)
        {
            if (resting.Count == 0) return false;
            int last = lane.cars.Count - 1;
            TrafficCar car = resting[Random.Range(0, resting.Count)];
            // 들어올 자리가 막혔으면 기다림
            if (last >= 0 && lane.cars[last].Along - along < Room(lane.cars[last], car) + settings.minGap) return false;
            resting.Remove(car);
            lane.cars.Add(car);
            car.Enter(along, Random.Range(settings.speed.x, settings.speed.y));
            Place(lane, car);
            return true;
        }

        private void Drive(Lane lane, float dt)
        {
            for (int i = 0; i < lane.cars.Count; i++)
            {
                TrafficCar car = lane.cars[i];
                float target = car.Cruise, limit = float.MaxValue;
                if (i > 0) // 앞차가 있음
                {
                    TrafficCar ahead = lane.cars[i - 1];
                    limit = ahead.Along - Room(ahead, car) - settings.minGap;
                    float free = limit - car.Along;
                    if (free < settings.followDistance)
                        target = Mathf.Min(target, Mathf.Lerp(ahead.Speed * 0.6f, Mathf.Max(ahead.Speed, target), free / Mathf.Max(0.01f, settings.followDistance)));
                }
                car.Drive(target, settings.acceleration, limit, dt);
                Place(lane, car);
            }
            while (lane.cars.Count > 0 && lane.cars[0].Along >= RoadLength) Rest(lane, lane.cars[0]);
        }

        private void Rest(Lane lane, TrafficCar car)
        {
            lane.cars.Remove(car);
            resting.Add(car);
            car.Leave();
        }

        private void Clear(Lane lane)
        {
            while (lane.cars.Count > 0) Rest(lane, lane.cars[0]);
        }

        private void Place(Lane lane, TrafficCar car) =>
            car.Place((car.Along - settings.edgeX) * lane.direction, roadY, lane.z, lane.direction, settings.bounce);

        private static float Room(TrafficCar a, TrafficCar b) => (a.Length + b.Length) * 0.5f;

        private float NextInterval() => Random.Range(settings.interval.x, settings.interval.y);
    }
}
