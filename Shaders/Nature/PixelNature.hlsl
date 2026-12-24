#ifndef PIXEL_PIPELINE_NATURE_INCLUDED
#define PIXEL_PIPELINE_NATURE_INCLUDED

// What grass, the ground under it, and foliage have in common: patches of colour laid out in the
// world and gusts of the shared wind. Both are computed rather than read from textures, so a
// meadow and its ground get the same patches from the same numbers.
//
// Requires Core.hlsl to be included first.

float4 _PixelWindDirection;
float _PixelWindStrength;

// 0-1 from a grid cell. Integer mixing, because the usual sine hash repeats far from the origin.
float PixelNatureHash(int2 cell, uint salt)
{
    uint state = asuint(cell.x) * 0x9E3779B1u + salt * 0x632BE5ABu;
    state = (state ^ (state >> 16)) + asuint(cell.y) * 0x85EBCA77u;
    state = (state ^ (state >> 15)) * 0x2C1B3C6Du;
    state = (state ^ (state >> 12)) * 0x297A2D39u;
    return (state ^ (state >> 15)) * (1.0 / 4294967296.0);
}

// Three independent 0-1 values that belong to a point on the ground, to the centimetre.
float3 PixelNatureRandom(float2 positionXZ)
{
    int2 cell = int2(floor(positionXZ * 100.0));
    return float3(PixelNatureHash(cell, 1u), PixelNatureHash(cell, 2u), PixelNatureHash(cell, 3u));
}

float PixelNatureNoise(float2 position, uint salt)
{
    int2 cell = int2(floor(position));
    float2 blend = frac(position);
    blend = blend * blend * (3.0 - 2.0 * blend);
    float bottom = lerp(PixelNatureHash(cell, salt), PixelNatureHash(cell + int2(1, 0), salt), blend.x);
    float top = lerp(PixelNatureHash(cell + int2(0, 1), salt), PixelNatureHash(cell + int2(1, 1), salt), blend.x);
    return lerp(bottom, top, blend.y);
}

// True inside a patch. size is the width of a typical patch in metres and amount roughly the share
// of the ground that patches cover.
bool PixelNaturePatch(float2 positionXZ, float size, float amount, uint salt)
{
    float2 position = positionXZ / max(size, 0.01);
    // The second layer is turned as well as finer, which keeps the grid of the first from showing.
    float2 turned = float2(position.x * 0.8 - position.y * 0.6, position.x * 0.6 + position.y * 0.8);
    float noise = PixelNatureNoise(position, salt) * 0.68 + PixelNatureNoise(turned * 2.7, salt + 17u) * 0.32;
    // Averaged noise crowds around one half; stretching it makes amount close to a real share.
    return smoothstep(0.12, 0.88, noise) > 1.0 - amount;
}

half3 PixelNaturePatchColor(
    float2 positionXZ,
    half3 baseColor,
    half3 patchColor1, float patchSize1, float patchAmount1,
    half3 patchColor2, float patchSize2, float patchAmount2)
{
    if (PixelNaturePatch(positionXZ, patchSize2, patchAmount2, 101u))
        return patchColor2;
    return PixelNaturePatch(positionXZ, patchSize1, patchAmount1, 211u) ? patchColor1 : baseColor;
}

float2 PixelNatureWindDirection()
{
    float2 direction = _PixelWindDirection.xz;
    float directionLength = length(direction);
    return directionLength > 0.0001 ? direction / directionLength : float2(1.0, 0.0);
}

// How hard the wind blows at a point right now, 0-1. Gusts are fronts that cross the ground with
// the wind, broader than they are deep; smaller, faster ones run through them. Wind strength is
// left to the caller: scaling the travel by it would make every front jump when it changes.
float PixelNatureGust(float2 positionXZ, float gustSize, float gustSpeed)
{
    float2 along = PixelNatureWindDirection();
    float2 across = float2(-along.y, along.x);
    float2 position = float2(dot(positionXZ, along), dot(positionXZ, across) * 0.45);
    float travelled = _Time.y * gustSpeed;
    float inverseSize = 1.0 / max(gustSize, 0.01);
    float front = PixelNatureNoise(float2(position.x - travelled, position.y) * inverseSize, 307u);
    float ripple = PixelNatureNoise(float2(position.x - travelled * 1.6, position.y) * (inverseSize * 3.1), 401u);
    // Averaged noise rarely leaves the middle; spread it, so there is a lull between two fronts.
    return smoothstep(0.2, 0.8, front * 0.75 + ripple * 0.25);
}

#endif
