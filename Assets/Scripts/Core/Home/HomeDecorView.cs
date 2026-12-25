using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>집 꾸미기 물건 모습 (HomeDecor만 읽음): 샀을 때 뿅 커지며 나타남 + 전구 깜빡임·TV 화면·금붕어 헤엄</summary>
    public class HomeDecorView : MonoBehaviour
    {
        public enum Motion { None, Twinkle, Screen, Swim }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private HomeDecor decor;
        [SerializeField] private Transform model;
        [SerializeField] private Motion motion;
        [Tooltip("깜빡이는 전구 / TV 화면")]
        [SerializeField] private Renderer[] glow = new Renderer[0];
        [Tooltip("헤엄치는 금붕어 (앞이 +Z)")]
        [SerializeField] private Transform[] swimmers = new Transform[0];
        [Tooltip("금붕어가 도는 범위 (어항 안, 가로·위아래·앞뒤 반지름)")]
        [SerializeField] private Vector3 swimRadius = new Vector3(0.15f, 0.03f, 0.06f);
        [Tooltip("나타나는 시간 (초)")]
        [SerializeField] private float popSeconds = 0.5f;
        [Tooltip("TV 화면이 바뀌는 색")]
        [SerializeField] private Color[] screenColors =
        {
            new Color(0.45f, 0.75f, 1f), new Color(0.6f, 0.95f, 0.75f), new Color(1f, 0.85f, 0.6f), new Color(0.8f, 0.7f, 1f)
        };

        private MaterialPropertyBlock block;
        private Vector3[] swimCenters;
        private float popAge = float.MaxValue;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            swimCenters = new Vector3[swimmers.Length];
            for (int i = 0; i < swimmers.Length; i++) swimCenters[i] = swimmers[i].localPosition;
        }

        private void OnEnable() => decor.Placed += OnPlaced;

        private void OnDisable()
        {
            decor.Placed -= OnPlaced;
            popAge = float.MaxValue; // 나타나는 중에 방이 꺼져도 다음에 제 크기로
            model.localScale = Vector3.one;
        }

        private void OnPlaced(HomeDecor d)
        {
            popAge = 0f;
            model.localScale = Vector3.one * 0.01f;
        }

        private void Update()
        {
            if (!decor.Owned) return;
            if (popAge < popSeconds)
            {
                popAge += Time.deltaTime;
                model.localScale = Vector3.one * Pop(Mathf.Clamp01(popAge / popSeconds));
            }
            switch (motion)
            {
                case Motion.Twinkle: Twinkle(); break;
                case Motion.Screen: ChangeScreen(); break;
                case Motion.Swim: Swim(); break;
            }
        }

        // 살짝 크게 튀었다가 제 크기로
        private static float Pop(float t)
        {
            const float over = 1.9f;
            float u = t - 1f;
            return Mathf.Max(0.01f, 1f + (over + 1f) * u * u * u + over * u * u);
        }

        private void Twinkle()
        {
            for (int i = 0; i < glow.Length; i++)
            {
                float wave = Mathf.Sin(Time.time * 2.6f + i * Mathf.PI * 2f / glow.Length);
                Tint(glow[i], glow[i].sharedMaterial.GetColor(BaseColorId), Mathf.Lerp(0.25f, 1.3f, Mathf.SmoothStep(0f, 1f, wave * 0.5f + 0.5f)));
            }
        }

        private void ChangeScreen()
        {
            if (screenColors.Length == 0) return;
            // 2.5초마다 장면이 바뀌고 살짝 깜빡임
            int scene = Mathf.FloorToInt(Time.time / 2.5f) % screenColors.Length;
            float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, 0f);
            foreach (Renderer r in glow) Tint(r, screenColors[scene], flicker);
        }

        private void Tint(Renderer r, Color color, float brightness)
        {
            block.SetColor(BaseColorId, color * Mathf.Lerp(0.5f, 1f, brightness));
            block.SetColor(EmissionId, color * brightness);
            r.SetPropertyBlock(block);
        }

        private void Swim()
        {
            for (int i = 0; i < swimmers.Length; i++)
            {
                float dir = i % 2 == 0 ? 1f : -1f;
                float a = Time.time * (0.7f + i * 0.2f) * dir + i * 2.4f;
                var offset = new Vector3(Mathf.Cos(a) * swimRadius.x, Mathf.Sin(a * 1.7f) * swimRadius.y, Mathf.Sin(a) * swimRadius.z);
                var heading = new Vector3(-Mathf.Sin(a) * swimRadius.x, 0f, Mathf.Cos(a) * swimRadius.z) * dir;
                float wag = Mathf.Sin(Time.time * 9f + i) * 10f;
                swimmers[i].localPosition = swimCenters[i] + offset;
                swimmers[i].localRotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0f, wag, 0f);
            }
        }
    }
}
