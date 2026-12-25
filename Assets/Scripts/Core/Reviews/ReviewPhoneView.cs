using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>휴대폰 모습: 안 읽은 후기가 있으면 화면이 깜빡이고 가끔 부르르 떪. ReviewPhone의 getter만 읽음</summary>
    public class ReviewPhoneView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private ReviewPhone phone;
        [SerializeField] private Transform model;
        [SerializeField] private Renderer screen;
        [SerializeField] private Color read = new Color(0.3f, 0.36f, 0.45f);
        [SerializeField] private Color unread = new Color(1f, 0.72f, 0.35f);
        [Tooltip("몇 초마다 떠는지 / 떠는 시간")]
        [SerializeField] private Vector2 buzz = new Vector2(2.4f, 0.5f);

        private MaterialPropertyBlock block;

        private void LateUpdate()
        {
            block ??= new MaterialPropertyBlock();
            bool fresh = phone.Unread > 0;
            Color c = fresh ? unread * (0.8f + 0.2f * Mathf.Sin(Time.time * 5f)) : read;
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c * 0.6f);
            screen.SetPropertyBlock(block);
            bool shaking = fresh && Time.time % buzz.x < buzz.y;
            model.localEulerAngles = new Vector3(0f, 0f, shaking ? 3f * Mathf.Sin(Time.time * 70f) : 0f);
        }
    }
}
