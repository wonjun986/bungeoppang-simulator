using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 틀의 임시 시각 표현 (기본 도형용). Mold의 getter만 읽음 → 모델을 바꿔도 Mold 코드는 그대로.
    /// - 반죽량에 따라 반죽 오브젝트 높이 변화
    /// - 위쪽(보이는) 면의 굽기 정도에 따라 색 변화: 연노랑 → 황금색 → 갈색 → 검정
    /// - 속을 넣으면 속 오브젝트 표시 (위 반죽을 부으면 가려짐)
    /// </summary>
    public class MoldView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Mold mold;

        [Header("반죽")]
        [Tooltip("반죽량에 따라 Y 스케일이 바뀌는 오브젝트")]
        [SerializeField] private Transform batterVisual;
        [SerializeField] private Renderer batterRenderer;

        [Header("속")]
        [SerializeField] private Renderer fillingRenderer;
        [SerializeField] private Color redBeanColor = new Color(0.35f, 0.12f, 0.1f);
        [SerializeField] private Color custardColor = new Color(1f, 0.9f, 0.5f);

        [Header("굽기 색 (0 = 날것, 1 = 최대 굽기)")]
        [SerializeField] private Gradient donenessColor = DefaultGradient();

        private Vector3 batterBaseScale;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            if (mold == null) mold = GetComponentInParent<Mold>();
            if (batterVisual != null) batterBaseScale = batterVisual.localScale;
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (mold == null || mold.Settings == null) return;

            UpdateBatter();
            UpdateFilling();
        }

        private void UpdateBatter()
        {
            if (batterVisual == null) return;

            bool hasBatter = mold.BatterAmount > 0f;
            batterVisual.gameObject.SetActive(hasBatter);
            if (!hasBatter) return;

            batterVisual.localScale = new Vector3(
                batterBaseScale.x,
                batterBaseScale.y * mold.BatterAmount,
                batterBaseScale.z);

            if (batterRenderer != null)
            {
                // 위에서 보이는 면 = 불에 닿지 않은 면
                float visible = mold.FrontIsDown ? mold.BackDoneness : mold.FrontDoneness;
                SetColor(batterRenderer, donenessColor.Evaluate(visible / mold.Settings.maxDoneness));
            }
        }

        private void UpdateFilling()
        {
            if (fillingRenderer == null) return;

            bool show = mold.State == MoldState.Filled;
            fillingRenderer.gameObject.SetActive(show);
            if (show)
            {
                SetColor(fillingRenderer, mold.Filling == FillingType.Custard ? custardColor : redBeanColor);
            }
        }

        private void SetColor(Renderer r, Color c)
        {
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }

        private static Gradient DefaultGradient()
        {
            // maxDoneness 1.5 기준: 0 연노랑, 0.85 황금, 1.2 갈색, 1.5 검정
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.65f, 0.2f), 0.57f),
                    new GradientColorKey(new Color(0.45f, 0.25f, 0.1f), 0.8f),
                    new GradientColorKey(new Color(0.08f, 0.06f, 0.05f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
