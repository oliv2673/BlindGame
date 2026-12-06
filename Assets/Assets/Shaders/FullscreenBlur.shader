
Shader "Custom/FullscreenBlur"
{
    Properties
    {
        _BlurRadius ("Blur Strength", Range(0, 30)) = 30
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _BlurRadius;

            
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 pixel = _BlitTexture_TexelSize.xy * _BlurRadius;

                half4 color = 0;
                float totalWeight = 0;

                // Circular Gaussian blur
                const int samples = 32;

                for (int i = 0; i < samples; i++)
                {
                    float angle = i * 2.39996323;
                    float radius = sqrt((i + 0.5) / samples);

                    float2 offset = float2(
                        cos(angle),
                        sin(angle)
                    ) * radius * pixel;

                    float weight = exp(-radius * radius * 3.0);

                    color += SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        uv + offset
                    ) * weight;

                    totalWeight += weight;
                }

                return color / totalWeight;
            }


            ENDHLSL
        }
    }
}
