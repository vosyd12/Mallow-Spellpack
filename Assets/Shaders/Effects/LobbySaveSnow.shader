Shader "Mallow/UI/Lobby Save Snow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Snow Atlas", 2D) = "black" {}
        [HDR] _CoreColor ("Snow Core", Color) = (1.55, 1.75, 2.35, 1)
        [HDR] _HaloColor ("Snow Halo", Color) = (0.24, 0.48, 0.92, 1)
        [HDR] _RingColor ("Shockwave", Color) = (0.22, 0.85, 1, 0.8)
        [HDR] _SparkColor ("Starbursts", Color) = (1.8, 1.1, 0.32, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct VertexInput
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                half alpha : COLOR0;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            half4 _CoreColor;
            half4 _HaloColor;
            half4 _RingColor;
            half4 _SparkColor;

            FragmentInput Vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.alpha = input.color.a;
                output.uv = input.uv;
                return output;
            }

            // 길이가 다른 십자 빛살과 밝은 중심을 한 번에 만든다.
            half Star(float2 offset, float size)
            {
                float2 q = abs(offset) / size;
                return saturate(1 - max(q.x, q.y) - 4 * min(q.x, q.y))
                     + saturate(1 - 3 * dot(q, q));
            }

            half4 Frag(FragmentInput input) : SV_Target
            {
                half2 masks = tex2D(_MainTex, input.uv).rg;
                half core = saturate(masks.r * _CoreColor.a);
                half halo = saturate(masks.g * _HaloColor.a) * (1 - core);
                half3 color = _CoreColor.rgb * core + _HaloColor.rgb * halo;

                // Saved.anim의 6×6 UV 프레임에 맞춰 저장할 때마다 같은 시점에 발광한다.
                float2 grid = input.uv * 6;
                float2 cell = clamp(floor(grid), 0, 5);
                float2 p = grid - cell - 0.5;
                float t = (cell.x + 6 * cell.y) / 35;
                float travel = 1 - (1 - t) * (1 - t) * (1 - t);

                // 버튼 위에서 짧게 번쩍인 뒤 고리가 퍼지며 사라진다.
                float2 beam = p * float2(3.6, 21);
                float flash = exp2(-dot(beam, beam)) * saturate(1 - 5 * t);
                float distanceToRing = abs(length(p) - (0.065 + 0.36 * travel));
                float ring = saturate(1 - 105 * distanceToRing)
                           + 0.36 * saturate(1 - 22 * distanceToRing);
                color += _RingColor.rgb * _RingColor.a *
                         (flash + ring * (1 - smoothstep(0.06, 0.6, t)));

                // 서로 다른 거리까지 날아가는 별빛은 고리보다 오래 남긴다.
                float spread = 0.2 + 0.8 * travel;
                half stars = Star(p - float2(-0.33,  0.22) * spread, 0.053)
                           + Star(p - float2( 0.12,  0.36) * spread, 0.039)
                           + Star(p - float2( 0.37,  0.12) * spread, 0.062)
                           + Star(p - float2( 0.23, -0.29) * spread, 0.045)
                           + Star(p - float2(-0.16, -0.34) * spread, 0.058)
                           + Star(p - float2(-0.40, -0.09) * spread, 0.036);
                color += _SparkColor.rgb * _SparkColor.a * stars * (1 - smoothstep(0.22, 0.85, t));
                return half4(color, core + halo) * input.alpha;
            }
            ENDCG
        }
    }
}
