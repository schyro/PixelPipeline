// Enlarges the internal image to the screen without blurring it. Each screen pixel takes the colour
// of the internal pixel it lies in; one that straddles a border mixes the two by the area it has on
// either side, which keeps every art pixel the same size at scales that are not whole numbers.
Shader "Hidden/PixelPipeline/SharpUpscale"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // What the camera lost by snapping to whole pixels, as a share of the view.
            float2 _PixelSnapRemainder;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 position = (input.texcoord + _PixelSnapRemainder) * _BlitTexture_TexelSize.zw;
                float2 screenPixel = clamp(fwidth(position), 0.0001, 1.0);

                float2 border = round(position);
                float2 beyond = saturate((position - border) / screenPixel + 0.5);

                // Between two texel centres bilinear filtering is exactly this mix.
                float2 uv = (border - 0.5 + beyond) * _BlitTexture_TexelSize.xy;
                return SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
            }
            ENDHLSL
        }
    }
}
