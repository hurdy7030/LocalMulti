Shader "LocalMulti/PixelOutline"
{
    Properties
    {
        _DepthEdgeStrength ("Depth Edge Strength", Range(0, 1)) = 0.4
        _NormalEdgeStrength ("Normal Edge Strength", Range(0, 1)) = 0.3
        _DepthThreshold ("Depth Threshold (World Units)", Float) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "PixelOutline"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _DepthEdgeStrength;
                float _NormalEdgeStrength;
                float _DepthThreshold;
            CBUFFER_END

            bool IsBackground(float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    return rawDepth <= 0.0000001;
                #else
                    return rawDepth >= 0.9999999;
                #endif
            }

            float EyeDepth(float rawDepth)
            {
                return unity_OrthoParams.w > 0.5
                    ? LinearDepthToEyeDepth(rawDepth)
                    : LinearEyeDepth(rawDepth, _ZBufferParams);
            }

            float3 ViewNormal(float2 uv)
            {
                return SafeNormalize(TransformWorldToViewDir(SampleSceneNormals(uv)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
                // Depth/normals use screen UV, independently of the color-copy flip.
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(uv);
                if (IsBackground(rawDepth) || (_DepthEdgeStrength <= 0 && _NormalEdgeStrength <= 0))
                    return color;

                float depth = EyeDepth(rawDepth);
                float3 normal = ViewNormal(uv);
                float2 texel = rcp(_ScaledScreenParams.xy);
                const float2 offsets[4] = {
                    float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1)
                };
                float depthDiffSum = 0;
                float normalIndicator = 0;
                float threshold = max(_DepthThreshold, 0.0001);

                [unroll] for (int i = 0; i < 4; i++)
                {
                    float2 neighborUV = clamp(uv + offsets[i] * texel, texel * 0.5, 1 - texel * 0.5);
                    float neighborRaw = SampleSceneDepth(neighborUV);
                    float diff = EyeDepth(neighborRaw) - depth;
                    // Only shade the foreground side of a depth boundary.
                    depthDiffSum += max(diff, 0);
                    if (!IsBackground(neighborRaw))
                    {
                        float3 neighborNormal = ViewNormal(neighborUV);
                        float bias = smoothstep(-0.01, 0.01, dot(normal - neighborNormal, float3(1, 1, 1)));
                        float shallowerSide = step(-threshold * 0.1, diff);
                        normalIndicator += max(0, 1 - dot(normal, neighborNormal)) * shallowerSide * bias;
                    }
                }

                float depthEdge = floor(smoothstep(threshold, threshold * 2, depthDiffSum) * 2) * 0.5;
                float normalEdge = step(0.1, normalIndicator);
                float strength = (_DepthEdgeStrength > 0 && depthEdge > 0)
                    ? 1 - _DepthEdgeStrength * depthEdge
                    : 1 + _NormalEdgeStrength * normalEdge;
                return half4(color.rgb * strength, color.a);
            }
            ENDHLSL
        }
    }
}