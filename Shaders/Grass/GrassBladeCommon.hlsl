#ifndef PIXEL_PIPELINE_GRASS_BLADE_COMMON_INCLUDED
#define PIXEL_PIPELINE_GRASS_BLADE_COMMON_INCLUDED

// A tuft of grass is one card that stands on its root and faces the camera. Everything about it is
// decided at the root, once per vertex: which sprite it shows, how far the wind pushes it, its
// colour, and its light. A fragment only cuts the sprite out.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.schyro.pixel-pipeline/Shaders/Nature/PixelNature.hlsl"

TEXTURE2D(_SpriteSheet);
SAMPLER(sampler_SpriteSheet);

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _PatchColor1;
    half4 _PatchColor2;
    half4 _DetailColor1;
    half4 _DetailColor2;
    float _PatchSize1;
    float _PatchAmount1;
    float _PatchSize2;
    float _PatchAmount2;
    float _TuftSprites;
    float _DetailAmount1;
    float _DetailHeight1;
    float _DetailAmount2;
    float _DetailHeight2;
    half _AlphaCutoff;
    half _ShadeVariation;
    half _LightBands;
    half _BandScatter;
    float _GustSize;
    float _GustSpeed;
    float _WindLean;
    float _Flutter;
CBUFFER_END

UNITY_INSTANCING_BUFFER_START(GrassInstance)
    UNITY_DEFINE_INSTANCED_PROP(float4, _GroundNormal)
UNITY_INSTANCING_BUFFER_END(GrassInstance)

struct GrassAttributes
{
    // Only the UV is read, so any quad works wherever its pivot is.
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct GrassCard
{
    float3 rootWS;
    float3 positionWS;
    float2 spriteUV;
    half3 tint;
    float random;
};

// Call after UNITY_SETUP_INSTANCE_ID.
GrassCard GrassExpandCard(GrassAttributes input)
{
    GrassCard card;
    card.rootWS = UNITY_MATRIX_M._m03_m13_m23;
    float3 random = PixelNatureRandom(card.rootWS.xz);
    card.random = random.z;

    float width = length(UNITY_MATRIX_M._m00_m10_m20);
    float height = length(UNITY_MATRIX_M._m01_m11_m21);

    // The sheet holds the ordinary tufts first and the two details in the last two cells.
    float tufts = max(1.0, round(_TuftSprites));
    float cell = min(floor(random.y * tufts), tufts - 1.0);
    if (random.x < _DetailAmount1)
    {
        cell = tufts;
        height *= _DetailHeight1;
        card.tint = _DetailColor1.rgb;
    }
    else if (random.x < _DetailAmount1 + _DetailAmount2)
    {
        cell = tufts + 1.0;
        height *= _DetailHeight2;
        card.tint = _DetailColor2.rgb;
    }
    else
    {
        card.tint = PixelNaturePatchColor(
            card.rootWS.xz,
            _BaseColor.rgb,
            _PatchColor1.rgb, _PatchSize1, _PatchAmount1,
            _PatchColor2.rgb, _PatchSize2, _PatchAmount2);
    }

    card.tint *= 1.0h + half(random.z * 2.0 - 1.0) * _ShadeVariation;
    card.spriteUV = float2((cell + input.uv.x) / (tufts + 2.0), input.uv.y);

    // The wind pushes the tip along the ground and takes a little height for it; the root stays.
    float2 windDirection = PixelNatureWindDirection();
    float lean = PixelNatureGust(card.rootWS.xz, _GustSize, _GustSpeed) * _WindLean * _PixelWindStrength;
    lean = min(lean, 1.2) * input.uv.y;
    float flutter = sin(_Time.y * (5.0 + random.y * 3.0) + random.z * TWO_PI) * _Flutter * _PixelWindStrength * input.uv.y;

    float3 cameraRight = UNITY_MATRIX_V[0].xyz;
    float3 cameraUp = UNITY_MATRIX_V[1].xyz;
    card.positionWS = card.rootWS
        + cameraRight * ((input.uv.x - 0.5) * width + flutter * height)
        + cameraUp * (input.uv.y * height)
        + float3(windDirection.x * lean, -0.4 * lean * lean, windDirection.y * lean) * height;
    return card;
}

void GrassClip(float2 spriteUV)
{
    clip(SAMPLE_TEXTURE2D(_SpriteSheet, sampler_SpriteSheet, spriteUV).a - _AlphaCutoff);
}

#endif
