Shader "Mallow/StaffSpark"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite bounds", 2D) = "white" {}
        _Radius("Sprite radius", Float) = 3.46
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One, Zero One
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Radius;
            CBUFFER_END
            struct Input { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Output { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; half4 tint : COLOR; };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.pos = TransformObjectToHClip(v.positionOS);
                o.uv = v.positionOS.xy / _Radius;
                o.tint = v.color * unity_SpriteColor;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half2 p = abs(i.uv);
                half d = length(p);
                half glow = saturate(1 - d);
                half rays = saturate(1 - min(p.x,p.y) * 26 - d * 1.12);
                half core = 1 - smoothstep(0.04,0.22,d);
                half3 rgb = i.tint.rgb * glow * glow + (core + rays * rays) * 1.8;
                return half4(rgb, i.tint.a);
            }
            ENDHLSL
        }
    }
}
