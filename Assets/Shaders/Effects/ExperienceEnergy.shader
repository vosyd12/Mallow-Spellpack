Shader "Mallow/Effects/ExperienceEnergy"
{
    Properties
    {
        [Enum(Core,0,Trail,1,Spark,2,Pulse,3)] _Shape ("Shape", Float) = 0
        [HDR] _Emission ("Emission", Color) = (0.15, 1.65, 1.18, 1)
        [HDR] _Center ("Center", Color) = (2.15, 2.45, 2.35, 1)
        _CoreHalo ("Core halo", Range(0, 0.6)) = 0.24
        _Opacity ("Opacity", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend One [_DstBlend], Zero One
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Emission, _Center;
                float _Shape, _Opacity, _DstBlend, _CoreHalo;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                output.color = _Shape < 0.5 ? half4(1,1,1,1) : color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float r = length(p);
                half3 light = _Emission.rgb;
                half mask;
                if (_Shape < 0.5)
                {
                    half body = 1 - smoothstep(0.56, 0.71, r);
                    // 본체의 원형 후광만 조절하고 가장자리에서 투명하게 끝낸다.
                    half halo = _CoreHalo * (1 - smoothstep(0.54, 1, r));
                    mask = lerp(halo, 1, body);
                    light = lerp(_Center.rgb, light, smoothstep(0.13, 0.56, r));
                }
                else if (_Shape < 1.5)
                {
                    mask = 1 - smoothstep(0.05, 1, abs(p.y));
                    light = lerp(light, _Center.rgb, 0.47 * mask);
                }
                else if (_Shape < 2.5)
                {
                    mask = 1 - smoothstep(0.23, 1, r);
                    light = lerp(light, _Center.rgb, mask * mask);
                }
                else
                {
                    mask = pow(saturate(1 - r*r), 4);
                }
                half alpha = mask * input.color.a * _Opacity;
                return half4(light * input.color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
