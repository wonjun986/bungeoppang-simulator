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
    /// - 시점 전환 (T37): 휠 앞으로·오른쪽 클릭 → 조준점이 가리키는 쪽(보온통 / 틀 앞 / 재료·돈통)으로 가까이,
    ///   휠 뒤로·다시 오른쪽 클릭 → 전체 보기. 걸어 다니는 게 아니라 정해진 자리로 몸을 숙이는 것.
    ///   하루가 끝나 입력이 꺼지면 전체 보기로 돌아감. 자리는 CameraSettings.closeViews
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

        /// <summary>가까이 보기 번호 (CameraSettings.closeViews 순서, -1 = 전체 보기)</summary>
        public int CurrentView { get; private set; } = -1;
        public bool IsCloseView => CurrentView >= 0;
        /// <summary>지금 보기 이름 ("전체", "보온통", "틀 앞", "재료·돈통")</summary>
        public string CurrentViewName => IsCloseView ? settings.closeViews[CurrentView].name : "전체";

        /// <summary>커서 고정 상태가 바뀜 (true = 숨김·고정, 조준점 표시)</summary>
        public event Action<bool> CursorLockChanged;
        /// <summary>시점이 바뀜 (새 번호, -1 = 전체 보기)</summary>
        public event Action<int> ViewChanged;

        private float baseYaw;
        private float targetYaw, targetPitch;
        private Vector3 homePosition;

        private void Awake()
        {
            homePosition = transform.position;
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

            bool inputOn = input == null || input.InputEnabled;
            bool active = RotationEnabled && !IsReleasedByEscape && Application.isFocused && inputOn;
            SetCursorLocked(active);
            // 하루 결과·타이틀 화면: 전체 보기로 (다음 날은 전체 보기에서 시작)
            if (!inputOn && IsCloseView) SetView(-1);

            if (CursorLocked && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * settings.sensitivity;
                targetYaw = Mathf.Clamp(targetYaw + delta.x, -settings.yawLimit, settings.yawLimit);
                targetPitch = Mathf.Clamp(targetPitch - delta.y, settings.minPitch, settings.maxPitch);

                if (settings.viewSwitchEnabled)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (scroll > 0.01f) ZoomIn();
                    else if (scroll < -0.01f) ZoomOut();
                    if (mouse.rightButton.wasPressedThisFrame)
                    {
                        if (IsCloseView) ZoomOut();
                        else ZoomIn();
                    }
                }
            }

            float t = settings.smoothing <= 0f ? 1f : 1f - Mathf.Exp(-settings.smoothing * Time.unscaledDeltaTime);
            Yaw = Mathf.Lerp(Yaw, targetYaw, t);
            Pitch = Mathf.Lerp(Pitch, targetPitch, t);
            transform.rotation = Quaternion.Euler(Pitch, baseYaw + Yaw, 0f);

            Vector3 eye = IsCloseView ? settings.closeViews[CurrentView].eye : homePosition;
            float m = settings.viewMoveSmoothing <= 0f ? 1f : 1f - Mathf.Exp(-settings.viewMoveSmoothing * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, eye, m);
        }

        /// <summary>조준점이 가리키는 쪽 가까이 보기로 (이미 그 자리면 그대로)</summary>
        public void ZoomIn()
        {
            if (settings == null) return;
            int view = settings.PickView(AimPoint().x);
            if (view >= 0) SetView(view);
        }

        /// <summary>전체 보기로 (지금 보던 곳을 계속 바라봄)</summary>
        public void ZoomOut() => SetView(-1);

        /// <summary>시점 바꾸기 (-1 = 전체 보기, 0~ = CameraSettings.closeViews 번호)</summary>
        public void SetView(int index)
        {
            if (settings == null || settings.closeViews == null) return;
            if (index < -1 || index >= settings.closeViews.Length || index == CurrentView) return;
            if (index >= 0) LookFrom(settings.closeViews[index].eye, settings.closeViews[index].lookAt);
            else LookFrom(homePosition, AimPoint());
            CurrentView = index;
            ViewChanged?.Invoke(index);
        }

        /// <summary>eye에서 point를 보는 각도로 회전 목표를 맞춤 (좌우·위아래 제한 안에서)</summary>
        private void LookFrom(Vector3 eye, Vector3 point)
        {
            Vector3 d = point - eye;
            float yaw = Mathf.DeltaAngle(baseYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            targetYaw = Mathf.Clamp(yaw, -settings.yawLimit, settings.yawLimit);
            targetPitch = Mathf.Clamp(pitch, settings.minPitch, settings.maxPitch);
        }

        /// <summary>조준점이 가리키는 곳: 가판대 윗면 높이와 만나는 점 (위를 보면 앞쪽 먼 점)</summary>
        private Vector3 AimPoint()
        {
            Vector3 o = transform.position, f = transform.forward;
            if (f.y < -0.05f)
            {
                float dist = (settings.viewPickHeight - o.y) / f.y;
                if (dist > 0f) return o + f * dist;
            }
            return o + f * 8f;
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

        /// <summary>처음 시점(전체 보기, 정면)으로 되돌림</summary>
        public void ResetView()
        {
            if (settings == null) return;
            SetView(-1);
            targetYaw = 0f;
            targetPitch = settings.startPitch;
        }
    }
}
