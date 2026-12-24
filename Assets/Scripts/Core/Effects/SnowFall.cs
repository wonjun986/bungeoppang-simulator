using UnityEngine;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// 눈 내리는 파티클. Weather.IsSnowing만 읽음 → 빼도 날씨 로직(빨리 식음·손님 자주)은 그대로.
    /// 천막 밖 거리 위(EffectSettings.snowAreaCenter/Size)에서 생겨 땅까지 천천히 떨어짐.
    /// 하루가 눈으로 시작하면 이미 내리고 있던 것처럼 미리 채워 두고, 그칠 때는 천천히 줄어듦.
    /// 파티클은 게임 시간으로 움직여서 일시정지하면 같이 멈춤.
    /// </summary>
    public class SnowFall : MonoBehaviour
    {
        [SerializeField] private EffectSettings settings;
        [SerializeField] private Weather weather;

        private ParticleSystem snow;
        private float amount; // 0 = 안 옴, 1 = 펑펑

        /// <summary>지금 내리는 정도 (0~1)</summary>
        public float Amount => amount;

        private void Awake()
        {
            if (settings == null || settings.puffMaterial == null || weather == null)
            {
                Debug.LogError($"[SnowFall] {name}: EffectSettings(재질) 또는 Weather가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }
            snow = Build();
        }

        private void OnEnable()
        {
            if (weather != null) weather.Changed += OnWeatherChanged;
        }

        private void OnDisable()
        {
            if (weather != null) weather.Changed -= OnWeatherChanged;
        }

        private void OnWeatherChanged(bool snowing)
        {
            if (!snowing || snow == null) return;
            // 하루가 눈으로 시작 → 하늘에 눈이 가득한 채로 시작
            amount = 1f;
            Apply();
            snow.Simulate(Lifetime(), true, true);
            snow.Play();
        }

        private void Update()
        {
            float target = weather.IsSnowing ? 1f : 0f;
            float speed = 1f / Mathf.Max(0.05f, settings.snowFadeSeconds);
            amount = Mathf.MoveTowards(amount, target, speed * Time.deltaTime);
            Apply(); // Inspector에서 바꾸면 바로 반영
        }

        // 꼭대기에서 땅까지 가장 느린 눈송이가 떨어지는 시간
        private float Lifetime() =>
            Mathf.Max(0.5f, (settings.snowAreaCenter.y - settings.snowGroundY) / Mathf.Max(0.05f, settings.snowFallSpeed.x));

        private void Apply()
        {
            ParticleSystem.MainModule main = snow.main;
            main.startLifetime = Lifetime();
            main.startSize = new ParticleSystem.MinMaxCurve(settings.snowSize.x, settings.snowSize.y);
            main.startColor = settings.snowColor;
            main.maxParticles = Mathf.CeilToInt(settings.snowRate * Lifetime()) + 50;

            ParticleSystem.EmissionModule emission = snow.emission;
            emission.rateOverTime = settings.snowRate * amount;

            ParticleSystem.ShapeModule shape = snow.shape;
            shape.position = settings.snowAreaCenter;
            shape.scale = settings.snowAreaSize;

            // 세 방향 모두 같은 모드(두 상수 사이 무작위)여야 함
            float d = settings.snowDrift;
            ParticleSystem.VelocityOverLifetimeModule vel = snow.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(-d, d);
            vel.y = new ParticleSystem.MinMaxCurve(-settings.snowFallSpeed.y, -settings.snowFallSpeed.x);
            vel.z = new ParticleSystem.MinMaxCurve(-d * 0.5f, d * 0.5f);

            ParticleSystem.NoiseModule noise = snow.noise;
            noise.strength = settings.snowWobble;
        }

        private ParticleSystem Build()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.scalingMode = ParticleSystemScalingMode.Shape;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.randomDirectionAmount = 0f;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.frequency = 0.6f;
            noise.scrollSpeed = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            // 생길 때 살짝 나타나고 땅에 닿을 즈음 사라짐
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = gradient;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = settings.puffMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.None;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            snow = ps;
            Apply();
            ps.Play();
            return ps;
        }
    }
}
