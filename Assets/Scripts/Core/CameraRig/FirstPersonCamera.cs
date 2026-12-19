using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 1인칭 고개 돌리기: 오른쪽 버튼을 누른 채 마우스를 움직이면 좌우·위아래로 회전.
    /// 위치는 고정 (이동 없음). 왼쪽 버튼 조작(붓기·클릭·드래그)과 따로 동작.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FirstPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraSettings settings;

        /// <summary>false면 회전 입력을 무시 (결과 화면 등)</summary>
        public bool RotationEnabled { get; set; } = true;
        public bool IsRotating { get; private set; }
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

            float t = settings.smoothing <= 0f ? 1f : 1f - Mathf.Exp(-settings.smoothing * Time.unscaledDeltaTime);
            Yaw = Mathf.Lerp(Yaw, targetYaw, t);
            Pitch = Mathf.Lerp(Pitch, targetPitch, t);
            transform.rotation = Quaternion.Euler(Pitch, baseYaw + Yaw, 0f);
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
