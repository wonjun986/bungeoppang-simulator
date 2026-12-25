using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>하루 진행 조정 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Day Settings)</summary>
    [CreateAssetMenu(fileName = "DaySettings", menuName = "Bungeoppang/Day Settings")]
    public class DaySettings : ScriptableObject
    {
        [Header("하루")]
        [Tooltip("하루 장사 시간 (초). 끝나면 새 손님이 안 옴")]
        public float dayLengthSeconds = 180f;
        [Tooltip("마감 후 마지막 손님이 떠난 다음, 가판대 돈을 챙길 시간 (초). 돈을 다 챙기면 바로 끝남")]
        public float moneyGraceSeconds = 5f;

        [Header("목표 매출 (하루 수 = 배열 길이)")]
        [Tooltip("날마다 목표 매출. 못 채우면 폐업, 마지막 날까지 채우면 클리어")]
        public int[] dailyTargets = { 6000, 9000, 12000, 15000, 18000 };

        [Header("시작")]
        [Tooltip("Play를 누르면 타이틀 없이 1일차를 바로 시작 (테스트용). 끄면 타이틀 화면의 장사 시작 버튼으로 시작")]
        public bool autoStartFirstDay = true;

        [Header("시연 모드 (타이틀의 시연 모드 버튼, 발표 3~5분용)")]
        [Tooltip("시연 모드 하루 장사 시간 (초)")]
        public float demoDayLengthSeconds = 60f;
        [Tooltip("시연 모드 날마다 목표 매출 (하루 수 = 배열 길이)")]
        public int[] demoDailyTargets = { 2000, 3000, 4000 };

        [Header("러시 타임 (영업 끝나기 전 손님이 몰려옴)")]
        public bool rushEnabled = true;
        [Tooltip("영업 끝나기 몇 초 전부터 러시 타임")]
        public float rushSeconds = 30f;
        [Tooltip("시연 모드에서 영업 끝나기 몇 초 전부터")]
        public float demoRushSeconds = 15f;
        [Tooltip("러시 타임 손님 등장 간격 배율 (작을수록 자주)")]
        [Range(0.1f, 1f)] public float rushIntervalScale = 0.4f;
        [Tooltip("러시 타임에 판 붕어빵 값 배율 (1.2 = +20%)")]
        public float rushPriceBonus = 1.2f;

        [Header("날씨 (눈 오는 날)")]
        public bool snowEnabled = true;
        [Tooltip("눈 오는 날 (1일차부터 셈)")]
        public int[] snowDays = { 3, 5 };
        [Tooltip("시연 모드에서 눈 오는 날")]
        public int[] demoSnowDays = { 2 };
        [Tooltip("눈 오는 날 보온통 밖에서 식는 속도 배율 (클수록 빨리 식음. 보온통 안은 그대로)")]
        [Range(1f, 3f)] public float snowCoolingScale = 1.6f;
        [Tooltip("눈 오는 날 손님 등장 간격 배율 (작을수록 자주: 추우면 붕어빵 생각이 남)")]
        [Range(0.3f, 1.5f)] public float snowIntervalScale = 0.85f;

        [Header("새 메뉴 (고구마 붕어빵)")]
        public bool newMenuEnabled = true;
        [Tooltip("고구마가 메뉴에 오르는 날 (그날부터 계속, 1일차부터 셈)")]
        public int newMenuDay = 4;
        [Tooltip("시연 모드에서 고구마가 메뉴에 오르는 날")]
        public int demoNewMenuDay = 3;

        [Header("발표자 단축키 (F1 장사 끝내기, F2 목표 채우기, F4~F6 손님 부르기, F7 집까지 바로 가기·바로 자기)")]
        public bool presenterKeys = true;

        [Header("일시정지")]
        [Tooltip("장사 중에 게임 창이 비활성화되면(Alt+Tab, 다른 창 클릭) 자동으로 일시정지")]
        public bool pauseWhenWindowInactive = true;

        public int DayCount => dailyTargets != null ? dailyTargets.Length : 0;

        /// <summary>1부터 세는 날의 목표 매출</summary>
        public int TargetFor(int day) => TargetFor(day, false);

        /// <summary>1부터 세는 날의 목표 매출 (demo = 시연 모드)</summary>
        public int TargetFor(int day, bool demo)
        {
            int[] targets = Targets(demo);
            if (targets == null || targets.Length == 0) return 0;
            return targets[Mathf.Clamp(day - 1, 0, targets.Length - 1)];
        }

        public int DayCountFor(bool demo) => Targets(demo)?.Length ?? 0;
        public float DayLength(bool demo) => demo ? demoDayLengthSeconds : dayLengthSeconds;
        public float RushSeconds(bool demo) => demo ? demoRushSeconds : rushSeconds;

        /// <summary>그날 고구마가 메뉴에 있는지 (demo = 시연 모드)</summary>
        public bool HasNewMenu(int day, bool demo) => newMenuEnabled && day >= (demo ? demoNewMenuDay : newMenuDay);

        /// <summary>그날 고구마가 처음 메뉴에 오르는지</summary>
        public bool IsNewMenuDay(int day, bool demo) => newMenuEnabled && day == (demo ? demoNewMenuDay : newMenuDay);

        /// <summary>1부터 세는 날에 눈이 오는지 (demo = 시연 모드)</summary>
        public bool IsSnowDay(int day, bool demo)
        {
            int[] days = demo ? demoSnowDays : snowDays;
            return snowEnabled && days != null && System.Array.IndexOf(days, day) >= 0;
        }

        private int[] Targets(bool demo) =>
            demo && demoDailyTargets != null && demoDailyTargets.Length > 0 ? demoDailyTargets : dailyTargets;
    }
}
