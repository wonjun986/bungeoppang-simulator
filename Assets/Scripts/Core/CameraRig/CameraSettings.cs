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
        [Tooltip("좌우 최대 각도 (정면 기준 ±)")]
        public float yawLimit = 55f;
        [Tooltip("위로 볼 수 있는 최대 각도 (음수 = 위)")]
        public float minPitch = -10f;
        [Tooltip("아래로 볼 수 있는 최대 각도")]
        public float maxPitch = 75f;
        [Tooltip("회전 부드러움 (클수록 빠르게 따라감, 0이면 즉시)")]
        public float smoothing = 30f;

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
    }
}
