// The ground under the grass. It lays out the same colour patches from the same numbers, so equal
// patch settings on both materials put every tuft on ground of its own colour.
Shader "PixelPipeline/GrassTerrain"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.478, 0.62, 0.353, 1)
        _PatchColor1 ("Patch 1 Color", Color) = (0.553, 0.71, 0.353, 1)
        _PatchSize1 ("Patch 1 Size (m)", Range(0.1, 30)) = 5
        _PatchAmount1 ("Patch 1 Amount", Range(0, 1)) = 0.3
        _PatchColor2 ("Patch 2 Color", Color) = (0.29, 0.431, 0.165, 1)
        _PatchSize2 ("Patch 2 Size (m)", Range(0.1, 30)) = 5
        _PatchAmount2 ("Patch 2 Amount", Range(0, 1)) = 0.22

        // Read by the Lit passes borrowed below.
        [HideInInspector] _BaseMap ("Base Map", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _AlphaClip ("Alpha Clip", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Ground"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GroundVertex
            #pragma fragment GroundFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.schyro.pixel-pipeline/Shaders/Lighting/PixelShadows.hlsl"
            #include "Packages/com.schyro.pixel-pipeline/Shaders/Lighting/PixelAdditionalLights.hlsl"
            #include "Packages/com.schyro.pixel-pipeline/Shaders/Nature/PixelNature.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _PatchColor1;
                half4 _PatchColor2;
                float _PatchSize1;
                float _PatchAmount1;
                float _PatchSize2;
                float _PatchAmount2;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings GroundVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 GroundFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normalWS = normalize(input.normalWS);

                // Smooth, without bands: a flat field would change band all at once as the sun moves.
                Light sun = GetMainLight();
                half sunlight = saturate(dot(normalWS, sun.direction)) * PixelPipelineMainLightShadow(input.positionWS);
                half3 light = SampleSH(normalWS) + sun.color * sunlight;
                light += PixelPipelineAdditionalLights(
                    input.positionWS,
                    GetNormalizedScreenSpaceUV(input.positionCS),
                    normalWS,
                    0.0h,
                    _PixelLightBands);

                half3 albedo = PixelNaturePatchColor(
                    input.positionWS.xz,
                    _BaseColor.rgb,
                    _PatchColor1.rgb, _PatchSize1, _PatchAmount1,
                    _PatchColor2.rgb, _PatchSize2, _PatchAmount2);
                return half4(MixFog(albedo * light, input.fogFactor), 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
