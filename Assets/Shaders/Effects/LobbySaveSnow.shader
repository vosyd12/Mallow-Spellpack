Shader "Mallow/UI/Lobby Save Snow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Snow Atlas", 2D) = "black" {}
        [HDR] _CoreColor ("Snow Core", Color) = (1.55, 1.75, 2.35, 1)
        [HDR] _HaloColor ("Snow Halo", Color) = (0.24, 0.48, 0.92, 1)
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

            FragmentInput Vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.alpha = input.color.a;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(FragmentInput input) : SV_Target
            {
                half2 masks = tex2D(_MainTex, input.uv).rg;
                half core = saturate(masks.r * _CoreColor.a);
                half halo = saturate(masks.g * _HaloColor.a) * (1 - core);
                half3 color = _CoreColor.rgb * core + _HaloColor.rgb * halo;
                return half4(color, core + halo) * input.alpha;
            }
            ENDCG
        }
    }
}
