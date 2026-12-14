Shader "Greenwich/Natural Depth"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            half4 _Grade;
            half2 _Focus;
            struct Vertex
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half y : TEXCOORD1;
                fixed4 color : COLOR;
            };
            Vertex vert(appdata_t v)
            {
                Vertex o;
                float4 pos = UnityFlipSprite(v.vertex, _Flip);
                o.position = UnityObjectToClipPos(pos);
                o.y = mul(unity_ObjectToWorld, pos).y;
                o.uv = v.texcoord;
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            fixed4 frag(Vertex i) : SV_Target
            {
                half4 c = SampleSpriteTexture(i.uv) * i.color;
                // Adjust display-space midtones gently without lifting shadows to white.
                half3 rgb = c.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = sqrt(max(rgb, 0.0h));
                #endif
                half lane = smoothstep(-1.2h, 0.4h, i.y) * (1 - smoothstep(3.2h, 5.8h, i.y));
                half depth = _Grade.w * lane;
                half motion = _Focus.x * (0.2h * _Grade.w + 0.8h * depth);
                half sat = _Grade.x - depth * 0.06h - motion * 0.17h;
                half contrast = _Grade.y - depth * 0.08h - motion * 0.16h;
                half value = dot(rgb, half3(0.25h,0.65h,0.10h));
                half3 graded = lerp(value.xxx, rgb, sat);
                graded = lerp(half3(0.42h,0.49h,0.58h), graded, contrast);
                graded *= lerp(half3(1,1,1), half3(0.89h,0.96h,1.04h), _Grade.z);
                graded *= 1 - depth * 0.03h - motion * 0.055h;
                rgb = lerp(rgb, graded, _Focus.y);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb *= rgb;
                #endif
                return half4(rgb * c.a, c.a);
            }
            ENDCG
        }
    }
}
