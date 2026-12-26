using System;
using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>1인칭 카메라 수치. 에셋은 Assets/Data에 생성 (Create > Bungeoppang > Camera Settings)</summary>
    [CreateAssetMenu(fileName = "CameraSettings", menuName = "Bungeoppang/Camera Settings")]
    public class CameraSettings : ScriptableObject
    {
        [Header("위치 (게임 씬에 적용할 때 배치)")]
        [Tooltip("눈 위치: 가판대 뒤 사람 눈높이 (가판대 윗면 y=0, 바닥 y=-1)")]
        public Vector3 eyePosition = new Vector3(0f, 1.8f, -3.2f);
        [Tooltip("처음 바라보는 아래 각도 (도)")]
        public float startPitch = 30f;
        public float fieldOfView = 60f;

        [Header("회전 (마우스 이동)")]
        [Tooltip("마우스 1픽셀당 회전 각도")]
        public float sensitivity = 0.12f;
        [Tooltip("일시정지 화면의 마우스 빠르기 막대 양 끝 배율 (느리게, 빠르게). 막대 가운데는 늘 1배")]
        public Vector2 lookSpeedRange = new Vector2(0.3f, 3f);
        [Tooltip("위로 볼 수 있는 최대 각도 (음수 = 위). 좌우는 제한 없이 한 바퀴 다 돌아감")]
        public float minPitch = -60f;
        [Tooltip("아래로 볼 수 있는 최대 각도")]
        public float maxPitch = 75f;
        [Tooltip("회전 부드러움 (클수록 빠르게 따라감, 0이면 즉시)")]
        public float smoothing = 80f;

        private float Slowest => Mathf.Clamp(lookSpeedRange.x, 0.05f, 0.95f);
        private float Fastest => Mathf.Max(lookSpeedRange.y, 1.05f);

        /// <summary>막대 자리(0~1) → 빠르기 배율 (5% 단위). 같은 만큼 끌면 같은 비율로 바뀌게</summary>
        public float LookSpeedAt(float slider)
        {
            float speed = slider < 0.5f ? Mathf.Pow(Slowest, 1f - 2f * slider) : Mathf.Pow(Fastest, 2f * slider - 1f);
            return ClampLookSpeed(Mathf.Round(speed * 20f) / 20f);
        }

        /// <summary>빠르기 배율 → 막대 자리(0~1)</summary>
        public float SliderOf(float lookSpeed)
        {
            float speed = ClampLookSpeed(lookSpeed);
            return speed < 1f ? 0.5f - 0.5f * Mathf.Log(speed) / Mathf.Log(Slowest) : 0.5f + 0.5f * Mathf.Log(speed) / Mathf.Log(Fastest);
        }

        public float ClampLookSpeed(float lookSpeed) => Mathf.Clamp(lookSpeed, Slowest, Fastest);

        [Header("이동 (WASD·방향키, 가판대 뒤에서만)")]
        public bool moveEnabled = true;
        [Tooltip("걷는 빠르기 (m/초)")]
        public float moveSpeed = 2.4f;
        [Tooltip("출발·멈춤 부드러움 (클수록 바로 반응)")]
        public float moveAcceleration = 14f;
        [Tooltip("걸을 수 있는 범위 (x, z) 최소. 가판대 윗면 y=0, 가판대 몸체 x ±4.45 / z ±1.15, 뒤 기둥 x ±4.95 / z -2.7")]
        public Vector2 moveMin = new Vector2(-4.2f, -3.6f);
        [Tooltip("걸을 수 있는 범위 (x, z) 최대. z는 가판대 앞 모서리(-1.15)보다 조금 뒤")]
        public Vector2 moveMax = new Vector2(4.2f, -1.55f);

        [Header("시점 전환 (휠 앞으로·오른쪽 클릭: 보는 쪽으로 가까이 / 휠 뒤로·다시 오른쪽 클릭: 전체 보기)")]
        public bool viewSwitchEnabled = true;
        [Tooltip("가까이 보기 자리. 조준점이 가리키는 가판대 x 위치로 고름")]
        public CloseView[] closeViews =
        {
            new CloseView { name = "보온통", eye = new Vector3(-2.5f, 1.35f, -1.9f), lookAt = new Vector3(-3.7f, 0.15f, 0f), minX = -100f, maxX = -2.75f },
            new CloseView { name = "틀 앞", eye = new Vector3(0f, 1.35f, -1.75f), lookAt = new Vector3(0f, 0f, 0.1f), minX = -2.75f, maxX = 2.75f },
            new CloseView { name = "재료·돈통", eye = new Vector3(2.5f, 1.35f, -1.9f), lookAt = new Vector3(3.7f, 0.1f, 0f), minX = 2.75f, maxX = 100f },
        };
        [Tooltip("자리 옮기는 부드러움 (클수록 빠름, 0이면 즉시)")]
        public float viewMoveSmoothing = 7f;
        [Tooltip("조준점이 가리키는 곳을 이 높이(가판대 윗면 근처)에서 잼")]
        public float viewPickHeight = 0.1f;

        [Header("조준점 (화면 가운데)")]
        [Tooltip("지름 (픽셀)")]
        public float aimDotSize = 10f;
        public Color aimDotColor = Color.white;
        [Tooltip("클릭할 수 있는 대상 위에 있을 때 색")]
        public Color aimDotHoverColor = new Color(1f, 0.78f, 0.15f);
        [Tooltip("대상 위에 있을 때 크기 배율")]
        public float aimDotHoverScale = 1.5f;
        [Tooltip("테두리 색 (밝은 배경에서도 보이게)")]
        public Color aimDotOutline = new Color(0f, 0f, 0f, 0.6f);

        /// <summary>조준점이 가리키는 가판대 x로 고를 가까이 보기 번호 (-1 = 없음)</summary>
        public int PickView(float x)
        {
            if (closeViews == null) return -1;
            for (int i = 0; i < closeViews.Length; i++)
                if (x >= closeViews[i].minX && x <= closeViews[i].maxX) return i;
            return -1;
        }
    }

    /// <summary>가까이 보기 자리 하나 (눈 위치 + 처음 볼 곳)</summary>
    [Serializable]
    public class CloseView
    {
        public string name = "틀 앞";
        [Tooltip("눈 위치")]
        public Vector3 eye;
        [Tooltip("옮긴 뒤 처음 바라볼 곳")]
        public Vector3 lookAt;
        [Tooltip("조준점이 가리키는 가판대 x가 이 범위면 이 자리로")]
        public float minX, maxX;
    }
}
