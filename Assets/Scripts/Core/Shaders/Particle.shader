// 붕어빵 시뮬레이터 파티클 셰이더 (URP): 김·연기·반죽 방울·반짝임
// - 텍스처 없이 UV로 모양을 그림: 동그라미(김·연기·방울) 또는 네 갈래 별(반짝임)
// - 가장자리를 살짝만 흐리게 해서 툰 스타일에 맞는 또렷한 덩어리로 보임
// - 색 = 파티클 색(시간에 따라 투명해짐) × _BaseColor. _BaseColor가 1보다 밝으면(HDR) Bloom으로 빛 번짐
// - 섞는 방식은 재질에서: 반투명(SrcAlpha, OneMinusSrcAlpha) / 더하기(SrcAlpha, One)
Shader "BungeoppangSim/Particle"
{
    Properties
    {
        [HDR] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [Toggle] _Star ("Star Shape (0 = 동그라미, 1 = 별)", Float) = 0
        _Softness ("Edge Softness", Range(0.01, 1)) = 0.2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "ParticleUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Star;
                half _Softness;
                half _SrcBlend;
                half _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                // 동그라미: 중심 거리 / 별: √|x| + √|y| (네 꼭짓점이 뾰족한 별)
                float circle = length(p);
                float star = sqrt(abs(p.x)) + sqrt(abs(p.y));
                float d = lerp(circle, star, _Star);
                half alpha = 1.0h - smoothstep(1.0h - _Softness, 1.0h, d);

                half4 color = input.color * _BaseColor;
                color.a *= alpha;
                return color;
            }
            ENDHLSL
        }
    }
}
