#ifndef PIXEL_PIPELINE_CLOUD_COMMON_INCLUDED
#define PIXEL_PIPELINE_CLOUD_COMMON_INCLUDED

// The cloud layer as seen from the ground: how open the sky is above a point, along the light. The
// numbers come ready-made from PixelPipelineSettings.ApplyCloudGlobals.

TEXTURE2D(_CloudNoise);
SAMPLER(sampler_CloudNoise);
// xy: metres the light moves sideways for every metre it falls, z: height of the layer,
// w: 1 / size of the pattern in metres, 0 while there is no usable layer.
float4 _CloudLayer;
// How far the wind has carried the two layers of noise, in their UVs.
float4 _CloudDrift;
// x: share of the sky that is covered, y: softness of the edges, z: shadow strength,
// w: number of flat tones, 0 for a smooth gradient.
float4 _CloudCover;

// The billows are the same noise as the masses, finer and turned so the two never line up.
#define PIXEL_CLOUD_BILLOW_SCALE 2.3
static const float2x2 PixelCloudBillowTurn = float2x2(0.8, -0.6, 0.6, 0.8);

// 0 under cloud, 1 in the open. A higher level reads a blurred, wider patch of the sky.
float PixelPipelineCloudOpenness(float3 positionWS, float lod)
{
    if (_CloudLayer.w <= 0.0)
        return 1.0;

    float2 skyXZ = positionWS.xz - _CloudLayer.xy * (_CloudLayer.z - positionWS.y);
    float2 massUV = skyXZ * _CloudLayer.w;
    float2 billowUV = mul(PixelCloudBillowTurn, massUV) * PIXEL_CLOUD_BILLOW_SCALE;
    float mass = SAMPLE_TEXTURE2D_LOD(_CloudNoise, sampler_CloudNoise, massUV + _CloudDrift.xy, lod).r;
    float billow = SAMPLE_TEXTURE2D_LOD(
        _CloudNoise, sampler_CloudNoise, billowUV + _CloudDrift.zw, lod + log2(PIXEL_CLOUD_BILLOW_SCALE)).r;

    // Noise values crowd around the middle. Spread evenly, the share of the sky below any height is
    // that height, so the covered share can be used as a waterline: whatever lies below it is cloud.
    float height = smoothstep(0.31, 0.68, lerp(mass, billow, 0.3));
    float softness = max(_CloudCover.y, 0.001);
    float waterline = lerp(-0.5 * softness, 1.0 + 0.5 * softness, _CloudCover.x);
    return saturate((height - waterline) / softness + 0.5);
}

// What the clouds leave of the light at a point, in flat tones so an edge reads as a few steps.
float PixelPipelineCloudLight(float3 positionWS)
{
    float openness = PixelPipelineCloudOpenness(positionWS, 0.0);
    float tones = _CloudCover.w;
    if (tones > 0.5)
        openness = min(floor(openness * (tones + 1.0)), tones) / tones;
    return 1.0 - (1.0 - openness) * _CloudCover.z;
}

#endif
