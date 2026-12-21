Shader "Mallow/Effects/BulletBody"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bullet sprite", 2D) = "white" {}
        [HDR] _Emission ("Body emission", Color) = (0.55, 1.65, 1.55, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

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
            CBUFFER_START(UnityPerMaterial)
                half4 _Emission;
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
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // 스프라이트의 투명도로 윤곽을 유지하고 밝은 부분만 HDR Bloom을 받게 한다.
                half coverage = sprite.a * input.tint.a;
                half detail = max(sprite.r, max(sprite.g, sprite.b));
                half brightness = lerp(0.35h, 1.0h, detail);
                return half4(_Emission.rgb * input.tint.rgb * brightness, coverage);
            }
            ENDHLSL
        }
    }
}
