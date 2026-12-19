Shader "Greenwich/RunLandscape"
{
    Properties
    {
        _SkyTex ("Day", 2D) = "white" {}
        _NightTex ("Night", 2D) = "white" {}
        _City ("City", 2D) = "black" {}
        _London ("Bridge", 2D) = "black" {}
        _College ("Greenwich", 2D) = "black" {}
        _Bank ("Shore", 2D) = "black" {}
        _Route ("Route", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _SkyTex, _NightTex, _City, _London, _College, _Bank, _Route;
            float4 _Layers, _Motion; // route offset, night blend, wave phase, speed detail
            float _PixelsPerUnit;
            struct Varyings { float4 pos : SV_POSITION; float2 pixel : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float2 span = float2(length(unity_ObjectToWorld._m00_m10_m20),
                                     length(unity_ObjectToWorld._m01_m11_m21));
                o.pixel = float2(792,495) + (v.texcoord.xy-.5)*float2(1,-1)*span*_PixelsPerUnit;
                return o;
            }

            half3 buildings(float2 p, half3 baseColor)
            {
                float4 u = frac((p.x + _Layers) / float4(792,1584,2200,3168));
                float y = (660-p.y)/340;
                half4 city = tex2D(_City,float2(u.x,y));
                half4 london = tex2D(_London,float2(u.y,y));
                half4 college = tex2D(_College,float2(u.z,y));
                half4 bank = tex2D(_Bank,float2(u.w,y));
                half3 color = lerp(baseColor,city.rgb,city.a);
                color = lerp(color,london.rgb,london.a);
                color = lerp(color,college.rgb,college.a);
                color = lerp(color,bank.rgb,bank.a);
                return lerp(color,baseColor,.21*_Motion.w);
            }

            half3 river(float2 p)
            {
                float2 cell = floor(p/float2(4,2))*float2(4,2);
                float v = (cell.y-660)/61;
                float u = (cell.x+_Layers.y)*.00396666;
                float t = _Motion.z;
                float wave = sin(11*u+2*t+cell.y*.52)+.55*sin(29*u-3*t+cell.y*2.5)
                           + .35*cos(4*u+t+cell.y);
                float2 mirror = float2(cell.x+round(wave*(2+5*v))*2,654-max(1,v*149+5*wave));
                half3 reflected = buildings(mirror,half3(.72,.87,.96));
                half3 water = lerp(half3(.40,.62,.76),half3(.30,.53,.67),v);
                half sparkle = smoothstep(1.26,1.85,wave)*.095;
                return water + ((reflected.g-.61)*(.48-.22*v)+sparkle)*(1-.55*_Motion.w);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.pixel;
                half3 color = 0;
                if (p.y < 660)
                {
                    float2 uv = float2(saturate(p.x/1584),1-p.y/660);
                    color = tex2D(_SkyTex,uv).rgb;
                    half3 skyNight = tex2D(_NightTex, float2(uv.x,1-p.y/1440)).rgb;
                    if (p.y >= 320) color = buildings(p,color);
                    color = lerp(color,skyNight,_Motion.y*(1-smoothstep(310,450,p.y)));
                }
                else if (p.y < 721) color = river(p);

                if (p.y >= 540)
                {
                    // Three horizontal sections packed vertically. Clamp to texel centres.
                    float x = (p.x+_Motion.x)/3200;
                    float row = floor(x)-3*floor(floor(x)/3);
                    float y = clamp(p.y-540,.5,449.5);
                    float2 uv = float2(frac(x),1-(row*450+y)/1350);
                    half4 art = tex2D(_Route,uv);
                    half3 soft = .5*(tex2D(_Route,uv+float2(.00065,0)).rgb
                                    +tex2D(_Route,uv-float2(.00065,0)).rgb);
                    art.rgb = lerp(art.rgb,soft,_Motion.w*.6);
                    float routeX = frac(x/3)*9600;
                    float joinDistance = abs(frac(routeX/4800+.5)-.5)*4800;
                    if (p.y >= 721 && p.y < 835)
                    {
                        half fade = 1-smoothstep(130,285,joinDistance);
                        art.rgb = lerp(art.rgb, half3(.64,.56,.47), .35*fade);
                    }
                    // Replace fine print with a solid plaque insert at speed.
                    if (p.y >= 907 && p.y < 923)
                    {
                        float4 dx = abs(routeX-float4(950,3480,5950,8310));
                        if (min(min(dx.x,dx.y),min(dx.z,dx.w)) < 99)
                            art.rgb = lerp(art.rgb,half3(.15,.22,.32),saturate(_Motion.w*2));
                    }
                    color = lerp(color,art.rgb,art.a);
                }
                float night = _Motion.y*smoothstep(310,450,p.y);
                color = lerp(color,color*half3(.36,.41,.60)+half3(.035,.035,.06),night);
                color = lerp(color,half3(1,.545,.337),_Motion.y*(1-_Motion.y)*.72);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return half4(color,1);
            }
            ENDCG
        }
    }
}
