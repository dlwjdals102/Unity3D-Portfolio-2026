// 서바이벌 스킬 이펙트용 더하기(Additive) 셰이더. 깊이 검사를 꺼서 캐릭터 위에 그린다 (experiments/13).
// 바닥 높이에서 퍼지는 고리가 빽빽한 적에 가려 보이지 않았다. URP 기본 파티클 셰이더(Particles/Unlit)에는 ZTest를 바꾸는 설정이 없고,
// Render Objects 기능은 Battle 벤치마크와 함께 쓰는 렌더러를 바꿔야 해서 이 셰이더를 따로 둔다.
// 하는 일은 텍스처 × 파티클 색 × 머티리얼 색이다. 조명과 안개는 쓰지 않는다.
Shader "JM3D/FX Additive On Top"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        // 다른 반투명(원 그림자 등)보다 나중에 그린다
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            ZTest Always
            Cull Off // 바닥에 눕힌 고리를 어느 쪽에서 봐도 보이게

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR; // 파티클 색 (시작 색 × 시간에 따른 투명도)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * input.color * _BaseColor;
            }
            ENDHLSL
        }
    }
}
