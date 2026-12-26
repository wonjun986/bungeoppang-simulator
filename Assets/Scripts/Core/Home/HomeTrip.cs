using System;
using System.Collections;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 장사 끝나고 집에 갔다 오기 (목표를 채운 날, 마지막 날 빼고).
    /// 1. GoingHome: 골목 집의 벽등이 켜지고 문을 누를 수 있음 → WASD로 걸어가 문을 누름 → 화면이 어두워졌다가 집 안
    /// 2. DayResult: 집 안에서 하루 결과 + 업그레이드 (화면은 ScreenView, DayManager.ArriveHome으로 넘어감)
    /// 3. AtHome: 집 안을 걸어 다님 → 이불을 누름 → 자고 다음 날 (DayManager.StartNextDay)
    /// 집 안 방(room)은 집에 있을 때만 켜짐. 문·방 모델은 HomeBuilder가 만들고, 여기는 순서만 맡음.
    /// 화면 어둡게·안내 글자는 UI(HomeView)가 Fade·FadeText·Target을 읽어서 그림.
    /// </summary>
    public class HomeTrip : MonoBehaviour
    {
        [SerializeField] private HomeSettings settings;
        [SerializeField] private DayManager dayManager;
        [SerializeField] private InteractionController input;
        [SerializeField] private FirstPersonCamera look;
        [Tooltip("문 옆 벽등의 불빛 (장사가 끝나면 켜짐. 문은 늘 보임)")]
        [SerializeField] private GameObject doorLamp;
        [SerializeField] private ClickSpot door;
        [Tooltip("집 안 방 전체 (집에 있을 때만 켜짐). 이 위치가 방 바닥 가운데")]
        [SerializeField] private GameObject room;
        [SerializeField] private ClickSpot bed;
        [Tooltip("땅 높이 (월드 Y)")]
        [SerializeField] private float groundY = -1f;

        private bool changing; // 문을 열고 들어가는 중 / 자는 중

        public HomeSettings Settings => settings;
        /// <summary>집에 가는 길이거나 집에서 쉬는 중 (WASD로 자유롭게 걷는 때)</summary>
        public bool IsWalking => dayManager != null && (dayManager.Phase == GamePhase.GoingHome || dayManager.Phase == GamePhase.AtHome);
        /// <summary>집 안에 있음 (결과 화면 포함)</summary>
        public bool IsInside { get; private set; }
        /// <summary>지금 가서 누를 곳 (집 문 / 이불). 없으면 null</summary>
        public ClickSpot Target => changing || !IsWalking ? null : dayManager.Phase == GamePhase.GoingHome ? door : bed;
        /// <summary>화면 어두운 정도 (0 = 그대로, 1 = 깜깜)</summary>
        public float Fade { get; private set; }
        /// <summary>깜깜할 때 가운데 글자 (없으면 빈 글자)</summary>
        public string FadeText { get; private set; } = "";

        /// <summary>집에 들어옴 (화면이 깜깜할 때)</summary>
        public event Action Entered;
        /// <summary>이불을 눌러 자기 시작함</summary>
        public event Action Slept;

        private void Awake()
        {
            if (settings == null || dayManager == null || input == null || look == null || doorLamp == null || door == null || room == null || bed == null)
            {
                Debug.LogError($"[HomeTrip] {name}: 설정·DayManager·입력·카메라·벽등·문·방·이불 중 연결 안 된 것이 있습니다.", this);
                enabled = false;
                return;
            }
            OpenDoor(false);
            room.SetActive(false);
        }

        private void OnEnable()
        {
            if (settings == null || dayManager == null || door == null || bed == null) return;
            dayManager.HasHome = settings.homeEnabled;
            dayManager.PhaseChanged += OnPhaseChanged;
            door.Clicked += OnDoorClicked;
            bed.Clicked += OnBedClicked;
        }

        private void OnDisable()
        {
            if (dayManager != null)
            {
                dayManager.HasHome = false;
                dayManager.PhaseChanged -= OnPhaseChanged;
            }
            if (door != null) door.Clicked -= OnDoorClicked;
            if (bed != null) bed.Clicked -= OnBedClicked;
        }

        private void OnPhaseChanged(GamePhase from, GamePhase to)
        {
            switch (to)
            {
                case GamePhase.GoingHome:
                    door.MaxDistance = settings.clickDistance;
                    OpenDoor(true);
                    look.EnterZone(settings.street, new Vector3(0f, groundY, 0f));
                    input.SpotsOnly = true;
                    input.InputEnabled = true;
                    break;
                case GamePhase.AtHome:
                    bed.MaxDistance = settings.clickDistance;
                    bed.Available = true;
                    input.SpotsOnly = true;
                    input.InputEnabled = true;
                    break;
                case GamePhase.Open:
                    BackToStall();
                    break;
            }
        }

        // 장사 중에는 문이 보이기만 하고 눌리지 않음. 벽등이 켜지면 들어갈 수 있다는 뜻
        private void OpenDoor(bool open)
        {
            doorLamp.SetActive(open);
            door.Available = open;
        }

        private void OnDoorClicked(ClickSpot spot)
        {
            GoInside();
        }

        /// <summary>집 안으로 들어감 (문을 눌렀거나 발표자 단축키 F7로 걷기를 건너뜀). 집에 가는 길이 아니거나 이미 들어가는 중이면 false</summary>
        public bool GoInside()
        {
            if (!isActiveAndEnabled || changing || dayManager.Phase != GamePhase.GoingHome) return false;
            StartCoroutine(EnterHome());
            return true;
        }

        private void OnBedClicked(ClickSpot spot)
        {
            GoToSleep();
        }

        /// <summary>자고 다음 날로 (이불을 눌렀거나 발표자 단축키 F7). 집에서 쉬는 중이 아니거나 이미 자는 중이면 false</summary>
        public bool GoToSleep()
        {
            if (!isActiveAndEnabled || changing || dayManager.Phase != GamePhase.AtHome) return false;
            StartCoroutine(Sleep());
            return true;
        }

        /// <summary>저장한 곳부터: 깜깜한 화면에서 방 안으로. resultSeen = false면 하루 결과부터, true면 바로 쉬는 중. 타이틀이 아니거나 집이 꺼져 있으면 false</summary>
        internal bool Resume(bool resultSeen)
        {
            if (!isActiveAndEnabled || !dayManager.HasHome || changing) return false;
            if (!dayManager.ResumeAt(resultSeen ? GamePhase.AtHome : GamePhase.GoingHome)) return false;
            Fade = 1f;
            StartCoroutine(EnterHome());
            return true;
        }

        private IEnumerator EnterHome()
        {
            changing = true;
            door.Available = false;
            yield return FadeTo(1f);

            IsInside = true;
            room.SetActive(true);
            Vector3 origin = room.transform.position;
            look.EnterZone(settings.room, origin);
            look.Teleport(origin + new Vector3(settings.enterPosition.x, settings.room.eyeHeight, settings.enterPosition.y),
                settings.enterLook.x, settings.enterLook.y);
            Entered?.Invoke();
            yield return FadeTo(0f);
            if (dayManager.Phase == GamePhase.AtHome) // 이어서 하기: 결과는 이미 봄
            {
                changing = false;
                yield break;
            }

            yield return new WaitForSeconds(settings.resultDelay);
            input.InputEnabled = false; // 결과 화면: 커서 보이기
            changing = false;
            dayManager.ArriveHome();
        }

        private IEnumerator Sleep()
        {
            changing = true;
            bed.Available = false;
            FadeText = settings.sleepText;
            Slept?.Invoke();
            yield return FadeTo(1f);
            yield return new WaitForSeconds(settings.sleepSeconds);
            FadeText = "";
            dayManager.StartNextDay(); // → Open → BackToStall
            yield return FadeTo(0f);
            changing = false;
        }

        /// <summary>가판대로: 벽등·방을 끄고 카메라를 처음 자리로</summary>
        private void BackToStall()
        {
            IsInside = false;
            OpenDoor(false);
            room.SetActive(false);
            input.SpotsOnly = false;
            look.LeaveZone();
        }

        private IEnumerator FadeTo(float target)
        {
            float speed = 1f / Mathf.Max(0.01f, settings.fadeSeconds);
            while (!Mathf.Approximately(Fade, target))
            {
                Fade = Mathf.MoveTowards(Fade, target, speed * Time.deltaTime);
                yield return null;
            }
        }
    }
}
