// Grass as cards of pixel art, drawn by GrassSpawner. Each card has one colour and one light value,
// taken at its root, so a meadow is made of flat tones however the cards overlap.
Shader "PixelPipeline/GrassBlade"
{
    Properties
    {
        [Header(Sprites)]
        [NoScaleOffset] _SpriteSheet ("Sprite Sheet", 2D) = "white" {}
        [IntRange] _TuftSprites ("Tuft Sprites", Range(1, 8)) = 3
        _AlphaCutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

        [Header(Colour)]
        _BaseColor ("Base Color", Color) = (0.478, 0.62, 0.353, 1)
        _PatchColor1 ("Patch 1 Color", Color) = (0.553, 0.71, 0.353, 1)
        _PatchSize1 ("Patch 1 Size (m)", Range(0.1, 30)) = 5
        _PatchAmount1 ("Patch 1 Amount", Range(0, 1)) = 0.3
        _PatchColor2 ("Patch 2 Color", Color) = (0.29, 0.431, 0.165, 1)
        _PatchSize2 ("Patch 2 Size (m)", Range(0.1, 30)) = 5
        _PatchAmount2 ("Patch 2 Amount", Range(0, 1)) = 0.22
        _ShadeVariation ("Shade Variation", Range(0, 0.3)) = 0.04

        [Header(Details)]
        _DetailColor1 ("Detail 1 Color", Color) = (0.29, 0.431, 0.165, 1)
        _DetailAmount1 ("Detail 1 Amount", Range(0, 0.2)) = 0.01
        _DetailHeight1 ("Detail 1 Height", Range(0.1, 3)) = 1.2
        _DetailColor2 ("Detail 2 Color", Color) = (0.831, 0.784, 0.29, 1)
        _DetailAmount2 ("Detail 2 Amount", Range(0, 0.2)) = 0.01
        _DetailHeight2 ("Detail 2 Height", Range(0.1, 3)) = 1

        [Header(Lighting)]
        [IntRange] _LightBands ("Light Bands (0 follows the ground)", Range(0, 8)) = 0
        _BandScatter ("Band Scatter", Range(0, 1)) = 0.5

        [Header(Wind)]
        _GustSize ("Gust Size (m)", Range(0.5, 30)) = 6
        _GustSpeed ("Gust Speed (m per s)", Range(0, 10)) = 2.5
        _WindLean ("Wind Lean", Range(0, 1.5)) = 0.25
        _Flutter ("Flutter", Range(0, 0.3)) = 0.03
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            // The card is built around the object's origin, which batching would bake away.
            "DisableBatching" = "True"
        }

        Cull Off

        Pass
        {
            Name "Grass"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassVertex
            #pragma fragment GrassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            // Light and shadow are read per vertex, so no keyword here is fragment only.
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS

            #include "Packages/com.schyro.pixel-pipeline/Shaders/Grass/GrassBladeCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.schyro.pixel-pipeline/Shaders/Lighting/PixelShadows.hlsl"
            #include "Packages/com.schyro.pixel-pipeline/Shaders/Lighting/PixelAdditionalLights.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 spriteUV : TEXCOORD0;
                nointerpolation half3 color : TEXCOORD1;
            };

            Varyings GrassVertex(GrassAttributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                GrassCard card = GrassExpandCard(input);

                float3 groundNormal = UNITY_ACCESS_INSTANCED_PROP(GrassInstance, _GroundNormal).xyz;
                half3 normalWS = dot(groundNormal, groundNormal) > 0.01 ? half3(normalize(groundNormal)) : half3(0, 1, 0);

                Light sun = GetMainLight();
                half sunlight = saturate(dot(normalWS, sun.direction));
                half bands = round(_LightBands);
                if (bands > 0.5h)
                {
                    // A lawn is one flat surface, so plain bands would switch all of it at once as
                    // the sun moves. Every card steps at a slightly different height instead.
                    half step = 0.5h + (half(card.random) - 0.5h) * _BandScatter;
                    sunlight = saturate(floor(sunlight * bands + step) / bands);
                }

                // A little above the root, clear of the ground the root touches.
                float3 lightPoint = card.rootWS + float3(0.0, 0.15, 0.0);
                half3 light = sun.color * (sunlight * PixelPipelineMainLightShadow(lightPoint));
                light += SampleSH(normalWS);
                light += PixelPipelineAdditionalLights(
                    lightPoint,
                    PixelPipelineScreenUV(TransformWorldToHClip(lightPoint)),
                    normalWS,
                    0.0h,
                    _PixelLightBands);

                Varyings output;
                output.positionCS = TransformWorldToHClip(card.positionWS);
                output.spriteUV = card.spriteUV;
                output.color = MixFog(card.tint * light, ComputeFogFactor(output.positionCS.z));
                return output;
            }

            half4 GrassFragment(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_SpriteSheet, sampler_SpriteSheet, input.spriteUV);
                clip(sprite.a - _AlphaCutoff);
                return half4(input.color * sprite.rgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassShadowVertex
            #pragma fragment GrassDepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.schyro.pixel-pipeline/Shaders/Grass/GrassBladeDepthPass.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            GrassDepthVaryings GrassShadowVertex(GrassAttributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                GrassCard card = GrassExpandCard(input);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - card.positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif

                GrassDepthVaryings output;
                output.positionCS = ApplyShadowClamping(
                    TransformWorldToHClip(ApplyShadowBias(card.positionWS, float3(0.0, 1.0, 0.0), toLight)));
                output.spriteUV = card.spriteUV;
                return output;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassDepthVertex
            #pragma fragment GrassDepthFragment
            #pragma multi_compile_instancing

            #include "Packages/com.schyro.pixel-pipeline/Shaders/Grass/GrassBladeDepthPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassDepthVertex
            #pragma fragment GrassOutlineOptOutFragment
            #pragma multi_compile_instancing

            #include "Packages/com.schyro.pixel-pipeline/Shaders/Grass/GrassBladeDepthPass.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
}
