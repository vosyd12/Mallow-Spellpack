Shader "Mallow/Title/Shimmer"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [KeywordEnum(Logo, Meadow, Play)] _Effect ("Effect", Float) = 0
        _Strength ("Strength", Range(0,2)) = 1
        _Period ("Cycle (seconds)", Range(1,12)) = 6.4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _EFFECT_LOGO _EFFECT_MEADOW _EFFECT_PLAY
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Strength, _Period;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(appdata_full input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                o.color = input.color;
                return o;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = frac(_Time.y / _Period);
                #if defined(_EFFECT_MEADOW)
                    // 9-slice UVs keep the wind anchored to the painted tree canopies.
                    float2 p = float2(uv.x, 1-uv.y) * float2(941,1672);
                    float edge = 1-smoothstep(182,245,min(p.x,941-p.x));
                    float canopy = 1-smoothstep(82,127,min(abs(p.y-88),min(abs(p.y-508),abs(p.y-1495))));
                    float gust = sin(6.283185*t+p.y*.007+p.x*.012) + .28*sin(18.85*t+p.y*.013);
                    float foliage = max(edge * (.38 + .62*canopy), .38 * smoothstep(1515,1590,p.y));
                    uv.x += gust * foliage * _Strength * .0035 * saturate(min(p.x,941-p.x)/12);
                #endif
                float4 col = tex2D(_MainTex, uv) * input.color;
                #if defined(_EFFECT_LOGO)
                    float band = 1-smoothstep(.012,.094,abs(uv.x-.26*uv.y-(t*8-0.45)));
                    col.rgb += float3(1,.85,.42)*band*_Strength*(.09+.48*col.r);
                #elif defined(_EFFECT_PLAY)
                    // Travel around the gold bevel, leaving the lettering clear.
                    float2 p = abs(uv-.5)*float2(2.93,1);
                    float2 q = p-float2(.99,.047);
                    float rim = 1-smoothstep(.018,.063,abs(length(max(q,0))-.34));
                    float angle = atan2(uv.y-.5,uv.x-.5)*.159155;
                    float distanceToHead = abs(frac(angle+t+.5)-.5);
                    col.rgb += float3(1.45,1.05,.48)*rim*(1-smoothstep(0,.086,distanceToHead))*_Strength;
                #endif
                return col;
            }
            ENDCG
        }
    }
}
