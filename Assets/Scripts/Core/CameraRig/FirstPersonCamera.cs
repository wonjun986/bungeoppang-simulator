using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 1인칭 마우스 시점: 영업 중에는 커서를 숨기고 화면 가운데에 고정, 마우스를 움직이는 만큼 바로 회전.
    /// 좌우는 제한 없이 한 바퀴 다 돌아감 (T84), 위아래만 제한.
    /// 클릭·드래그 대상은 화면 가운데(조준점)로 정함 (InteractionController가 AimScreenPosition 사용).
    /// - 입력이 꺼지면(하루 결과·업그레이드 화면) 커서를 보여주고 회전 멈춤
    /// - Esc: 커서 풀기 (일시 해제) → 게임 화면을 다시 클릭하면 숨김.
    ///   GamePause가 있으면 Esc는 일시정지가 맡음 (EscapeReleasesCursor = false)
    /// - 시점 전환 (T37): 휠 앞으로·오른쪽 클릭 → 조준점이 가리키는 쪽(보온통 / 틀 앞 / 재료·돈통)으로 가까이,
    ///   휠 뒤로·다시 오른쪽 클릭 → 전체 보기. 걸어 다니는 게 아니라 정해진 자리로 몸을 숙이는 것.
    ///   하루가 끝나 입력이 꺼지면 전체 보기·정면으로 돌아감. 자리는 CameraSettings.closeViews
    /// - 이동 (T41): WASD·방향키로 가판대 뒤를 걸어 다님 (바라보는 방향 기준, 높이는 그대로, 범위는 CameraSettings).
    ///   가까이 보기 중에 걸으면 그 자리에서 걷기로 돌아옴. 하루가 끝나면 처음 자리로
    /// - 가판대 밖 (T46): EnterZone으로 걷는 곳을 바꿈 (집에 가는 길, 집 안). 시점 전환은 꺼짐.
    ///   입력이 꺼져도(집에서 결과 화면) 그 자리에 그대로. LeaveZone으로 가판대 처음 자리로 돌아옴
    /// </summary>
    [DefaultExecutionOrder(-100)] // 시점을 먼저 돌린 뒤에 조준하고 든 붕어빵 자리를 잡게 순서를 고정 (바뀌면 고개를 돌릴 때 붕어빵이 떨림)
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraSettings settings;
        [Tooltip("이 입력이 꺼져 있으면 커서를 보여주고 회전하지 않음")]
        [SerializeField] private InteractionController input;

        private const string LookSpeedKey = "Bungeoppang.LookSpeed";

        public CameraSettings Settings => settings;
        /// <summary>플레이어가 고른 마우스 빠르기 배율 (1 = CameraSettings.sensitivity 그대로). 이 컴퓨터에 저장돼서 다시 켜도 그대로</summary>
        public float LookSpeed { get; private set; } = 1f;
        /// <summary>마우스 빠르기가 바뀜 (새 배율)</summary>
        public event Action<float> LookSpeedChanged;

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
        /// <summary>정면 기준 좌우 각도 (-180 ~ 180)</summary>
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

        /// <summary>WASD로 걷는 중</summary>
        public bool IsWalking => walkVelocity.sqrMagnitude > 0.01f;
        /// <summary>걷는 자리 (전체 보기일 때 눈 위치). 하루가 시작될 때는 처음 자리</summary>
        public Vector3 WalkPosition => homePosition;
        /// <summary>가판대 밖을 걷는 중 (집에 가는 길, 집 안)</summary>
        public bool InZone => zone != null;

        private float baseYaw;
        private float targetYaw, targetPitch;
        private Vector3 startPosition, homePosition;
        private Vector3 walkVelocity;
        // 가판대 밖 걷는 곳 (null = 가판대 뒤)과 그 기준점
        private WalkZone zone;
        private Vector3 zoneOrigin;
        // 시점을 바꿀 때만 생기는 위치 차이 (점점 줄어서 부드럽게 옮겨감). 걸을 때는 바로 따라가게 따로 둠
        private Vector3 viewOffset;

        private void Awake()
        {
            startPosition = homePosition = transform.position;
            baseYaw = transform.eulerAngles.y;
            float pitch = transform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            Pitch = targetPitch = pitch;
            Yaw = targetYaw = 0f;
            if (settings != null) LookSpeed = settings.ClampLookSpeed(PlayerPrefs.GetFloat(LookSpeedKey, 1f));
        }

        /// <summary>마우스 빠르기 바꾸기 (배율, CameraSettings.lookSpeedRange 안에서)</summary>
        public void SetLookSpeed(float speed)
        {
            if (settings == null) return;
            speed = settings.ClampLookSpeed(speed);
            if (Mathf.Approximately(speed, LookSpeed)) return;
            LookSpeed = speed;
            PlayerPrefs.SetFloat(LookSpeedKey, speed);
            LookSpeedChanged?.Invoke(speed);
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
            // 하루 결과·타이틀·엔딩 화면: 전체 보기, 처음 자리에서 정면으로 (다음 날도 여기서 시작). 집 안에서는 그 자리에
            if (!inputOn && zone == null)
            {
                if (IsCloseView) SetView(-1);
                if (homePosition != startPosition) MoveHome(startPosition);
                targetYaw = 0f;
                targetPitch = settings.startPitch;
            }

            if (CursorLocked && mouse != null)
            {
                Turn(mouse.delta.ReadValue());

                if (settings.viewSwitchEnabled && zone == null)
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

            float dt = Time.unscaledDeltaTime;
            float t = settings.smoothing <= 0f ? 1f : 1f - Mathf.Exp(-settings.smoothing * dt);
            Yaw = Mathf.Lerp(Yaw, targetYaw, t);
            Pitch = Mathf.Lerp(Pitch, targetPitch, t);
            if (Mathf.Abs(Yaw) > 180f)
            {
                // 뒤를 지나면 두 각도를 같이 한 바퀴 되돌림 (화면은 그대로, 정면으로 돌아올 때 가까운 쪽으로 돌게)
                float turn = Mathf.Sign(Yaw) * 360f;
                Yaw -= turn;
                targetYaw -= turn;
            }
            transform.rotation = Quaternion.Euler(Pitch, baseYaw + Yaw, 0f);

            Walk(CursorLocked ? ReadMove(keyboard) : Vector2.zero, dt);

            Vector3 eye = IsCloseView ? settings.closeViews[CurrentView].eye : homePosition;
            viewOffset = settings.viewMoveSmoothing <= 0f ? Vector3.zero : viewOffset * Mathf.Exp(-settings.viewMoveSmoothing * dt);
            transform.position = eye + viewOffset;
        }

        /// <summary>마우스가 움직인 만큼 고개를 돌림 (픽셀). 좌우는 제한 없음</summary>
        private void Turn(Vector2 mouseMove)
        {
            mouseMove *= settings.sensitivity * LookSpeed;
            targetYaw += mouseMove.x;
            targetPitch = Mathf.Clamp(targetPitch - mouseMove.y,
                zone != null ? zone.minPitch : settings.minPitch, zone != null ? zone.maxPitch : settings.maxPitch);
        }

        // ---- 이동 ----
        private Vector2 ReadMove(Keyboard keyboard)
        {
            if (keyboard == null || (!settings.moveEnabled && zone == null)) return Vector2.zero; // 집에 가는 길은 걸어야만 함
            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                      (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
            float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                      (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        private void Walk(Vector2 move, float dt)
        {
            // 가까이 보기 중에 걸으면: 지금 자리(높이는 원래 눈높이)에서 걷기 시작
            if (move != Vector2.zero && IsCloseView)
            {
                Vector3 here = transform.position;
                homePosition = ClampWalk(new Vector3(here.x, startPosition.y, here.z));
                viewOffset = here - homePosition;
                CurrentView = -1;
                ViewChanged?.Invoke(-1);
            }

            // 바라보는 방향 기준 (위아래는 빼고)
            Quaternion facing = Quaternion.Euler(0f, baseYaw + Yaw, 0f);
            Vector3 target = (facing * new Vector3(move.x, 0f, move.y)) * (settings.moveSpeed * (zone != null ? zone.speedScale : 1f));
            float k = settings.moveAcceleration <= 0f ? 1f : 1f - Mathf.Exp(-settings.moveAcceleration * dt);
            walkVelocity = Vector3.Lerp(walkVelocity, target, k);
            if (walkVelocity.sqrMagnitude < 0.0001f) walkVelocity = Vector3.zero;
            if (walkVelocity == Vector3.zero || IsCloseView) return;

            Vector3 next = homePosition + walkVelocity * dt;
            Vector3 clamped = ClampWalk(next);
            // 범위 끝에 닿은 쪽은 멈춤 (벽에 미끄러지듯)
            if (!Mathf.Approximately(clamped.x, next.x)) walkVelocity.x = 0f;
            if (!Mathf.Approximately(clamped.z, next.z)) walkVelocity.z = 0f;
            homePosition = clamped;
        }

        private Vector3 ClampWalk(Vector3 p) => zone != null
            ? zone.Clamp(p - zoneOrigin) + zoneOrigin
            : new Vector3(
                Mathf.Clamp(p.x, settings.moveMin.x, settings.moveMax.x),
                p.y,
                Mathf.Clamp(p.z, settings.moveMin.y, settings.moveMax.y));

        // ---- 가판대 밖 (집에 가는 길, 집 안) ----
        /// <summary>
        /// 걷는 곳을 바꿈. 지금 서 있는 자리에서 이어서 걷고(범위 밖이면 가장 가까운 곳으로) 눈높이는 부드럽게 바뀜.
        /// origin = 그 곳의 기준점 (바닥 높이)
        /// </summary>
        public void EnterZone(WalkZone newZone, Vector3 origin)
        {
            if (newZone == null) return;
            SetView(-1);
            zone = newZone;
            zoneOrigin = origin;
            Vector3 p = ClampWalk(homePosition);
            p.y = origin.y + newZone.eyeHeight;
            MoveHome(p);
            targetPitch = Mathf.Min(targetPitch, newZone.enterPitch);
        }

        /// <summary>바로 옮김 (화면이 깜깜할 때). yaw = 월드 좌우 각도, pitch = 아래가 +</summary>
        public void Teleport(Vector3 eye, float yaw, float pitch)
        {
            CurrentView = -1;
            homePosition = eye;
            walkVelocity = Vector3.zero;
            viewOffset = Vector3.zero;
            Yaw = targetYaw = Mathf.DeltaAngle(baseYaw, yaw);
            Pitch = targetPitch = pitch;
            transform.SetPositionAndRotation(eye, Quaternion.Euler(Pitch, baseYaw + Yaw, 0f));
        }

        /// <summary>가판대 처음 자리로 돌아옴 (바로)</summary>
        public void LeaveZone()
        {
            if (zone == null) return;
            zone = null;
            Teleport(startPosition, baseYaw, settings.startPitch);
        }

        /// <summary>걷는 자리를 옮김 (부드럽게 따라감)</summary>
        private void MoveHome(Vector3 p)
        {
            viewOffset = transform.position - p;
            homePosition = p;
            walkVelocity = Vector3.zero;
        }

        /// <summary>조준점이 가리키는 쪽 가까이 보기로 (이미 그 자리면 그대로)</summary>
        public void ZoomIn()
        {
            if (settings == null || zone != null) return;
            int view = settings.PickView(AimPoint().x);
            if (view >= 0) SetView(view);
        }

        /// <summary>전체 보기로 (가판대를 보던 중이면 보던 곳을 계속 바라보고, 옆이나 뒤를 보던 중이면 그 방향 그대로)</summary>
        public void ZoomOut() => SetView(-1);

        /// <summary>시점 바꾸기 (-1 = 전체 보기, 0~ = CameraSettings.closeViews 번호)</summary>
        public void SetView(int index)
        {
            if (settings == null || settings.closeViews == null) return;
            if (index < -1 || index >= settings.closeViews.Length || index == CurrentView) return;
            if (index >= 0) LookFrom(settings.closeViews[index].eye, settings.closeViews[index].lookAt);
            else
            {
                // 물러난 자리보다 뒤를 보고 있었으면 그곳을 다시 보려고 고개가 홱 돌아가서, 앞쪽일 때만 맞춤
                Vector3 aim = AimPoint();
                if (Vector3.Dot(aim - homePosition, Quaternion.Euler(0f, baseYaw + Yaw, 0f) * Vector3.forward) > 1f) LookFrom(homePosition, aim);
            }
            Vector3 eye = index >= 0 ? settings.closeViews[index].eye : homePosition;
            viewOffset = transform.position - eye; // 지금 자리에서 부드럽게 옮겨감
            walkVelocity = Vector3.zero;
            CurrentView = index;
            ViewChanged?.Invoke(index);
        }

        /// <summary>eye에서 point를 보는 각도로 회전 목표를 맞춤 (가까운 쪽으로 돌고, 위아래는 제한 안에서)</summary>
        private void LookFrom(Vector3 eye, Vector3 point)
        {
            Vector3 d = point - eye;
            float yaw = Mathf.DeltaAngle(baseYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            targetYaw = Yaw + Mathf.DeltaAngle(Yaw, yaw);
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

        /// <summary>처음 시점(처음 자리, 전체 보기, 정면)으로 되돌림</summary>
        public void ResetView()
        {
            if (settings == null) return;
            SetView(-1);
            MoveHome(startPosition);
            targetYaw = 0f;
            targetPitch = settings.startPitch;
        }
    }
}
