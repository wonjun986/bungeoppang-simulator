using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 틀에서 꺼낸 붕어빵 오브젝트. 굽기 결과(Data) + 온도.
    /// 온도는 1(갓 나옴)에서 0(차가움)으로 내려가고, 보온통 안에서는 천천히 식음.
    /// 드래그·클릭 판정용 Collider 필요.
    /// </summary>
    public class Bungeoppang : MonoBehaviour
    {
        [SerializeField] private CoolingSettings cooling;
        [SerializeField] private BungeoppangData data;

        private bool coldNotified;

        public BungeoppangData Data => data;
        public FillingType Filling => data.filling;
        public float FrontDoneness => data.frontDoneness;
        public float BackDoneness => data.backDoneness;
        public bool Overflowed => data.overflowed;
        /// <summary>황금 붕어빵 (값 × CustomerSettings.goldenPriceScale)</summary>
        public bool IsGolden => data != null && data.golden;

        /// <summary>0~1. 1 = 갓 나옴</summary>
        public float Temperature { get; private set; } = 1f;
        public bool IsCold => cooling != null && Temperature < cooling.coldThreshold;
        /// <summary>들어 있는 보온통 (없으면 null)</summary>
        public Warmer Warmer { get; private set; }
        public bool InWarmer => Warmer != null;
        public bool IsHeld { get; private set; }

        /// <summary>온도가 식음 기준 아래로 처음 내려갔을 때</summary>
        public event Action<Bungeoppang> BecameCold;
        public event Action<Bungeoppang> PickedUp;
        /// <summary>놓였을 때 (가판대 위 또는 보온통·손님에게)</summary>
        public event Action<Bungeoppang> Dropped;

        private void Awake()
        {
            if (cooling == null)
                Debug.LogError($"[Bungeoppang] {name}: CoolingSettings가 연결되지 않았습니다.", this);
        }

        public void Init(BungeoppangData result)
        {
            data = result;
            Temperature = 1f;
            coldNotified = false;
        }

        private void Update()
        {
            if (cooling == null) return;

            // 보온통 업그레이드: 식는 시간이 길어짐 = 식는 속도를 나눔. 눈 오는 날은 보온통 밖에서만 더 빨리 식음
            float rate = cooling.CoolRate(InWarmer) * (InWarmer
                ? 1f / Mathf.Max(0.01f, GameModifiers.WarmerCooldown)
                : GameModifiers.WeatherCooling);
            Temperature = Mathf.Max(0f, Temperature - rate * Time.deltaTime);
            if (!coldNotified && IsCold)
            {
                coldNotified = true;
                BecameCold?.Invoke(this);
            }
        }

        // ---- InteractionController / Warmer가 호출 ----
        internal void NotifyPickedUp()
        {
            IsHeld = true;
            PickedUp?.Invoke(this);
        }

        internal void NotifyDropped()
        {
            IsHeld = false;
            Dropped?.Invoke(this);
        }

        internal void SetWarmer(Warmer warmer)
        {
            Warmer = warmer;
        }
    }
}
