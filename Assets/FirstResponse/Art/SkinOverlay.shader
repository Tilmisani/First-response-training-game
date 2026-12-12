// Skin-conforming overlay: a shell made from the casualty's own skin triangles, offset a few
// millimetres along their normals and skinned to the same bones (GameBuilder.SkinPatch). Colour
// with coverage alpha, relief, moist smoothness and an optional height map for visible depth.
// Vertex colour alpha shapes the coverage (patchy hives, soft region edges); _Amount fades the
// whole overlay (hives and flushing settle after adrenaline); _Clip keeps a single decal inside
// its 0..1 rectangle; _Flow slides a wet sheen along the texture V axis (running blood).
Shader "FirstResponse/Skin Overlay"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour (A = coverage)", 2D) = "white" {}
        _BumpMap ("Normal map", 2D) = "bump" {}
        _GlossMap ("Smoothness (R)", 2D) = "black" {}
        _HeightMap ("Height (R)", 2D) = "gray" {}
        _Parallax ("Depth", Range(0, .08)) = 0
        _Wet ("Water film", Range(0,1)) = 0
        _Amount ("Overall coverage", Range(0,1)) = 1
        _Clip ("Clip to the decal rectangle", Float) = 0
        _Flow ("Flow speed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
        Offset -1, -1
        ZWrite Off
        CGPROGRAM
        #pragma surface Surf Standard decal:blend
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _GlossMap, _HeightMap;
        fixed4 _Color;
        half _Wet, _Amount, _Clip, _Parallax, _Flow;
        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float4 color : COLOR;
        };
        void Surf(Input input, inout SurfaceOutputStandard o)
        {
            float2 uv = input.uv_MainTex;
            if (_Parallax > 0)
            {
                half h = tex2D(_HeightMap, uv).r;
                uv += ParallaxOffset(h, _Parallax, input.viewDir);
            }
            fixed4 c = tex2D(_MainTex, uv) * _Color;
            half inside = _Clip > .5 ? step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1) : 1;
            half sheen = 0;
            if (_Flow != 0)
            {
                // Bands of fresh blood running down the trails (texture V) catch the light as they move.
                half wave = frac(uv.y * 4 - _Time.y * _Flow);
                sheen = smoothstep(0, .25, wave) * (1 - smoothstep(.25, .6, wave));
            }
            o.Albedo = c.rgb * input.color.rgb * (1 - _Wet * .12) * (1 + sheen * .25);
            o.Normal = UnpackNormal(tex2D(_BumpMap, uv));
            o.Smoothness = saturate(tex2D(_GlossMap, uv).r + _Wet * .85 + sheen * .3);
            o.Metallic = 0;
            half alpha = saturate(c.a + _Wet * .35 * step(.01, c.a));
            o.Alpha = alpha * inside * input.color.a * _Amount;
        }
        ENDCG
    }
    Fallback Off
}
