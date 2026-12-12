// Running water for line-renderer streams (tap and jug). The ribbon is shaded as a cylinder:
// clear in the middle and brighter at the rim (fresnel), refracting what is behind it, with fast
// streaks and a glinting highlight that travel down the stream.
Shader "FirstResponse/Water Stream"
{
    Properties
    {
        _Color ("Tint", Color) = (.80,.93,1,1)
        _Speed ("Flow speed", Float) = 3.5
        _Refraction ("Refraction", Float) = .025
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_WaterBehind" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _WaterBehind;
            fixed4 _Color;
            float _Speed, _Refraction;
            struct In { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Out { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float4 grab : TEXCOORD1; fixed4 color : COLOR; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            Out Vert(In input)
            {
                Out o;
                o.position = UnityObjectToClipPos(input.position);
                o.grab = ComputeGrabScreenPos(o.position);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }
            fixed4 Frag(Out input) : SV_Target
            {
                float across = input.uv.y * 2 - 1;               // -1..1 across the ribbon
                float rim = pow(abs(across), 3);
                float t = _Time.y * _Speed;
                float flow = Noise(float2(input.uv.x * 26 - t * 9, input.uv.y * 5));
                float streak = smoothstep(.55, .95, Noise(float2(input.uv.x * 60 - t * 16, input.uv.y * 9)));
                // Bend the background through the "cylinder" so the stream refracts.
                float2 offset = float2(across * (1 - rim) * _Refraction + (flow - .5) * _Refraction * .6, 0);
                float4 grab = input.grab;
                grab.xy += offset * grab.w;
                fixed3 behind = tex2Dproj(_WaterBehind, UNITY_PROJ_COORD(grab)).rgb;
                fixed3 colour = behind * _Color.rgb * 1.04;
                float glint = smoothstep(.10, .0, abs(across + .35)) * (.45 + .55 * flow);
                colour += (rim * .35 + streak * .30 + glint * .55) * fixed3(.92, .97, 1);
                float edge = 1 - smoothstep(.82, 1, abs(across));
                return fixed4(colour, edge * _Color.a * input.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
