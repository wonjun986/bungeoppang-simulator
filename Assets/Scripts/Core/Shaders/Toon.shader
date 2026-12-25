// 붕어빵 시뮬레이터 툰 셰이더 (URP)
// - 2단 명암: 메인 라이트 기준 밝은 면 / 그림자 면 (경계는 _ToonShadeThreshold, _ToonShadeSoftness)
// - 추가 조명(전구·가로등 같은 점광원)도 같은 2단 명암으로 더함. Forward / Forward+ 둘 다 (T21)
// - 중간 명암: 빛을 비스듬히 받는 면은 밝은 면보다 살짝 어둡게 (_ToonMidTone, 1이면 없음)
// - 구석 그림자: 렌더러의 SSAO를 읽어서 물건이 맞닿은 곳을 어둡게 (_ToonOcclusionStrength, 0이면 없음)
// - 테두리 빛: 옆으로 선 면의 가장자리에 하늘색 빛 (_ToonRimColor.a가 세기). 바닥·책상처럼 누운 면은 빼서 번쩍이지 않게
// - 외곽선: 메시를 법선 방향으로 부풀려 뒷면만 그리는 방식 (픽셀 단위 두께)
//   로우폴리 메시는 면마다 법선이 달라 모서리가 갈라지므로, UV3(TEXCOORD3)에 넣어둔 부드러운 법선을 씀
// - 공통 수치(명암 경계, 그림자 색, 외곽선 두께·색)는 전역 값: ToonLook 컴포넌트가 ToonSettings에서 넣어줌
// - 재질마다 다른 값: _BaseColor(MaterialPropertyBlock으로 바꿔도 됨), _Smoothness(하이라이트), _EmissionColor, _OutlineScale(0이면 외곽선 없음)
Shader "BungeoppangSim/Toon"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Smoothness("Highlight (0 = 없음)", Range(0, 1)) = 0
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 1)
        _OutlineScale("Outline Scale (0 = 없음)", Range(0, 3)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Smoothness;
            half4 _EmissionColor;
            half _OutlineScale;
        CBUFFER_END

        // 전역 값 (ToonLook)
        half _ToonShadeThreshold;
        half _ToonShadeSoftness;
        half4 _ToonShadowColor;
        half _ToonAmbientStrength;
        half _ToonHighlightStrength;
        half _ToonMidTone;
        half _ToonOcclusionStrength;
        half4 _ToonOcclusionColor;
        half4 _ToonRimColor;
        half _ToonOutlineWidth;
        half4 _ToonOutlineColor;
        ENDHLSL

        // ---- 본체 ----
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            // 빛을 받는 정도 → 그림자(shadow) / 중간 / 밝음(1)
            half3 ToonShade(half lit, half soft, half3 shadow)
            {
                half band = smoothstep(_ToonShadeThreshold - soft, _ToonShadeThreshold + soft, lit);
                half full = smoothstep(_ToonShadeThreshold + 0.42h - soft, _ToonShadeThreshold + 0.42h + soft, lit);
                return lerp(shadow, lerp(_ToonMidTone, 1.0h, full).xxx, band);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 n = normalize(input.normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                // 2단 명암: 빛을 받는 정도(그림자 포함)를 경계값 기준으로 밝음/그림자로 나눔
                half ndotl = dot(n, light.direction);
                half lit = ndotl * light.shadowAttenuation;
                half soft = max(_ToonShadeSoftness, 0.001h);
                half band = smoothstep(_ToonShadeThreshold - soft, _ToonShadeThreshold + soft, lit);

                half3 base = _BaseColor.rgb;
                half3 direct = light.color * ToonShade(lit, soft, _ToonShadowColor.rgb);
                half3 ambient = SampleSH(n) * _ToonAmbientStrength;
                half3 color = base * (direct + ambient);

                // 딱 떨어지는 하이라이트 (반질반질한 재질만)
                half3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
                half ndoth = dot(n, normalize(light.direction + v));
                half spotSize = lerp(0.999h, 0.96h, _Smoothness);
                half spec = step(spotSize, ndoth) * band * saturate((_Smoothness - 0.25h) * 4.0h);
                color += light.color * spec * _ToonHighlightStrength;

                // 추가 조명 (전구·가로등): 같은 2단 명암 × 거리 감쇠
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light al = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    half alLit = dot(n, al.direction) * al.shadowAttenuation;
                    half3 alShade = ToonShade(alLit, soft, _ToonShadowColor.rgb * 0.35h);
                    color += base * al.color * al.distanceAttenuation * alShade;
                LIGHT_LOOP_END
                #endif

                // 테두리 빛 (옆으로 선 면만)
                half edge = 1.0h - saturate(dot(n, v));
                color += base * _ToonRimColor.rgb * (_ToonRimColor.a * smoothstep(0.55h, 0.8h, edge) * (1.0h - n.y * n.y));

                // 구석 그림자
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS), false);
                half open = pow(saturate(ao.indirectAmbientOcclusion), max(_ToonOcclusionStrength, 0.001h));
                color *= lerp(_ToonOcclusionColor.rgb, half3(1, 1, 1), open);

                color += _EmissionColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ---- 외곽선 ----
        Pass
        {
            Name "ToonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 smoothNormalOS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 nOS = dot(input.smoothNormalOS, input.smoothNormalOS) > 0.01 ? input.smoothNormalOS : input.normalOS;
                float4 cs = TransformObjectToHClip(input.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(nOS);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = length(nCS);
                float width = max(_ToonOutlineWidth * _ScreenParams.y / 1080.0, 1.0) * _OutlineScale;
                if (_ToonOutlineWidth <= 0) width = 0;
                if (len > 1e-5 && width > 0)
                {
                    // 화면에서 width 픽셀만큼 밀어냄 (거리와 무관하게 같은 두께, 세로 1080 기준이라 창 크기가 달라도 같은 비율)
                    cs.xy += (nCS / len) * width * 2.0 / _ScreenParams.xy * cs.w;
                }
                else
                {
                    cs = float4(0, 0, -2, 1); // 외곽선 없음: 화면 밖으로 버림
                }
                o.positionCS = cs;
                o.fogFactor = ComputeFogFactor(cs.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(_ToonOutlineColor.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        // ---- 그림자 ----
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                return ApplyShadowClamping(cs);
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        // ---- 깊이 (깊이 텍스처) ----
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        // ---- 깊이 + 법선 (SSAO용) ----
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
