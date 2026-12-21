Shader "Mallow/Effects/BulletGlow"
{
    Properties
    {
        [HDR] _Emission ("Emission", Color) = (0.65, 1.6, 1.5, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend One One, Zero One

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Emission;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 radialUV : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.radialUV = uv * 2 - 1;
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half radiusSquared = dot(input.radialUV, input.radialUV);
                // 파티클 쿼드 경계 전에 빛을 0으로 보내 네모난 윤곽을 없앤다.
                half halo = 1 - smoothstep(0, 0.96, radiusSquared);
                half core = 1 - smoothstep(0, 0.24, radiusSquared);
                half light = (0.7 * core + 0.3 * halo * halo) * input.color.a * _Emission.a;
                return half4(_Emission.rgb * input.color.rgb * light, 0);
            }
            ENDHLSL
        }
    }
}
