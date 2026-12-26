using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 꺼낸 붕어빵의 임시 시각 표현 (기본 도형용). Bungeoppang의 getter만 읽음.
    /// 앞면 굽기 색 + 식을수록 회색빛으로. 황금 붕어빵은 금색으로 은은하게 빛남.
    /// </summary>
    public class BungeoppangView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Bungeoppang bungeoppang;
        [Tooltip("비워두면 자식 Renderer 전부")]
        [SerializeField] private Renderer[] bodyRenderers;
        [Tooltip("더 바삭한 테두리와 비늘 끝 (조금 더 진한 색, 없어도 됨)")]
        [SerializeField] private Renderer crustRenderer;
        [Tooltip("굽기 색 기준 최대값 (MoldSettings.maxDoneness와 맞추기)")]
        [SerializeField] private float maxDoneness = 1.5f;
        [SerializeField] private Gradient donenessColor = DonenessColors.CreateDefault();
        [SerializeField] private Color coldTint = new Color(0.55f, 0.6f, 0.65f);
        [Tooltip("완전히 식었을 때 회색빛 섞는 정도")]
        [SerializeField, Range(0f, 1f)] private float maxColdBlend = 0.5f;
        [Header("황금 붕어빵")]
        [SerializeField] private Color goldenColor = new Color(1f, 0.8f, 0.18f);
        [Tooltip("스스로 빛나는 정도 (두근두근 이 값까지)")]
        [SerializeField, ColorUsage(false, true)] private Color goldenGlow = new Color(0.55f, 0.36f, 0.04f);

        private MaterialPropertyBlock block;

        private void Awake()
        {
            if (bungeoppang == null) bungeoppang = GetComponentInParent<Bungeoppang>();
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (bungeoppang == null || bungeoppang.Data == null) return;

            bool golden = bungeoppang.IsGolden;
            Color baked = golden ? goldenColor : donenessColor.Evaluate(bungeoppang.FrontDoneness / maxDoneness);
            Color glow = golden ? goldenGlow * (0.65f + 0.35f * Mathf.Sin(Time.time * 4f)) : Color.black;
            Color c = Color.Lerp(baked, coldTint, (1f - bungeoppang.Temperature) * maxColdBlend);

            foreach (Renderer r in bodyRenderers) Paint(r, c, golden, glow);
            Paint(crustRenderer, DonenessColors.Crust(c, bungeoppang.FrontDoneness / maxDoneness), golden, glow * 0.6f);
        }

        private void Paint(Renderer r, Color c, bool golden, Color glow)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            if (golden) block.SetColor(EmissionColorId, glow);
            r.SetPropertyBlock(block);
        }
    }
}
