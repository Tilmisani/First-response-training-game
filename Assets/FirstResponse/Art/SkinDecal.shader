// Wound and skin-condition decal laid over the casualty's skin: colour with coverage alpha,
// a normal map for relief and a smoothness map so moist tissue glistens. _Wet adds a film of
// water (cooling); everything fades with the decal's alpha so the skin around it is untouched.
Shader "FirstResponse/Skin Decal"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Colour (A = coverage)", 2D) = "white" {}
        _BumpMap ("Normal map", 2D) = "bump" {}
        _GlossMap ("Smoothness (R)", 2D) = "black" {}
        _Wet ("Water film", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
        Offset -1, -1
        ZWrite Off
        CGPROGRAM
        #pragma surface Surf Standard decal:blend
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _GlossMap;
        fixed4 _Color;
        half _Wet;
        struct Input { float2 uv_MainTex; };
        void Surf(Input input, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, input.uv_MainTex) * _Color;
            o.Albedo = c.rgb * (1 - _Wet * .12);
            o.Normal = UnpackNormal(tex2D(_BumpMap, input.uv_MainTex));
            o.Smoothness = saturate(tex2D(_GlossMap, input.uv_MainTex).r + _Wet * .85);
            o.Metallic = 0;
            o.Alpha = saturate(c.a + _Wet * .35 * step(.01, c.a));
        }
        ENDCG
    }
    Fallback Off
}
