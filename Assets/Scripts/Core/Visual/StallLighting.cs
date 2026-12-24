using UnityEngine;
using UnityEngine.Rendering;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// StallLightingSettings 수치를 조명에 넣어줌: 달빛(메인 라이트), 환경광, 안개, 카메라 배경(밤하늘),
    /// 전구(아래를 비추는 스포트라이트)·가로등(점광원).
    /// 씬에 하나 (GameSceneBuilder가 Environment에 배치). 에디터에서도 켜질 때 한 번 적용해서 Play 없이 바로 보이고,
    /// Play 중에는 매 프레임 넣어서 Inspector에서 바꾸면 바로 반영 + 전구가 살짝 일렁임.
    /// 해 질 녘 → 밤: 타이틀은 해 질 녘, 장사를 시작하면 영업 시간이 지날수록 밤으로 (nightAt 지점에서 완전히 밤),
    /// 마감·결과·엔딩은 밤. 하루가 넘어갈 때는 blendSpeed로 부드럽게.
    /// </summary>
    [ExecuteAlways]
    public class StallLighting : MonoBehaviour
    {
        [SerializeField] private StallLightingSettings settings;
        [Tooltip("달빛으로 쓸 메인 라이트 (Directional)")]
        [SerializeField] private Light moon;
        [SerializeField] private Camera cam;
        [SerializeField] private Light[] bulbs;
        [SerializeField] private Light[] streetLamps;
        [Tooltip("해 질 녘 → 밤 진행을 읽음 (없으면 늘 밤)")]
        [SerializeField] private DayManager dayManager;

        public StallLightingSettings Settings => settings;
        /// <summary>0 = 해 질 녘, 1 = 밤</summary>
        public float NightAmount { get; private set; } = 1f;

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        private void Update()
        {
            if (Application.isPlaying) Apply();
        }

        public void Apply()
        {
            if (settings == null) return;
            StallLightingSettings s = settings;
            UpdateNightAmount(s);
            float n = NightAmount;

            if (moon != null)
            {
                // 해 질 녘엔 낮게 깔린 주황 햇빛, 밤엔 위에서 비추는 푸른 달빛
                moon.color = Color.Lerp(s.duskSunColor, s.moonColor, n);
                moon.intensity = Mathf.Lerp(s.duskSunIntensity, s.moonIntensity, n);
                moon.transform.rotation = Quaternion.Slerp(
                    Quaternion.Euler(s.duskSunAngles.x, s.duskSunAngles.y, 0f),
                    Quaternion.Euler(s.moonAngles.x, s.moonAngles.y, 0f), n);
            }

            Color sky = Color.Lerp(s.duskAmbientSky, s.ambientSky, n);
            Color equator = Color.Lerp(s.duskAmbientEquator, s.ambientEquator, n);
            Color ground = Color.Lerp(s.duskAmbientGround, s.ambientGround, n);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientProbe = TrilightProbe(sky, equator, ground);
            RenderSettings.fog = s.fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(s.duskFogColor, s.fogColor, n);
            RenderSettings.fogStartDistance = s.fogStart;
            RenderSettings.fogEndDistance = s.fogEnd;

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.Lerp(s.duskSkyColor, s.skyColor, n);
            }

            if (bulbs != null)
            {
                for (int i = 0; i < bulbs.Length; i++)
                {
                    Light l = bulbs[i];
                    if (l == null) continue;
                    // 전구마다 박자가 다르게 살짝 일렁임
                    float flicker = Application.isPlaying && s.bulbFlicker > 0f
                        ? 1f + (Mathf.PerlinNoise(Time.time * 3f, i * 7.3f) - 0.5f) * 2f * s.bulbFlicker
                        : 1f;
                    float dusk = Mathf.Lerp(s.duskBulbScale, 1f, n);
                    SetPoint(l, s.bulbColor, s.bulbIntensity * flicker * dusk, s.bulbRange, s.bulbShadows);
                    l.type = LightType.Spot;
                    l.spotAngle = s.bulbSpotAngle;
                    l.innerSpotAngle = s.bulbSpotAngle * 0.5f;
                    l.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // 아래로
                }
            }
            if (streetLamps != null)
            {
                foreach (Light l in streetLamps)
                {
                    if (l != null)
                        SetPoint(l, s.streetLampColor, s.streetLampIntensity * Mathf.Lerp(s.duskStreetLampScale, 1f, n), s.streetLampRange, false);
                }
            }
        }

        // 0 = 해 질 녘, 1 = 밤. 장사 중에는 영업 시간이 지난 만큼, 그 밖에는 타이틀 = 해 질 녘 / 결과·엔딩 = 밤
        private void UpdateNightAmount(StallLightingSettings s)
        {
            if (!s.duskEnabled)
            {
                NightAmount = 1f;
                return;
            }
            if (!Application.isPlaying || dayManager == null)
            {
                NightAmount = Application.isPlaying ? 1f : s.editorPreviewNight;
                return;
            }

            float target;
            switch (dayManager.Phase)
            {
                case GamePhase.NotStarted: target = 0f; break;
                case GamePhase.Open:
                    float passed = 1f - dayManager.TimeRemaining01;
                    target = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(passed / Mathf.Max(0.01f, s.nightAt)));
                    break;
                default: target = 1f; break;
            }
            // 장사 중엔 시간 따라 그대로, 하루가 넘어갈 때(밤 → 해 질 녘)는 부드럽게
            NightAmount = Mathf.MoveTowards(NightAmount, target, Mathf.Max(0.01f, s.blendSpeed) * Time.unscaledDeltaTime);
        }

        private static void SetPoint(Light l, Color color, float intensity, float range, bool shadows)
        {
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        // 위·옆·아래 세 가지 색으로 환경광 (구면 조화 함수). Play 중에 바꿔도 셰이더의 SampleSH에 바로 반영되게 직접 만듦
        private static SphericalHarmonicsL2 TrilightProbe(Color sky, Color equator, Color ground)
        {
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(equator);
            sh.AddDirectionalLight(Vector3.up, (sky - equator) * 0.9f, 1f);
            sh.AddDirectionalLight(Vector3.down, (ground - equator) * 0.9f, 1f);
            return sh;
        }
    }
}
