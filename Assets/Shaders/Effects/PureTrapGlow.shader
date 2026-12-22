Shader "Mallow/Effects/PureTrapGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Trap sprite", 2D) = "white" {}
        _Intensity ("HDR intensity", Range(1, 8)) = 1.4
        _BlurRadius ("Blur radius (texture pixels)", Range(0, 8)) = 3
        _GlowStrength ("Glow strength", Range(0, 2)) = 0.85
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half _Intensity;
                float _BlurRadius;
                half _GlowStrength;
            CBUFFER_END

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionCS = TransformObjectToHClip(UnityFlipSprite(input.positionOS, unity_SpriteProps.xy));
                output.uv = input.uv;
                output.tint = input.color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float2 offset = _MainTex_TexelSize.xy * _BlurRadius;
                float2 horizontal = float2(offset.x, 0);
                float2 vertical = float2(0, offset.y);
                float2 diagonal = float2(offset.x, -offset.y);

                half cardinalAlpha =
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + horizontal).a +
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - horizontal).a +
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + vertical).a +
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - vertical).a;
                half diagonalAlpha =
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + offset).a +
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - offset).a +
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + diagonal).a +
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - diagonal).a;
                half blurredAlpha = (4.0h * sprite.a + 2.0h * cardinalAlpha + diagonalAlpha) / 16.0h;

                half coverage = sprite.a * input.tint.a;
                half3 core = sprite.rgb * input.tint.rgb * coverage;
                // 문양의 원래 선은 유지하고 주변의 빈 공간에만 번진 빛을 더한다.
                half glow = blurredAlpha * (1.0h - sprite.a) * input.tint.a * _GlowStrength;
                half3 light = half3(0.68h, 0.32h, 1.0h) * glow;
                return half4((core + light) * _Intensity, coverage);
            }
            ENDHLSL
        }
    }
}
