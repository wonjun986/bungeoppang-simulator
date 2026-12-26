using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 업그레이드·이벤트(러시 타임 등)로 바뀐 배율 (게임 중에만, 설정 에셋 값은 안 바꿈).
    /// 각 시스템이 설정 값에 곱해서 씀. 새 게임(씬 로드)마다 UpgradeManager가 Reset.
    /// </summary>
    public static class GameModifiers
    {
        /// <summary>보온통 안에서 식는 시간 배율 (클수록 천천히 식음)</summary>
        public static float WarmerCooldown { get; internal set; } = 1f;
        /// <summary>굽는 속도 배율</summary>
        public static float BakeSpeed { get; internal set; } = 1f;
        /// <summary>반죽 붓는 속도 배율</summary>
        public static float PourSpeed { get; internal set; } = 1f;
        /// <summary>손님 인내심 시간 배율</summary>
        public static float Patience { get; internal set; } = 1f;
        /// <summary>손님 등장 간격 배율 (작을수록 자주)</summary>
        public static float CustomerInterval { get; internal set; } = 1f;

        // ---- 방에서 저금으로 강화 (StallWorkshop) ----
        /// <summary>다 익은 뒤(딱 좋음부터) 익는 시간 배율 (클수록 딱 좋은 시간이 길고 늦게 탐)</summary>
        public static float BakeHold { get; internal set; } = 1f;
        /// <summary>온열등 손님 인내심 시간 배율</summary>
        public static float StallPatience { get; internal set; } = 1f;
        /// <summary>간판 붕어빵 값 배율</summary>
        public static float StallPrice { get; internal set; } = 1f;

        // ---- 이벤트 (잠깐만 바뀜) ----
        /// <summary>러시 타임 손님 등장 간격 배율 (작을수록 자주)</summary>
        public static float RushInterval { get; internal set; } = 1f;
        /// <summary>러시 타임 붕어빵 값 배율</summary>
        public static float RushPrice { get; internal set; } = 1f;
        /// <summary>날씨(눈) 때문에 보온통 밖에서 식는 속도 배율 (클수록 빨리 식음)</summary>
        public static float WeatherCooling { get; internal set; } = 1f;
        /// <summary>날씨(눈) 손님 등장 간격 배율 (작을수록 자주)</summary>
        public static float WeatherInterval { get; internal set; } = 1f;

        /// <summary>피버 타임 동안 황금 붕어빵 확률 (0이면 MoldSettings.goldenChance 그대로)</summary>
        public static float GoldenChance { get; internal set; }

        // ---- 평판 (하루 시작 때 정해짐) ----
        /// <summary>평판 손님 등장 간격 배율 (작을수록 자주)</summary>
        public static float ReputationInterval { get; internal set; } = 1f;
        /// <summary>평판 팁 배율</summary>
        public static float ReputationTip { get; internal set; } = 1f;

        public static void Reset()
        {
            WarmerCooldown = 1f;
            BakeSpeed = 1f;
            PourSpeed = 1f;
            Patience = 1f;
            CustomerInterval = 1f;
            BakeHold = 1f;
            StallPatience = 1f;
            StallPrice = 1f;
            RushInterval = 1f;
            RushPrice = 1f;
            WeatherCooling = 1f;
            WeatherInterval = 1f;
            GoldenChance = 0f;
            ReputationInterval = 1f;
            ReputationTip = 1f;
        }

        // Play 시작할 때마다 초기화 (도메인 리로드가 꺼져 있어도 이전 Play 값이 남지 않게)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
