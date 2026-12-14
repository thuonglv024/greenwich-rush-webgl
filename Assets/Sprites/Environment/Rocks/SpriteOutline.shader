Shader "Custom/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SparkleSheet ("Sparkle frames (4x4)", 2D) = "black" {}
        [Enum(Standard,0,Heart,1,Stress,2)] _PulseStyle ("Pulse style", Float) = 0
        _Badge ("Sparkle scale", Float) = 0
        [HDR] _OutlineColor ("Outline Color", Color) = (1,1,1,1)
        _OutlineSize ("Outline Size", Range(0, 10)) = 1
    }

    SubShader
    {
        Tags
        { 
            "Queue"="Transparent" 
            "IgnoreProjector"="True" 
            "RenderType"="Transparent" 
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
            "DisableBatching"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            fixed4 _Color;
            fixed4 _OutlineColor;
            float _OutlineSize;
            sampler2D _MainTex, _SparkleSheet;
            float _Badge, _PulseStyle;
            float4 _MainTex_TexelSize;

            v2f vert(appdata_t IN)
            {
                // These sprites have centered pivots and standalone full-rect textures.
                float pad = _OutlineSize == 0 && _Badge == 0 ? 1 : max(1.14, _Badge * 1.64);
                IN.vertex.xy *= pad;
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = (IN.texcoord - 0.5) * pad + 0.5;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            float2 stableUV(float2 uv, float2 footprint)
            {
                float2 p = uv * _MainTex_TexelSize.zw;
                float2 anchor = floor(p + .5);
                return (anchor + clamp((p - anchor) / min(1, footprint), -.5, .5)) * _MainTex_TexelSize.xy;
            }

            fixed4 sampleSprite(float2 uv)
            {
                float2 d = abs(uv - 0.5);
                return tex2D(_MainTex, saturate(uv)) * step(max(d.x, d.y), 0.5);
            }

            float contour(float2 uv, float2 r)
            {
                float h = max(sampleSprite(uv + float2(r.x, 0)).a, sampleSprite(uv - float2(r.x, 0)).a);
                float v = max(sampleSprite(uv + float2(0, r.y)).a, sampleSprite(uv - float2(0, r.y)).a);
                return max(h, v);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                // Preserve subpixel motion. Sharpen texel interiors only when enlarged.
                float2 footprint = max(fwidth(uv) * _MainTex_TexelSize.zw, .001);
                if (_Badge == 0 && _OutlineSize == 0)
                {
                    fixed4 art = sampleSprite(stableUV(uv, footprint)) * IN.color;
                    art.rgb *= art.a;
                    return art;
                }
                float2 fxUV = uv;
                float cycle = frac(_Time.y * 0.91 + _Badge + _OutlineColor.r * 0.19);
                float pulse = 0.5 - 0.5 * cos(6.2831853 * cycle);
                if (_PulseStyle == 1)
                {
                    // Two unequal beats with a longer rest. Only the artwork scales.
                    cycle = frac(_Time.y * 0.84);
                    float first = 1 - smoothstep(0, 0.18, abs(cycle - 0.20));
                    float second = 1 - smoothstep(0, 0.16, abs(cycle - 0.51));
                    pulse = first + 0.78 * second;
                    uv = (uv - 0.5) / (1 + 0.135 * pulse) + 0.5;
                }
                else if (_PulseStyle == 2)
                {
                    cycle = frac(_Time.y * 1.07 + 0.16);
                    float angle = cycle * 6.2831853;
                    pulse = 0.5 + 0.33 * sin(angle * 2) + 0.17 * sin(angle * 3 + 0.6);
                }
                // Preserve the heart's animated UVs and smooth contour derivatives.
                fixed4 c = sampleSprite(stableUV(uv, footprint)) * IN.color;
                c.rgb *= c.a;
                fixed4 back;
                if (_Badge > 0)
                {
                    float2 p = (fxUV - 0.5) * (2.0 / _Badge);
                    float flash = pulse * pulse * pulse;
                    fixed3 tint = _OutlineColor.rgb;
                    float2 r = _Badge * (0.017 + 0.049 * pulse);
                    float inner = contour(uv, r * 0.54);
                    float outer = max(contour(uv, r), inner);
                    fixed3 edge = lerp(tint, fixed3(1,1,0.95), inner * flash);
                    back = fixed4(edge, 1) * outer * (0.24 + 0.76 * pulse);

                    // Blend adjoining atlas frames so sparks grow and recede independently.
                    float frame = cycle * 16.0;
                    float f0 = floor(frame);
                    float f1 = fmod(f0 + 1, 16.0);
                    float2 cell0 = float2(fmod(f0, 4.0), 3.0 - floor(f0 / 4.0));
                    float2 cell1 = float2(fmod(f1, 4.0), 3.0 - floor(f1 / 4.0));
                    float2 localUV = clamp(p / 3.0 + 0.5, 0.011, 0.989);
                    fixed4 spark = lerp(tex2D(_SparkleSheet, (cell0 + localUV) * 0.25),
                                        tex2D(_SparkleSheet, (cell1 + localUV) * 0.25),
                                        smoothstep(0, 1, frac(frame)));
                    float sparkle = spark.a * (_PulseStyle > 0 ? 0.76 + 0.24 * pulse : 0.42 + 0.58 * pulse);
                    fixed3 sparkColor = _PulseStyle > 0 ? spark.rgb : lerp(tint, 1, spark.b * spark.g);
                    fixed4 result = c + (1 - c.a) * back * IN.color.a;
                    return lerp(result, fixed4(sparkColor, 1), sparkle * IN.color.a);
                }
                else
                {
                    // Dark outer keyline stays visible on sky, warm inner rim on buildings.
                    float2 r = fwidth(uv) * _OutlineSize * clamp(_ScreenParams.y / 900.0, 0.72, 2.0);
                    float inner = contour(uv, r * 0.55);
                    float outer = max(inner, contour(uv, r));
                    back = fixed4(lerp(fixed3(0.15, 0.055, 0.15), _OutlineColor.rgb, inner), 1) * outer;
                }
                return c + (1 - c.a) * back * IN.color.a;
            }
            ENDCG
        }
    }
}
