Shader "Mallow/Title/Local Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite mask", 2D) = "white" {}
        [KeywordEnum(Pool, Rim, Highlight, Button)] _Mode ("Light shape", Float) = 0
        [HDR] _Tint ("Light color", Color) = (1,0.68,0.2,1)
        _Power ("Intensity", Range(0,4)) = 1
        _Source ("Light position in sprite UV", Vector) = (1,1,0,0)
        _Width ("Rim width in texels", Range(1,14)) = 5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha One
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _MODE_POOL _MODE_RIM _MODE_HIGHLIGHT _MODE_BUTTON
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Tint, _Source;
            float _Width, _Power;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float2 p = abs(uv * 2 - 1);
                #if defined(_MODE_RIM)
                    // Sample toward the page. Only the illuminated silhouette catches the rim.
                    float4 art = tex2D(_MainTex, uv);
                    float2 delta = _Source.xy - uv;
                    float2 stepUV = delta * rsqrt(max(dot(delta,delta),.0001))
                                  * _Width * _MainTex_TexelSize.xy;
                    float edge = 1 - .5 * (tex2D(_MainTex, uv + stepUV).a
                                         + tex2D(_MainTex, uv + stepUV * .5).a);
                    float facing = 1 - smoothstep(.16,1.02,length(delta));
                    float mask = art.a * facing * (edge + .22 * art.r);
                #elif defined(_MODE_HIGHLIGHT)
                    float4 art = tex2D(_MainTex, uv);
                    float mask = art.a * smoothstep(.4,.95,art.r) * saturate(art.g * 1.8);
                #elif defined(_MODE_BUTTON)
                    // Rounded halo in the padded bounds, leaving the label clear.
                    float2 q = p * float2(2.4,1) - float2(1.51,.16);
                    float d = length(max(q,0)) + min(max(q.x,q.y),0) - .46;
                    float mask = 1 - smoothstep(.01,.32,abs(d));
                #else
                    float falloff = saturate(1 - dot(p,p));
                    float mask = falloff * falloff * falloff;
                #endif
                return float4(_Tint.rgb * i.color.rgb * _Power, mask * i.color.a * _Tint.a);
            }
            ENDCG
        }
    }
}
