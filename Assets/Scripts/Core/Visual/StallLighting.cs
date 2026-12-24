using UnityEngine;
using UnityEngine.Rendering;

namespace BungeoppangSim.Core
{
    /// <summary>
    /// StallLightingSettings 수치를 조명에 넣어줌: 달빛(메인 라이트), 환경광, 안개, 카메라 배경(밤하늘),
    /// 전구(아래를 비추는 스포트라이트)·가로등(점광원).
    /// 씬에 하나 (GameSceneBuilder가 Environment에 배치). 에디터에서도 켜질 때 한 번 적용해서 Play 없이 바로 보이고,
    /// Play 중에는 매 프레임 넣어서 Inspector에서 바꾸면 바로 반영 + 전구가 살짝 일렁임.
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

        public StallLightingSettings Settings => settings;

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

            if (moon != null)
            {
                moon.color = s.moonColor;
                moon.intensity = s.moonIntensity;
                moon.transform.rotation = Quaternion.Euler(s.moonAngles.x, s.moonAngles.y, 0f);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = s.ambientSky;
            RenderSettings.ambientEquatorColor = s.ambientEquator;
            RenderSettings.ambientGroundColor = s.ambientGround;
            RenderSettings.ambientProbe = TrilightProbe(s.ambientSky, s.ambientEquator, s.ambientGround);
            RenderSettings.fog = s.fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = s.fogColor;
            RenderSettings.fogStartDistance = s.fogStart;
            RenderSettings.fogEndDistance = s.fogEnd;

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = s.skyColor;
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
                    SetPoint(l, s.bulbColor, s.bulbIntensity * flicker, s.bulbRange, s.bulbShadows);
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
                    if (l != null) SetPoint(l, s.streetLampColor, s.streetLampIntensity, s.streetLampRange, false);
                }
            }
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
