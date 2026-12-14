Shader "Greenwich/StressVision"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI", 2D) = "white" {}
        [HideInInspector] _Focus ("Focus", Vector) = (.5,.5,1,0)
        [HideInInspector] _Shade ("Shade", Float) = 1
        [HideInInspector] _Radius ("Radius", Float) = 570
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Focus; // viewport center, aspect, opacity
            float _Radius, _Shade;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // The 7-pixel grid moves with the center, so the circle never
                // jumps by a whole tile. Coordinates use the 600px reference height.
                float2 delta = (i.uv - _Focus.xy) * 600;
                delta.x *= _Focus.z;
                float d = length(floor(delta / 7 + .5)) * (7.0 / _Radius);
                float opacity = d < .29 ? 0 : d < .44 ? 23 : d < .55 ? 54 :
                    d < .65 ? 87 : d < .74 ? 124 : d < .83 ? 161 :
                    d < .93 ? 192 : d < 1.05 ? 218 : d < 1.19 ? 237 : 249;
                float alpha = opacity / 255 * _Focus.w * _Shade;
                half3 tint = (d < .93 ? half3(9,13,34) : half3(3,5,14)) / 255;
                #ifndef UNITY_COLORSPACE_GAMMA
                    tint = GammaToLinearSpace(tint);
                    alpha = 1 - pow(saturate(1 - alpha), 2.2);
                #endif
                return half4(tint, alpha);
            }
            ENDCG
        }
    }
}
