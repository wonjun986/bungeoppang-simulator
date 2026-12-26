using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 일시정지: 장사 중(영업·마감)이나 집에 가는 길·집 안에서 Esc를 누르면 게임 시간과 소리를 멈추고 커서를 보여줌. 다시 Esc 또는 Resume()으로 이어서.
    /// - 시간: Time.timeScale = 0 → 굽기·식기·인내심·영업 시간이 전부 멈춤 (각 시스템이 Time.deltaTime을 써서)
    /// - 소리: AudioListener.pause (버튼 소리만 예외, SoundPlayer.PlayUiClick)
    /// - 조작: 시점 회전을 끄면 커서가 풀리고 InteractionController가 들고 있던 것·붓던 것을 취소함
    /// - 장사 중에 창이 비활성화되면(Alt+Tab 등) 자동으로 일시정지 (DaySettings.pauseWhenWindowInactive). 돌아와도 자동으로 풀리지 않음
    /// 방에서 창(포장마차 강화, 손님 후기)이 열려 있으면 Esc는 일시정지 대신 창 닫기.
    /// 이 컴포넌트가 있으면 Esc는 "커서 풀기" 대신 일시정지 (FirstPersonCamera.EscapeReleasesCursor = false).
    /// 일시정지 화면은 GameUI(ScreenView)가 IsPaused를 보고 그림.
    /// </summary>
    public class GamePause : MonoBehaviour
    {
        [SerializeField] private DayManager dayManager;
        [SerializeField] private FirstPersonCamera look;
        [Tooltip("방에서 여는 창들 (Esc로 닫기, 없어도 됨)")]
        [SerializeField] private RoomWindow[] windows = new RoomWindow[0];

        private float timeScaleBefore = 1f;

        public bool IsPaused { get; private set; }
        /// <summary>지금 일시정지할 수 있음 (장사 중, 집에 가는 길, 집 안. 타이틀·결과·엔딩 화면에서는 안 됨)</summary>
        public bool CanPause => !IsPaused && dayManager != null &&
                                (dayManager.Phase == GamePhase.Open || dayManager.Phase == GamePhase.Closing ||
                                 dayManager.Phase == GamePhase.GoingHome || dayManager.Phase == GamePhase.AtHome);

        /// <summary>true = 멈춤, false = 이어서</summary>
        public event Action<bool> PauseChanged;

        private void Awake()
        {
            if (dayManager == null)
            {
                Debug.LogError($"[GamePause] {name}: DayManager가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }
            if (look != null) look.EscapeReleasesCursor = false;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (IsPaused) Resume();
            else if (!CloseWindow()) Pause();
        }

        private bool CloseWindow()
        {
            foreach (RoomWindow w in windows)
            {
                if (w == null || !w.IsOpen) continue;
                w.Close();
                return true;
            }
            return false;
        }

        // 창이 비활성화됨 (Alt+Tab, 다른 창 클릭). 돌아왔을 때 갑자기 흘러가지 않게 멈춘 채로 둠
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && dayManager != null && dayManager.Settings != null && dayManager.Settings.pauseWhenWindowInactive)
                Pause();
        }

        private void OnDisable()
        {
            // 씬을 다시 불러오거나 꺼질 때 멈춘 채로 남지 않게
            if (IsPaused) Resume();
        }

        /// <summary>멈춤. 멈출 수 없는 화면(CanPause = false)이면 false</summary>
        public bool Pause()
        {
            if (!CanPause) return false;
            IsPaused = true;
            timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (look != null) look.RotationEnabled = false;
            PauseChanged?.Invoke(true);
            return true;
        }

        /// <summary>이어서 하기 (커서는 다시 숨겨짐)</summary>
        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = timeScaleBefore;
            AudioListener.pause = false;
            if (look != null) look.RotationEnabled = true;
            PauseChanged?.Invoke(false);
        }

        /// <summary>일시정지 화면의 "처음부터 다시"(계속 장사는 "타이틀로"): 풀고 나서 씬을 다시 불러옴 (타이틀부터)</summary>
        public void RestartGame()
        {
            Resume();
            dayManager.RestartGame();
        }
    }
}
