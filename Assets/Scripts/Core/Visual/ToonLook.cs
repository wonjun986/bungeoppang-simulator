using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// ToonSettings 수치를 툰 셰이더 전역 값으로 넣어줌. 씬에 하나 두면 됨 (GameSceneBuilder가 Environment에 배치).
    /// 에디터에서도 동작해서 Play 없이 Scene/Game 뷰에 바로 반영됨.
    /// </summary>
    [ExecuteAlways]
    public class ToonLook : MonoBehaviour
    {
        [SerializeField] private ToonSettings settings;

        private static readonly int ShadeThreshold = Shader.PropertyToID("_ToonShadeThreshold");
        private static readonly int ShadeSoftness = Shader.PropertyToID("_ToonShadeSoftness");
        private static readonly int ShadowColor = Shader.PropertyToID("_ToonShadowColor");
        private static readonly int AmbientStrength = Shader.PropertyToID("_ToonAmbientStrength");
        private static readonly int HighlightStrength = Shader.PropertyToID("_ToonHighlightStrength");
        private static readonly int OutlineWidth = Shader.PropertyToID("_ToonOutlineWidth");
        private static readonly int OutlineColor = Shader.PropertyToID("_ToonOutlineColor");

        public ToonSettings Settings => settings;

        private void OnEnable() => Apply();

        // 값이 몇 개 안 돼서 매 프레임 넣음: 설정 에셋을 Inspector에서 바꾸면 바로 반영
        private void Update() => Apply();

        public void Apply()
        {
            if (settings == null) return;
            Shader.SetGlobalFloat(ShadeThreshold, settings.shadeThreshold);
            Shader.SetGlobalFloat(ShadeSoftness, settings.shadeSoftness);
            Shader.SetGlobalColor(ShadowColor, settings.shadowColor);
            Shader.SetGlobalFloat(AmbientStrength, settings.ambientStrength);
            Shader.SetGlobalFloat(HighlightStrength, settings.highlightStrength);
            Shader.SetGlobalFloat(OutlineWidth, settings.outlineWidth);
            Shader.SetGlobalColor(OutlineColor, settings.outlineColor);
        }
    }
}
