using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 1인칭 마우스 시점: 영업 중에는 커서를 숨기고 화면 가운데에 고정, 마우스를 움직이는 만큼 바로 회전.
    /// 클릭·드래그 대상은 화면 가운데(조준점)로 정함 (InteractionController가 AimScreenPosition 사용).
    /// - 입력이 꺼지면(하루 결과·업그레이드 화면) 커서를 보여주고 회전 멈춤
    /// - Esc: 커서 풀기 (일시 해제) → 게임 화면을 다시 클릭하면 숨김.
    ///   GamePause가 있으면 Esc는 일시정지가 맡음 (EscapeReleasesCursor = false)
    /// 위치는 고정 (이동 없음).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraSettings settings;
        [Tooltip("이 입력이 꺼져 있으면 커서를 보여주고 회전하지 않음")]
        [SerializeField] private InteractionController input;

        /// <summary>false면 회전하지 않고 커서를 보여줌 (UI에서 직접 끌 때)</summary>
        public bool RotationEnabled { get; set; } = true;
        /// <summary>false면 Esc로 커서를 풀지 않음 (GamePause가 Esc를 일시정지로 씀)</summary>
        public bool EscapeReleasesCursor { get; set; } = true;
        /// <summary>커서가 숨겨지고 고정되어 마우스로 시점을 돌리는 중</summary>
        public bool CursorLocked { get; private set; }
        /// <summary>커서가 고정된 프레임. 다시 고정하려고 누른 클릭이 조작으로 처리되지 않게 씀</summary>
        public int LockedFrame { get; private set; } = -1;
        /// <summary>Esc로 커서를 푼 상태</summary>
        public bool IsReleasedByEscape { get; private set; }
        /// <summary>조준점 화면 좌표 (화면 가운데)</summary>
        public Vector2 AimScreenPosition => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        /// <summary>정면 기준 좌우 각도</summary>
        public float Yaw { get; private set; }
        /// <summary>아래 방향이 +인 위아래 각도</summary>
        public float Pitch { get; private set; }

        /// <summary>커서 고정 상태가 바뀜 (true = 숨김·고정, 조준점 표시)</summary>
        public event Action<bool> CursorLockChanged;

        private float baseYaw;
        private float targetYaw, targetPitch;

        private void Awake()
        {
            baseYaw = transform.eulerAngles.y;
            float pitch = transform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Pitch = targetPitch = pitch;
            Yaw = targetYaw = 0f;
        }

        private void OnDisable()
        {
            SetCursorLocked(false);
        }

        private void Update()
        {
            if (settings == null) return;
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;

            if (!EscapeReleasesCursor) IsReleasedByEscape = false;
            else if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) IsReleasedByEscape = true;
            // Esc로 푼 뒤 게임 화면을 클릭하면 다시 숨김
            if (IsReleasedByEscape && mouse != null && mouse.leftButton.wasPressedThisFrame && IsInsideScreen(mouse.position.ReadValue()))
                IsReleasedByEscape = false;

            bool active = RotationEnabled && !IsReleasedByEscape && Application.isFocused &&
                          (input == null || input.InputEnabled);
            SetCursorLocked(active);

            if (CursorLocked && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * settings.sensitivity;
                targetYaw = Mathf.Clamp(targetYaw + delta.x, -settings.yawLimit, settings.yawLimit);
                targetPitch = Mathf.Clamp(targetPitch - delta.y, settings.minPitch, settings.maxPitch);
            }

            float t = settings.smoothing <= 0f ? 1f : 1f - Mathf.Exp(-settings.smoothing * Time.unscaledDeltaTime);
            Yaw = Mathf.Lerp(Yaw, targetYaw, t);
            Pitch = Mathf.Lerp(Pitch, targetPitch, t);
            transform.rotation = Quaternion.Euler(Pitch, baseYaw + Yaw, 0f);
        }

        private void SetCursorLocked(bool locked)
        {
            if (locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else if (CursorLocked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (locked == CursorLocked) return;
            CursorLocked = locked;
            if (locked) LockedFrame = Time.frameCount;
            CursorLockChanged?.Invoke(locked);
        }

        private static bool IsInsideScreen(Vector2 pos) =>
            pos.x >= 0f && pos.y >= 0f && pos.x <= Screen.width && pos.y <= Screen.height;

        /// <summary>처음 시점(정면)으로 되돌림</summary>
        public void ResetView()
        {
            if (settings == null) return;
            targetYaw = 0f;
            targetPitch = settings.startPitch;
        }
    }
}
