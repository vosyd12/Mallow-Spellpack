Shader "Mallow/SlimeGel"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _BodySize("Sprite width and height", Vector) = (1.46875, 1.2265625, 0, 0)
        _HighlightColor("Upper highlight", Color) = (0.76, 0.94, 1, 1)
        _HighlightStrength("Highlight strength", Range(0, 1)) = 0.23
        _GroundColor("Ground reflection", Color) = (0.42, 0.72, 0.32, 1)
        _GroundStrength("Ground reflection strength", Range(0, 1)) = 0.22
        _HitColor("Hit", Color) = (1, 0.4, 0.4, 1)
        _HitAmount("Hit amount", Range(0, 1)) = 0
        _HitCenterStrength("Hit center", Range(0, 1)) = 0.12
        _HitRimWidth("Rim width", Range(0.01, 1)) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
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
                float2 body : TEXCOORD3;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4x4 _HitWorldToArea;
                float4 _BodySize;
                half4 _HighlightColor, _GroundColor, _HitColor;
                half _HighlightStrength, _GroundStrength, _HitAmount, _HitCenterStrength, _HitRimWidth;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                // 몸체의 하단 중앙 피벗을 기준으로 에셋의 좌표를 정규화한다.
                float2 body = input.positionOS.xy * 2.0 / _BodySize.xy - float2(0, 1);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonLitVertex(input);
                output.tint = input.color * unity_SpriteColor;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.hit = 2.0 * mul(_HitWorldToArea, float4(world, 1)).xy;

                // 좌우 반전 후에도 하이라이트는 카메라 왼쪽 위에 머문다.
                float2 viewX = TransformWorldToViewDir(TransformObjectToWorldDir(float3(1, 0, 0))).xy;
                float2 viewY = TransformWorldToViewDir(TransformObjectToWorldDir(float3(0, 1, 0))).xy;
                output.body = viewX * (body.x * unity_SpriteProps.x) + viewY * (body.y * unity_SpriteProps.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.tint;
                float2 highlightOffset = (input.body - float2(-0.37, 0.54)) * float2(1.60, 2.50);
                half highlight = 1.0 - smoothstep(0.02, 1.0, dot(highlightOffset, highlightOffset));
                half ground = (1.0 - smoothstep(0.08, 0.58, abs(input.body.y + 0.72)))
                    * (1.0 - smoothstep(0.35, 1.0, abs(input.body.x)));
                // 어두운 외곽선은 살리고 몸체 안쪽에만 빛을 섞는다.
                half inside = smoothstep(0.08, 0.34, max(sprite.r, max(sprite.g, sprite.b)));
                sprite.rgb += _HighlightColor.rgb * (highlight * inside * _HighlightStrength);
                sprite.rgb = lerp(sprite.rgb, _GroundColor.rgb, ground * inside * _GroundStrength);

                half rim = smoothstep(1 - _HitRimWidth, 1, length(input.hit));
                half hit = _HitAmount * _HitColor.a * lerp(_HitCenterStrength, 1, rim);
                sprite.rgb = lerp(sprite.rgb, _HitColor.rgb, saturate(hit));

                SurfaceData2D surface;
                InputData2D data;
                InitializeSurfaceData(sprite.rgb, sprite.a, half4(1, 1, 1, 1), surface);
                InitializeInputData(input.uv, input.lightingUV, data);
                return CombinedShapeLightShared(surface, data);
            }
            ENDHLSL
        }
    }
}
