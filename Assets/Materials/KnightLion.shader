Shader "Greenwich/Lion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Animation", 2D) = "white" {}
        _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor",Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip",Vector)=(1,1,1,1)
        _Suit ("Knight animation", 2D) = "black" {}
        _Amount ("Equip", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            sampler2D _Suit;
            float4 _Suit_TexelSize, _MainTex_TexelSize, _Pose, _Cell;
            float _Amount, _Removing;

            half4 frag(v2f input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 c = half4(0,0,0,0);
                if (_Amount > 0)
                {
                    float2 p = float2(uv.x, 1 - uv.y) * _MainTex_TexelSize.zw;
                    float2 artPixel = (p - _Pose.xy) / _Pose.z;
                    float2 sampleUV = (_Cell.xy + artPixel) * _Suit_TexelSize.xy;
                    sampleUV.y = 1 - sampleUV.y;
                    half4 suit = tex2D(_Suit, sampleUV);
                    if (_Pose.w > 0)
                    {
                        // Transparent margin between the six drawings is never part of a pose.
                        suit.a = step(.48, suit.a) * step(0, min(artPixel.x,artPixel.y))
                            * step(max(artPixel.x / _Cell.z,artPixel.y / _Cell.w), 1);
                    }
                    if (_Amount >= 1) c = suit;
                    else
                    {
                        // Switch the entire drawing at the flash, never composite body parts.
                        if (_Amount >= .5) c = suit;
                        else c = SampleSpriteTexture(uv);
                        half3 spark = _Removing > 0 ? half3(1,.76,.26) : half3(.23,.9,1);
                        float light = 1 - smoothstep(.01,.115,abs(_Amount-.5));
                        float sheen = step(.41, p.y / _MainTex_TexelSize.w);
                        c.rgb = lerp(c.rgb,lerp(spark,half3(1,1,1),.65),light*(.22+.4*sheen));
                        float2 px = floor(p / 3);
                        // Discrete metal chips travel inward, then scatter on removal.
                        if (_Pose.w == 0)
                        {
                            float row = floor(px.y / 6);
                            float side = fmod(row,2) < 1 ? -1 : 1;
                            float t = (_Amount - (.47 + frac(row*.62)*.23)) * 2.5;
                            float2 center = floor(float2(42 + side*(20 - 18*t), row*6+2+t*4));
                            float2 d = abs(px-center);
                            if (abs(t)<.91 && d.x+d.y<=2 && row>0 && row<13 && c.a<.3)
                                c = half4(d.x+d.y<1 ? half3(1,1,1) : spark,1);
                            float2 star = abs(px - float2(68,49));
                            float radius = floor(10*saturate(1-abs(_Amount-.59)*6));
                            if (star.x+star.y < radius && min(star.x,star.y)<1.5)
                                c = half4(min(star.x,star.y)<.5 ? half3(1,1,1) : spark,1);
                        }
                    }
                }
                else c = SampleSpriteTexture(uv);
                c *= input.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
