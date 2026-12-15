Shader "Mallow/Effects/DamageSpark"
{
    Properties
    {
        [HDR] _Emission ("Spark emission", Color) = (4, 3, 1.5, 1)
        _Halo ("Soft halo", Range(0, 0.5)) = 0.12
        _RayWidth ("Ray width", Range(0.02, 0.3)) = 0.1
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
                float4 _Emission;
                float _Halo, _RayWidth;
            CBUFFER_END
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p);
                o.uv = uv * 2 - 1;
                o.color = color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = abs(i.uv);
                float r2 = dot(p,p);
                float fade = saturate(1 - max(p.x,p.y));
                float width = _RayWidth * fade + 0.015;
                float rays = (1 - smoothstep(0, width, min(p.x,p.y))) * fade;
                float core = 1 - smoothstep(0, 0.08, r2);
                float halo = saturate(1 - r2);
                float light = max(core, rays) + _Halo * halo * halo * halo;
                return half4(_Emission.rgb * i.color.rgb * (light * i.color.a * _Emission.a), 0);
            }
            ENDHLSL
        }
    }
}