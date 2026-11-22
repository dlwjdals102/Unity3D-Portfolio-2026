// 뼈 애니메이션 텍스처로 움직이는 캐릭터용 URP 셰이더 (experiments/07).
// 정점 셰이더에서 스키닝(BoneAnimSkinning.hlsl)하고, 조명은 URP Lit과 같은 함수(UniversalFragmentPBR)로 계산한다.
// 지금 캐릭터 머티리얼(URP Lit, 금속성 0, 노멀맵 없음)과 같은 모습이 나오도록 그 설정만 남겼다.
Shader "JM3D/BoneAnimLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.5
        _Metallic("Metallic", Range(0, 1)) = 0

        [NoScaleOffset] _BoneAnimTex("Bone Animation Texture", 2D) = "black" {}
        // 지금 재생 중인 클립. 상태가 바뀔 때만 C#(BoneAnimView)이 바꾼다.
        _ClipStartRow("Clip Start Row", Float) = 0
        _ClipFrameCount("Clip Frame Count", Float) = 1
        _ClipLoop("Clip Loop", Float) = 1
        _ClipStartTime("Clip Start Time", Float) = 0
        // 직전 클립. 상태가 바뀐 직후 0.1초 동안 지금 클립과 섞는다.
        _PrevClipStartRow("Previous Clip Start Row", Float) = 0
        _PrevClipFrameCount("Previous Clip Frame Count", Float) = 1
        _PrevClipLoop("Previous Clip Loop", Float) = 1
        _PrevClipStartTime("Previous Clip Start Time", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        // 모든 패스가 같은 머티리얼 값을 같은 순서로 선언해야 SRP Batcher가 이 셰이더를 묶어 그린다.
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
            half _Metallic;
            float _ClipStartRow;
            float _ClipFrameCount;
            float _ClipLoop;
            float _ClipStartTime;
            float _PrevClipStartRow;
            float _PrevClipFrameCount;
            float _PrevClipLoop;
            float _PrevClipStartTime;
        CBUFFER_END

        #include "Assets/Shaders/BoneAnimSkinning.hlsl"

        // 패스마다 같은 입력을 받는다. 뼈 번호와 가중치는 합친 메시에 들어 있는 값을 그대로 읽는다.
        struct BoneAnimAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            float4 blendWeights : BLENDWEIGHTS;
            uint4 blendIndices : BLENDINDICES;
        };

        // 이 머티리얼이 재생 중인 클립으로 정점을 스키닝한다.
        void SkinVertex(inout BoneAnimAttributes input)
        {
            int row = BoneAnimRow(_ClipStartRow, _ClipFrameCount, _ClipLoop, _ClipStartTime);
            float3x4 m = BoneAnimSkinMatrix(row, input.blendIndices, input.blendWeights);

            // 상태가 바뀐 직후에는 이전 클립(계속 재생 중)에서 지금 클립으로 서서히 넘어간다. Animator의 전환과 같은 일이다.
            // 조건이 머티리얼 값과 시간에만 달려 있어 한 번 그리는 정점이 모두 같은 쪽으로 간다. 섞지 않는 유닛은 텍스처를 더 읽지 않는다.
            // Animator는 뼈 회전을 섞지만 여기서는 행렬을 그대로 섞는다. 0.1초 동안이라 그 차이(관절이 잠깐 살짝 줄어 보임)는 눈에 띄지 않는다.
            float blend = saturate((_Time.y - _ClipStartTime) / BONE_ANIM_BLEND_SECONDS);
            if (blend < 1.0)
            {
                int prevRow = BoneAnimRow(_PrevClipStartRow, _PrevClipFrameCount, _PrevClipLoop, _PrevClipStartTime);
                float3x4 previous = BoneAnimSkinMatrix(prevRow, input.blendIndices, input.blendWeights);
                m = previous + (m - previous) * blend;
            }

            BoneAnimApply(m, input.positionOS.xyz, input.normalOS, input.tangentOS);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment

            // URP Lit의 ForwardLit 패스에서 이 게임이 쓰는 조명 키워드만 남겼다 (실시간 방향광과 그림자, 주변광, 안개).
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            // 에디터용 PC 렌더러에는 SSAO가 켜져 있다. 모바일 렌더러에는 없지만, 에디터에서 Lit과 같은 모습으로 비교하려고 남긴다.
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 vertexSH : TEXCOORD4;        // 주변광(SH)을 정점에서 미리 계산한 값. URP Lit과 같은 방식을 쓰기 위해 둔다
                float4 probeOcclusion : TEXCOORD5;
            };

            Varyings Vertex(BoneAnimAttributes input)
            {
                SkinVertex(input);

                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                // 주변광은 URP Lit과 같은 매크로로 계산한다. 플랫폼 설정(SH Evaluation Mode)에 따라 정점, 혼합, 픽셀 중 하나로 나뉜다.
                output.vertexSH = 0;
                output.probeOcclusion = 1;
                OUTPUT_SH4(position.positionWS, output.normalWS, GetWorldSpaceNormalizeViewDir(position.positionWS), output.vertexSH, output.probeOcclusion);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // URP Lit이 머티리얼 값으로 채우는 표면 정보와 같다 (금속성 워크플로, 노멀맵과 발광 없음).
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                surface.alpha = 1.0;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1.0;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = NormalizeNormalPerPixel(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.fogCoord = input.fogFactor;
                lighting.bakedGI = SampleSHPixel(input.vertexSH, lighting.normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, lighting.fogCoord);
                return color;
            }
            ENDHLSL
        }

        // 그림자 지도에 캐릭터를 그린다. 스키닝한 위치로 그려야 그림자가 자세를 따라간다.
        // URP Lit의 ShadowCasterPass.hlsl과 같은 계산(그림자 바이어스, 클램핑)을 쓰고, 그 앞에 스키닝만 더했다.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // 그림자를 만드는 빛의 방향과 위치. URP가 그림자 패스마다 채운다.
            float3 _LightDirection;
            float3 _LightPosition;

            float4 ShadowVertex(BoneAnimAttributes input) : SV_POSITION
            {
                SkinVertex(input);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                return ApplyShadowClamping(positionCS);
            }

            half4 ShadowFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // 깊이만 그린다. 렌더러가 깊이 텍스처를 미리 만들 때(깊이 프리패스) 쓴다.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            float4 DepthVertex(BoneAnimAttributes input) : SV_POSITION
            {
                SkinVertex(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        // 깊이와 법선을 그린다. SSAO 같은 화면 효과가 쓴다. 모바일 렌더러에는 없지만 에디터의 PC 렌더러에서 Lit과 같게 보이려고 둔다.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            // 법선 압축 함수(PackNormalOctQuadEncode)는 위의 Core.hlsl이 이미 불러온다.

            struct DepthNormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            DepthNormalsVaryings DepthNormalsVertex(BoneAnimAttributes input)
            {
                SkinVertex(input);

                DepthNormalsVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            // URP Lit의 DepthNormals 패스와 같은 형식으로 법선을 쓴다.
            half4 DepthNormalsFragment(DepthNormalsVaryings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                return half4(PackFloat2To888(saturate(octNormalWS * 0.5 + 0.5)), 0.0);
            #else
                return half4(normalWS, 0.0);
            #endif
            }
            ENDHLSL
        }
    }
}
