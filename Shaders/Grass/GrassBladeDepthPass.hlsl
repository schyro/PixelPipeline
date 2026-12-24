#ifndef PIXEL_PIPELINE_GRASS_DEPTH_PASS_INCLUDED
#define PIXEL_PIPELINE_GRASS_DEPTH_PASS_INCLUDED

#include "Packages/com.schyro.pixel-pipeline/Shaders/Grass/GrassBladeCommon.hlsl"

struct GrassDepthVaryings
{
    float4 positionCS : SV_POSITION;
    float2 spriteUV : TEXCOORD0;
};

GrassDepthVaryings GrassDepthVertex(GrassAttributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    GrassCard card = GrassExpandCard(input);

    GrassDepthVaryings output;
    output.positionCS = TransformWorldToHClip(card.positionWS);
    output.spriteUV = card.spriteUV;
    return output;
}

half4 GrassDepthFragment(GrassDepthVaryings input) : SV_Target
{
    GrassClip(input.spriteUV);
    return 0;
}

// Not a normal but the mark the outline pass skips. The depth is still written, so grass hides the
// lines of whatever stands behind it.
half4 GrassOutlineOptOutFragment(GrassDepthVaryings input) : SV_Target
{
    GrassClip(input.spriteUV);
    return half4(1.0, 0.0, 1.0, 1.0);
}

#endif
