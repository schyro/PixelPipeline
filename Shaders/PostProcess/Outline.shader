// Draws two kinds of line from depth and normals: a dark one where the scene breaks off behind a
// nearer surface, and a bright one along edges where a surface turns.
Shader "Hidden/PixelPipeline/Outline"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            // x: brightness, y: opacity.
            float2 _SilhouetteLine;
            float2 _CreaseLine;
            // x: reach in pixels, y: smallest gap in metres, zw: turn at which a crease appears and is full.
            float4 _OutlineDetection;

            // Past this slope a surface is seen edge-on and its normal says little about its depth.
            #define MAXIMUM_SLOPE 6.0

            struct Surface
            {
                float depth;
                // Depth covered per metre across the view and per metre up it, either way.
                float2 slope;
                float3 normal;
                // Grass and foliage write a mark instead of a normal to stay out of the outline.
                bool ignored;
            };

            Surface ReadSurface(int2 pixel)
            {
                pixel = clamp(pixel, 0, int2(_BlitTexture_TexelSize.zw) - 1);
                float2 uv = (pixel + 0.5) * _BlitTexture_TexelSize.xy;

                Surface surface;
                float rawDepth = SampleSceneDepth(uv);
                surface.depth = unity_OrthoParams.w > 0.5
                    ? LinearDepthToEyeDepth(rawDepth)
                    : LinearEyeDepth(rawDepth, _ZBufferParams);

                float3 encoded = SampleSceneNormals(uv);
                surface.ignored = all(abs(encoded - float3(1.0, 0.0, 1.0)) < 0.02);
                surface.normal = SafeNormalize(encoded);
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, surface.normal);
                surface.slope = min(abs(normalVS.xy) / max(normalVS.z, 0.01), MAXIMUM_SLOPE);
                return surface;
            }

            // How much farther a lies than b beyond what their slopes account for. Two samples of
            // one connected surface can differ by no more than the steeper slope covers between
            // them, so a floor running away from the camera has no gaps however flat the view is.
            float GapBehind(Surface a, Surface b, float2 stepMetres)
            {
                float explained = max(dot(a.slope, stepMetres), dot(b.slope, stepMetres));
                return a.depth - b.depth - explained;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int2 pixel = int2(input.texcoord * _BlitTexture_TexelSize.zw);
                Surface centre = ReadSurface(pixel);
                if (centre.ignored)
                    return 0.0;

                int reach = max(1, (int)round(_OutlineDetection.x));
                float viewHeight = unity_OrthoParams.w > 0.5
                    ? unity_OrthoParams.y * 2.0
                    : centre.depth * 2.0 / abs(UNITY_MATRIX_P._m11);
                float metresPerPixel = viewHeight * _BlitTexture_TexelSize.y;

                int2 nearestPixel = pixel;
                float nearestDepth = centre.depth;
                float widestGap = 0.0;
                float turn = 0.0;

                // The eight neighbours as four pairs facing each other across the centre.
                static const int2 directions[4] = { int2(1, 0), int2(0, 1), int2(1, 1), int2(1, -1) };
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float3 bend = 0.0;
                    [unroll]
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int2 offset = directions[i] * (side * reach);
                        Surface neighbour = ReadSurface(pixel + offset);
                        if (neighbour.ignored)
                            continue;

                        float2 stepMetres = abs(float2(offset)) * metresPerPixel;
                        float gap = GapBehind(centre, neighbour, stepMetres);
                        widestGap = max(widestGap, gap);
                        if (neighbour.depth < nearestDepth)
                        {
                            nearestDepth = neighbour.depth;
                            nearestPixel = pixel + offset;
                        }

                        // Only a neighbour on the same surface says anything about how it turns.
                        if (max(gap, GapBehind(neighbour, centre, stepMetres)) < _OutlineDetection.y)
                            bend += neighbour.normal - centre.normal;
                    }

                    // On an even curve the two sides cancel out; at an edge one of them is left over.
                    if (i < 2)
                        turn = max(turn, 0.5 * dot(bend, bend));
                }

                if (widestGap > _OutlineDetection.y)
                {
                    nearestPixel = clamp(nearestPixel, 0, int2(_BlitTexture_TexelSize.zw) - 1);
                    half3 nearest = LOAD_TEXTURE2D(_BlitTexture, nearestPixel).rgb;
                    return half4(nearest * _SilhouetteLine.x, _SilhouetteLine.y);
                }

                half crease = smoothstep(_OutlineDetection.z, _OutlineDetection.w, turn);
                half3 own = LOAD_TEXTURE2D(_BlitTexture, pixel).rgb;
                return half4(own * _CreaseLine.x, crease * _CreaseLine.y);
            }
            ENDHLSL
        }
    }
}
