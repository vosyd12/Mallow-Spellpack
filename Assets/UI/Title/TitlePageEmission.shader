Shader "Mallow/Title/Page Emission"
{
    Properties
    {
        [PerRendererData] _MainTex ("Outline Sprite", 2D) = "white" {}
        _Emission ("Emission Strength", Range(0, 8)) = 2.4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Emission;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                output.color = input.color;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float4 outline = tex2D(_MainTex, input.uv) * input.color;
                return float4(outline.rgb * _Emission, outline.a);
            }
            ENDCG
        }
    }
}
