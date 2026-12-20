using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 1인칭 고개 돌리기: 커서를 화면 가장자리에 두면 그쪽으로 회전 (버튼 없이),
    /// 오른쪽 버튼을 누른 채 마우스를 움직여도 회전.
    /// 위치는 고정 (이동 없음). 왼쪽 버튼 조작(붓기·클릭·드래그)과 따로 동작.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraSettings settings;

        /// <summary>false면 회전 입력을 무시 (결과 화면 등)</summary>
        public bool RotationEnabled { get; set; } = true;
        /// <summary>오른쪽 버튼 드래그로 회전 중</summary>
        public bool IsRotating { get; private set; }
        /// <summary>커서가 가장자리에 있어서 회전 중</summary>
        public bool IsEdgeRotating { get; private set; }
        /// <summary>정면 기준 좌우 각도</summary>
        public float Yaw { get; private set; }
        /// <summary>아래 방향이 +인 위아래 각도</summary>
        public float Pitch { get; private set; }

        public event Action<bool> RotatingChanged;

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

        private void Update()
        {
            if (settings == null) return;
            Mouse mouse = Mouse.current;
            bool rotating = RotationEnabled && mouse != null && mouse.rightButton.isPressed;
            if (rotating != IsRotating)
            {
                IsRotating = rotating;
                RotatingChanged?.Invoke(rotating);
            }

            if (rotating)
            {
                Vector2 delta = mouse.delta.ReadValue() * settings.sensitivity;
                targetYaw = Mathf.Clamp(targetYaw + delta.x, -settings.yawLimit, settings.yawLimit);
                targetPitch = Mathf.Clamp(targetPitch - delta.y, settings.minPitch, settings.maxPitch);
            }

            Vector2 edge = (!rotating && RotationEnabled && mouse != null) ? EdgeDirection(mouse.position.ReadValue()) : Vector2.zero;
            IsEdgeRotating = edge != Vector2.zero;
            if (IsEdgeRotating)
            {
                float dt = Time.unscaledDeltaTime;
                targetYaw = Mathf.Clamp(targetYaw + edge.x * settings.edgeYawSpeed * dt, -settings.yawLimit, settings.yawLimit);
                targetPitch = Mathf.Clamp(targetPitch - edge.y * settings.edgePitchSpeed * dt, settings.minPitch, settings.maxPitch);
            }

            float t = settings.smoothing <= 0f ? 1f : 1f - Mathf.Exp(-settings.smoothing * Time.unscaledDeltaTime);
            Yaw = Mathf.Lerp(Yaw, targetYaw, t);
            Pitch = Mathf.Lerp(Pitch, targetPitch, t);
            transform.rotation = Quaternion.Euler(Pitch, baseYaw + Yaw, 0f);
        }

        /// <summary>
        /// 커서가 가장자리 영역에 얼마나 깊이 들어갔는지 (-1~1). 화면 밖이거나 창이 비활성이면 0.
        /// x: 오른쪽 +, y: 위쪽 +
        /// </summary>
        private Vector2 EdgeDirection(Vector2 pos)
        {
            if (!settings.edgeRotate || !Application.isFocused) return Vector2.zero;
            float w = Screen.width, h = Screen.height;
            if (pos.x < 0f || pos.y < 0f || pos.x > w || pos.y > h) return Vector2.zero;

            float zoneX = Mathf.Max(1f, w * settings.edgeSize);
            float zoneY = Mathf.Max(1f, h * settings.edgeSize);
            float x = 0f, y = 0f;
            if (pos.x < zoneX) x = -(1f - pos.x / zoneX);
            else if (pos.x > w - zoneX) x = 1f - (w - pos.x) / zoneX;
            if (pos.y < zoneY) y = -(1f - pos.y / zoneY);
            else if (pos.y > h - zoneY) y = 1f - (h - pos.y) / zoneY;
            // 가장자리 안쪽 경계에서는 천천히, 끝에 가까울수록 빠르게
            return new Vector2(x, y);
        }

        /// <summary>처음 시점(정면)으로 되돌림</summary>
        public void ResetView()
        {
            if (settings == null) return;
            targetYaw = 0f;
            targetPitch = settings.startPitch;
        }
    }
}
