Shader "Mallow/StaffSpark"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite bounds", 2D) = "white" {}
        _Radius("Sprite radius", Float) = 3.46
        _Intensity("Emission intensity", Range(0, 8)) = 2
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
                half _Intensity;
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
                half halo = 1 - smoothstep(0, 0.95, d);
                half core = 1 - smoothstep(0, 0.28, d);
                // 광선의 폭과 길이를 따로 감쇠시켜 옆면과 끝이 후광에 자연스럽게 섞이게 한다.
                half rayAcross = 1 - smoothstep(0, 0.065, min(p.x, p.y));
                half rayAlong = 1 - smoothstep(0.12, 0.68, max(p.x, p.y));
                half rays = rayAcross * rayAlong;
                // 중심은 HDR 값을 출력해 카메라의 Bloom에 퍼지게 한다.
                half3 rgb = (i.tint.rgb * halo * halo * 0.55 + core + rays * 0.8) * _Intensity;
                return half4(rgb, i.tint.a);
            }
            ENDHLSL
        }
    }
}
