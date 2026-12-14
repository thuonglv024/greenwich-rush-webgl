Shader "Greenwich/RunLandscape"
{
    Properties
    {
        _MainTex ("Day", 2D) = "white" {}
        _NightTex ("Night", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _NightTex;
            float4 _Layout, _Motion, _Join;
            float _Sky, _Kind; // RunLandscape.Kind
            struct Varyings { float4 pos : SV_POSITION; float2 pixel : TEXCOORD0; float worldX : TEXCOORD1; };

            Varyings vert(appdata_base input)
            {
                Varyings o;
                float3 world = mul(unity_ObjectToWorld, input.vertex).xyz;
                o.worldX = world.x * 37.5;
                o.pixel = float2(world.x * 37.5 + 480 + _Motion.x, 1 - input.texcoord.y);
                if (_Sky > 0) world.y = (world.y - 2) * 1.08 + 2;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float width = _Layout.x, rows = _Layout.y, spacing = _Layout.z;
                float column = i.pixel.x / width;
                // Wrap an integer tile index before adding the local row offset.
                float tile = floor(column);
                float row = tile - rows * floor(tile / rows + .0001);
                float localY = lerp(_Layout.w / 180.0, 1, i.pixel.y);
                // Protect adjacent road rows when sampling between pixel centres.
                if (rows > 1) localY = clamp(localY, .5 / 180, 1 - .5 / 180);
                float2 uv = float2(frac(column), 1 - (row + localY) / rows);
                // The wall art has three transparent columns along the right edge.
                // Extend the last intact texel without changing its scroll period.
                if (_Join.w > 0) uv.x = min(uv.x, 1 - 3.5 / width);
                if (_Sky > 0)
                {
                    // Keep the crescent below the score even on the 960 x 600 WebGL canvas.
                    uv = float2(saturate(column), saturate(uv.y + .073));
                }
                if (spacing > 0)
                {
                    float lane = i.pixel.x / spacing;
                    float x = frac(lane) * spacing / 137;
                    clip(1 - x);
                    // Right column is the Vietnamese flag. Two flap frames per flag.
                    uv = float2((1 - frac(floor(lane) * .5) * 2 + x) * .5,
                        1 - (_Motion.z + i.pixel.y) * .5);
                }

                // Both PNGs are loaded as display-space data, including pixel-art highlights.
                half4 color = lerp(tex2D(_MainTex, uv), tex2D(_NightTex, uv), _Motion.y);
                // Keep the original grass silhouette. The stone under it must
                // cover the whole screen, including the road/wall overlap.
                bool solidRoad = _Kind == 2 && (_Join.w > 0 || localY >= 46.0 / 180);
                if (solidRoad && (_Join.w > 0 || rows > 2)) color.a = 1;
                if (_Kind == 1) color.a *= _Motion.w;
                if (_Join.y != 0)
                {
                    float dx = i.worldX - _Join.x;
                    if (_Kind == 3)
                    {
                        // Keep each flag intact. Change the spacing only beyond the camera.
                        float flagCentre = dx - frac(i.pixel.x / spacing) * spacing + 68.5;
                        clip(flagCentre * _Join.y - 116);
                    }
                    // The higher tier is always drawn last. Fade only that
                    // surface over the intact lower one, in either direction.
                    else if (!solidRoad || _Join.z > 0)
                    {
                        // The hedges, paving and stonework change at different points.
                        float roadY = _Join.w > 0 ? 1 : localY;
                        float band = 165 * smoothstep(.36,.49,roadY)
                                   + 190 * smoothstep(.57,.77,roadY);
                        float chip = floor((dx + 320) / 42) + floor(roadY * 12) * 7;
                        float stagger = (frac(chip * .618034) - .5) * 85;
                        float edge = (dx - band + stagger) * _Join.y;
                        color.a *= _Join.z > 0 ? smoothstep(-125, 35, edge)
                                               : smoothstep(-135, -35, edge);
                    }
                }
                color.rgb = lerp(color.rgb, half3(1, .545, .337), _Motion.y * (1 - _Motion.y) * .72);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color.rgb = GammaToLinearSpace(color.rgb);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
