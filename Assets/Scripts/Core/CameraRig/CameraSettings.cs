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

        [Header("회전 (오른쪽 버튼 드래그)")]
        [Tooltip("마우스 1픽셀당 회전 각도")]
        public float sensitivity = 0.15f;
        [Tooltip("좌우 최대 각도 (정면 기준 ±)")]
        public float yawLimit = 55f;
        [Tooltip("위로 볼 수 있는 최대 각도 (음수 = 위)")]
        public float minPitch = -10f;
        [Tooltip("아래로 볼 수 있는 최대 각도")]
        public float maxPitch = 75f;
        [Tooltip("회전 부드러움 (클수록 빠르게 따라감, 0이면 즉시)")]
        public float smoothing = 20f;

        [Header("화면 가장자리 회전 (버튼 없이)")]
        public bool edgeRotate = true;
        [Tooltip("가장자리 영역 두께 (화면 크기 대비 비율)")]
        [Range(0.01f, 0.3f)] public float edgeSize = 0.08f;
        [Tooltip("좌우 끝에 커서를 붙였을 때 초당 회전 각도")]
        public float edgeYawSpeed = 70f;
        [Tooltip("위아래 끝에 커서를 붙였을 때 초당 회전 각도")]
        public float edgePitchSpeed = 45f;
    }
}
