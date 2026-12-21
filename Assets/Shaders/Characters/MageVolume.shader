Shader "Mallow/MageVolume"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _Shape("Atlas normals XY", 2D) = "gray" {}
        _Strength("Volume", Range(0, 1)) = 0.55
        _HitColor("Hit", Color) = (1, 0.4, 0.4, 1)
        _HitAmount("Hit amount", Range(0, 1)) = 0
        _HitCenterStrength("Hit center", Range(0, 1)) = 0.12
        _HitRimWidth("Rim width", Range(0.01, 1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 tint : COLOR;
                float2 hit : TEXCOORD2;
                half2 light : TEXCOORD3;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            TEXTURE2D(_Shape);
            SAMPLER(sampler_Shape);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _HitWorldToArea;
                half4 _HitColor;
                half _Strength, _HitAmount, _HitCenterStrength, _HitRimWidth;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(v);
                o.tint = v.color * unity_SpriteColor;
                float3 world = TransformObjectToWorld(v.positionOS);
                o.hit = 2 * mul(_HitWorldToArea, float4(world, 1)).xy;
                // 파츠 축을 카메라 기준으로 변환해 좌우 반전과 본 회전을 조명에 반영한다.
                float3 viewX = TransformWorldToViewDir(TransformObjectToWorldDir(float3(1, 0, 0)));
                float3 viewY = TransformWorldToViewDir(TransformObjectToWorldDir(float3(0, 1, 0)));
                const float2 lightDirection = float2(-0.65, 0.76);
                o.light = float2(dot(viewX.xy, lightDirection), dot(viewY.xy, lightDirection)) * unity_SpriteProps.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.tint;
                half2 shape = SAMPLE_TEXTURE2D(_Shape, sampler_Shape, i.uv).rg;
                half light = dot(shape * 2 - 1, i.light);
                half3 tone = lerp(half3(0.76, 0.79, 0.86), half3(1.22, 1.18, 1.11), smoothstep(-0.65, 0.65, light));
                c.rgb *= lerp(1.0h, tone, _Strength);
                // HitEffectVisual이 전달한 피격 영역과 섬광 강도를 유지한다.
                half rim = smoothstep(1 - _HitRimWidth, 1, length(i.hit));
                half hit = _HitAmount * _HitColor.a * lerp(_HitCenterStrength, 1, rim);
                c.rgb = lerp(c.rgb, _HitColor.rgb, saturate(hit));
                SurfaceData2D surface;
                InputData2D data;
                InitializeSurfaceData(c.rgb, c.a, half4(1,1,1,1), surface);
                InitializeInputData(i.uv, i.lightingUV, data);
                return CombinedShapeLightShared(surface, data);
            }
            ENDHLSL
        }
    }
}
