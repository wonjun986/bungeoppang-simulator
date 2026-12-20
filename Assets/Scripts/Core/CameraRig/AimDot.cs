using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 화면 가운데 조준점. 커서가 숨겨져 있을 때(FirstPersonCamera.CursorLocked)만 보임.
    /// 흰 점 + 어두운 테두리라 밝은 곳·어두운 곳 모두에서 보임. 크기·색은 CameraSettings.
    /// (나중에 UI 쪽에서 다른 조준점으로 바꾸면 이 컴포넌트를 끄면 됨)
    /// </summary>
    [RequireComponent(typeof(FirstPersonCamera))]
    public class AimDot : MonoBehaviour
    {
        [SerializeField] private CameraSettings settings;

        private FirstPersonCamera look;
        private Texture2D dot;
        private Color builtFill, builtOutline;

        private void Awake()
        {
            look = GetComponent<FirstPersonCamera>();
        }

        private void OnDestroy()
        {
            if (dot != null) Destroy(dot);
        }

        private void OnGUI()
        {
            if (settings == null || look == null || !look.CursorLocked || Event.current.type != EventType.Repaint) return;
            EnsureTexture();
            float size = settings.aimDotSize;
            Vector2 aim = look.AimScreenPosition;
            // GUI 좌표는 위가 0
            var rect = new Rect(aim.x - size * 0.5f, Screen.height - aim.y - size * 0.5f, size, size);
            GUI.DrawTexture(rect, dot);
        }

        // 원 모양 점 텍스처 (테두리 포함), 색이 바뀌면 다시 만듦
        private void EnsureTexture()
        {
            if (dot != null && builtFill == settings.aimDotColor && builtOutline == settings.aimDotOutline) return;
            const int res = 32;
            if (dot == null) dot = new Texture2D(res, res, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float r = res * 0.5f, inner = r * 0.62f;
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                Color c = d <= inner ? settings.aimDotColor : settings.aimDotOutline;
                c.a *= Mathf.Clamp01(r - d); // 바깥 가장자리 부드럽게
                if (d > inner && d <= inner + 1f) c = Color.Lerp(settings.aimDotColor, c, d - inner);
                dot.SetPixel(x, y, c);
            }
            dot.Apply();
            builtFill = settings.aimDotColor;
            builtOutline = settings.aimDotOutline;
        }
    }
}
