Shader "Mallow/SkillRadiance"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [Normal] _Stone ("Stone normal", 2D) = "bump" {}
        [PerRendererData] _Detail ("Style, value, start, level", Vector) = (0,0,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        _Gain ("HDR", Range(0,6)) = 1.5
        [Enum(Art,0,Halo,1,Ion,2,StormShade,3,Mote,4,Fracture,5)] _Mode ("Layer", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha [_Dst]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnitySprites.cginc"
            float _Mode, _Gain;
            float4 _SkillHero, _Detail;
            float _SkillDimming;
            sampler2D _Stone;
            struct SkillVertex
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 world : TEXCOORD1;
            };
            SkillVertex vert(appdata_t input)
            {
                SkillVertex output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color * _Color;
                output.texcoord = input.texcoord;
                output.world = mul(unity_ObjectToWorld, input.vertex).xy;
                return output;
            }
            half4 frag(SkillVertex i) : SV_Target
            {
                // 전장 음영은 텍스처나 플레이어 주변 효과 마스크 없이 화면에 고르게 적용한다.
                if (_Mode == 3) return i.color;

                float2 uv = i.texcoord;
                float kind = _Detail.x;
                // 낙뢰와 전도 범위는 원 안을 옅게 채우고 가장자리만 선명하게 남긴다.
                if (kind == 10)
                {
                    float radius = length(uv * 2 - 1);
                    float aa = clamp(fwidth(radius), .004, .04);
                    float edge = smoothstep(.935 - aa, .935 + aa, radius);
                    float coverage = 1 - smoothstep(1 - aa, 1, radius);
                    return half4(i.color.rgb, i.color.a * coverage * lerp(.23, .95, edge));
                }
                float age = max(0,_Time.y-_Detail.z);
                float clock = _Time.y * 6;
                if (kind == 2)
                {
                    // Keep bolt endpoints anchored while varying the interior.
                    float f = uv.y * 13;
                    float2 k = floor(f) + float2(0,1);
                    float2 noise = frac(sin(k * 53.7 + _Detail.y) * 319.31) - .5;
                    // The source line is offset by 25 px at the top and 10.52 px at the fork.
                    float mid = saturate(1-abs(uv.y-.5)*8);
                    uv.x += .13 * uv.y + .0548*mid
                        + lerp(noise.x,noise.y,frac(f)) * .21 * sin(3.14159*uv.y)*(1-mid);
                }
                if (kind == 4)
                {
                    float2 offset = uv-.5;
                    float curve = saturate(1-5*dot(offset,offset));
                    uv = offset*(1 + float2(.046,-.046)*sin(clock*1.5) - .19*curve)+.5;
                }
                if (kind == 5)
                    uv.x += .048 * sin(clock*1.6+uv.y*8);
                if (kind == 7)
                {
                    float2 q = uv-.5;
                    float s = sin(clock), co = cos(clock);
                    uv = .5 + float2(co*q.x-s*q.y,s*q.x+co*q.y);
                }
                if (kind == 3 || kind == 4 || kind == 5 || kind == 7)
                    uv = (floor(uv*40)+.5)/40;
                float2 p = uv * 2 - 1;
                float r = length(p);
                float4 c = tex2D(_MainTex, uv);
                if (_Mode < .5)
                {
                    if (kind == 1)
                    {
                        float arc = degrees(atan2(p.y,p.x)) / max(1,_Detail.y) + .5;
                        float front = age * 9;
                        c.a *= 1-smoothstep(front,front+.08,arc);
                        c.rgb += float3(1,.7,.24)*saturate(1-abs(arc-front)*9);
                    }
                    if (kind == 3)
                    {
                        float3 n = UnpackNormal(tex2D(_Stone,uv));
                        float lighting = dot(normalize(float3(p*.87,1)+n*.72),float3(-.52,.64,.58));
                        c.rgb *= .54+floor(saturate(lighting)*5)*.19;
                        c.rgb += float3(.88,.42,.06)*smoothstep(.52,.86,length(n.xy));
                    }
                    if (kind == 4)
                    {
                        float rim = smoothstep(.68,.89,r);
                        c.rgb += (.5+.5*cos(float3(0,2,4)+clock+p.x*4+p.y*3))*rim;
                        c.rgb += .19*pow(saturate(1-length(p-float2(-.28,.34))),6);
                    }
                    if (kind == 9)
                        c.rgb = dot(c.rgb,float3(.3,.55,.15)).xxx;
                    if (kind >= 3 && kind <= 7 && c.a > .1)
                    {
                        float edge = min(tex2D(_MainTex,uv+float2(.025,0)).a,tex2D(_MainTex,uv-float2(0,.025)).a);
                        c.rgb *= lerp(.55,1,step(.08,edge));
                        c.rgb += step(4.5,_Detail.w)*.18*(1-step(.1,edge));
                    }
                    c.rgb *= 1 + _Gain * smoothstep(.36,1,max(c.r,max(c.g,c.b)));
                    // 줄기마다 전달된 배율을 사용해 공유 재질의 다른 스킬은 그대로 둔다.
                    if (kind == 2) c.rgb *= _Detail.w;
                }
                else if (_Mode < 1.5)
                    c = half4(_Gain.xxx, pow(saturate(1-r),2.5));
                else if (_Mode < 2.5)
                    c = half4(_Gain.xxx,saturate((c.b-c.r)*3.5)*(1-smoothstep(.48,1,r)));
                else if (_Mode < 4.5)
                    c = half4(_Gain.xxx,saturate((1-abs(p.x)-abs(p.y))*3));
                else
                {
                    float a = atan2(p.y,p.x);
                    float seam = abs(sin(a*(kind==6 ? _Detail.y : 3)+sin(r*17)*.26+sin(r*8)*.4));
                    if (kind==6 && _Detail.y==0) seam=1;
                    float hex = cos(fmod(a+6.283,1.0472)-.5236)*r;
                    float edge = 1-smoothstep(.006,.035,abs(hex-.82));
                    float width = kind == 6 ? .06 * max(2, _Detail.y) : .09;
                    float cracks = (1-smoothstep(.035,width,seam))*smoothstep(.30,.59,r)*step(hex,.82);
                    c = half4(_Gain.xxx,max(edge,cracks));
                }
                // Keep the hero visible during overlapping flashes.
                float d = distance(i.world, _SkillHero.xy);
                if (_Mode != 3)
                    c.rgb = c.rgb - max(c.rgb-.68,0)*_SkillDimming;
                if (_Mode == 1 || _Mode == 2 || _Mode == 4)
                    c.a *= 1 - .85 * _SkillDimming;
                float mask = kind == 6 ? smoothstep(.31,.55,d) : smoothstep(.42,.82,d);
                c.a *= 1 - saturate(_SkillHero.w * 1.18) * (1 - mask);
                return c * i.color;
            }
            ENDCG
        }
    }
}
