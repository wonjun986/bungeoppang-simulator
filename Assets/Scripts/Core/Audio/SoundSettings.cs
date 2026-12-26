using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>소리 하나 (여러 파일을 넣으면 재생할 때마다 무작위로 하나)</summary>
    [Serializable]
    public class SoundCue
    {
        [Tooltip("여러 개면 재생할 때마다 무작위로 하나 (같은 소리 반복이 덜 거슬리게)")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("재생할 때마다 음 높이를 ± 이만큼 흔듦 (0 = 그대로)")]
        [Range(0f, 0.5f)] public float pitchJitter = 0.05f;

        public bool HasClip
        {
            get
            {
                if (clips == null) return false;
                foreach (AudioClip c in clips)
                {
                    if (c != null) return true;
                }
                return false;
            }
        }

        /// <summary>넣어둔 파일 중 하나 (없으면 null)</summary>
        public AudioClip Pick()
        {
            if (!HasClip) return null;
            for (int tries = 0; tries < 8; tries++)
            {
                AudioClip c = clips[UnityEngine.Random.Range(0, clips.Length)];
                if (c != null) return c;
            }
            foreach (AudioClip c in clips)
            {
                if (c != null) return c;
            }
            return null;
        }
    }

    /// <summary>
    /// 게임 소리 목록과 볼륨. 에셋은 Assets/Data/SoundSettings (Create > Bungeoppang > Sound Settings).
    /// 칸이 비어 있으면 그 소리는 조용히 건너뜀. 파일은 Assets/Audio에 넣고
    /// 메뉴 Bungeoppang > 사운드 자동 연결로 파일 이름(= 칸 이름, 예: flip.wav, flip_2.wav)에 맞춰 넣을 수 있음.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundSettings", menuName = "Bungeoppang/Sound Settings")]
    public class SoundSettings : ScriptableObject
    {
        [Header("볼륨")]
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float sfxVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Tooltip("틀 소리(붓기·굽기)가 틀 위치에서 들리는 정도 (0 = 어디서나 같게, 1 = 완전히 위치 따라)")]
        [Range(0f, 1f)] public float moldSpatialBlend = 0.5f;

        [Header("틀 (반복 재생)")]
        [Tooltip("반죽 붓는 동안 반복")]
        public SoundCue pour = new SoundCue();
        [Tooltip("틀에서 굽는 동안 반복 (지글지글)")]
        public SoundCue sizzle = new SoundCue { volume = 0.6f, pitchJitter = 0f };

        [Header("틀")]
        public SoundCue fillingAdded = new SoundCue();
        public SoundCue flip = new SoundCue();
        public SoundCue takeOut = new SoundCue();
        [Tooltip("반죽이 넘쳤을 때")]
        public SoundCue overflow = new SoundCue();
        [Tooltip("한 면이 탔을 때")]
        public SoundCue burnt = new SoundCue();

        [Header("붕어빵·도구")]
        [Tooltip("반죽·팥·슈크림 통을 눌러 도구를 바꿨을 때")]
        public SoundCue toolSelect = new SoundCue();
        [Tooltip("붕어빵을 집었을 때 (틀에서 꺼낼 때는 takeOut만)")]
        public SoundCue pickUp = new SoundCue();
        [Tooltip("가판대 위에 놓았을 때")]
        public SoundCue putDown = new SoundCue();
        public SoundCue warmerIn = new SoundCue();
        [Tooltip("보온통이 꽉 차서 못 넣었을 때")]
        public SoundCue warmerFull = new SoundCue();

        [Header("손님")]
        public SoundCue customerArrive = new SoundCue();
        [Tooltip("손님에게 붕어빵 하나를 건넸을 때")]
        public SoundCue serve = new SoundCue();
        [Tooltip("주문에 없는 속이라 거부했을 때")]
        public SoundCue customerReject = new SoundCue();
        [Tooltip("특이 주문(바삭하게 / 날개 붙은 걸로)대로 건넸을 때 (건네는 소리 serve와 같이 남)")]
        public SoundCue requestMet = new SoundCue();
        [Tooltip("진상 손님이 투덜댐: 덜 익음·탐·식은 붕어빵 퇴짜(없으면 customerReject), 주문 바꾸기")]
        public SoundCue pickyComplain = new SoundCue();
        [Tooltip("주문을 다 받고 떠날 때")]
        public SoundCue customerHappy = new SoundCue();
        [Tooltip("인내심이 다 떨어져 떠날 때")]
        public SoundCue customerAngry = new SoundCue();

        [Header("돈")]
        [Tooltip("손님이 가판대에 돈을 놓았을 때")]
        public SoundCue moneyDrop = new SoundCue();
        [Tooltip("돈을 눌러 돈통으로 날려 보낼 때")]
        public SoundCue moneyCollect = new SoundCue();
        [Tooltip("돈이 돈통에 들어갔을 때")]
        public SoundCue moneyDeposit = new SoundCue();

        [Header("하루 진행")]
        public SoundCue dayStart = new SoundCue();
        [Tooltip("영업 끝나기 직전 1초마다 (countdownSeconds초 전부터)")]
        public SoundCue countdownTick = new SoundCue { pitchJitter = 0f };
        [Min(0)] public int countdownSeconds = 10;
        [Tooltip("영업 시간이 끝나 마감 시작")]
        public SoundCue closing = new SoundCue();
        [Tooltip("목표 매출을 채우고 하루가 끝남")]
        public SoundCue dayPassed = new SoundCue();
        public SoundCue gameCleared = new SoundCue();
        [Tooltip("목표 매출 실패 (폐업)")]
        public SoundCue gameOver = new SoundCue();
        public SoundCue upgradeChosen = new SoundCue();
        [Tooltip("화면 버튼을 눌렀을 때")]
        public SoundCue uiClick = new SoundCue { pitchJitter = 0f };

        [Header("거스름돈")]
        [Tooltip("거스름돈 접시에서 돈을 하나 집어 줄 때")]
        public SoundCue changeCoin = new SoundCue();
        [Tooltip("거스름돈을 딱 맞게 다 줬을 때")]
        public SoundCue changeExact = new SoundCue();
        [Tooltip("거스름돈을 더 줬을 때")]
        public SoundCue changeOver = new SoundCue();

        [Header("이벤트")]
        [Tooltip("러시 타임 시작")]
        public SoundCue rushStart = new SoundCue { pitchJitter = 0f };
        [Tooltip("새 메뉴(고구마) 출시 날 장사 시작")]
        public SoundCue newMenu = new SoundCue { pitchJitter = 0f };
        [Tooltip("딱 좋게 뒤집음 (콤보 +1)")]
        public SoundCue comboUp = new SoundCue();
        [Tooltip("콤보가 끊김 (2콤보 이상일 때)")]
        public SoundCue comboBreak = new SoundCue();
        [Tooltip("오늘의 도전에서 별을 받음")]
        public SoundCue challengeStar = new SoundCue { pitchJitter = 0f };
        [Tooltip("피버 타임 시작")]
        public SoundCue feverStart = new SoundCue { pitchJitter = 0f };
        [Tooltip("시점 전환 (가까이 보기 / 전체 보기)")]
        public SoundCue viewChange = new SoundCue { volume = 0.5f };

        [Header("배경 (반복 재생)")]
        [Tooltip("배경음악")]
        public SoundCue music = new SoundCue { pitchJitter = 0f };
        [Tooltip("거리 소음 등 환경음")]
        public SoundCue ambience = new SoundCue { volume = 0.5f, pitchJitter = 0f };
        [Tooltip("눈 오는 날 바람 소리 (눈이 오는 동안만 반복)")]
        public SoundCue snowWind = new SoundCue { volume = 0.5f, pitchJitter = 0f };
    }
}
