// What turns inside the gate on the menu. Drawn on one flat square, two metres across at size 2.
Shader "RealmRun/Whirl"
{
    Properties { _Color ("Colour", Color) = (1,1,1,1) _Flare ("Flares up", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-1" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Color; float _Flare;
            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };
            v2f vert(float4 p : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(p); o.at = uv * 2 - 1; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            float cloud(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * noise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 3.7; a *= 0.5; } return s; }
            float2 turned(float2 p, float a) { float s = sin(a), c = cos(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }

            float4 frag(v2f i) : SV_Target
            {
                const float Edge = 0.80; float r = length(i.at) / Edge, T = _Time.y; // the rest of the square is for the glow on the stones
                float2 p = turned(i.at, 2.6 / (r + 0.35) + T * 0.35), q = turned(i.at, 3.8 / (r + 0.30) + T * 0.60);
                float slow = cloud(p * 2.6 + 11), quick = cloud(q * 4.4 + slow * 1.4), arms = smoothstep(0.34, 0.72, slow), veins = smoothstep(0.09, 0.0, abs(quick - 0.47)) * smoothstep(0.05, 0.4, r);
                float3 c = _Color.rgb * (0.10 + 0.75 * arms * smoothstep(0.0, 0.75, r)); c += (_Color.rgb * 0.8 + 0.2) * veins * (0.25 + 0.75 * arms) * 0.8;
                c += (_Color.rgb * 0.75 + 0.25) * exp(-abs(1 - r) * 13) * 1.15; c += (_Color.rgb * 0.7 + 0.3) * exp(-r * 6.5) * 0.9; c += (_Color.rgb * 0.6 + 0.4) * _Flare * (0.25 + 0.75 * arms);
                float inside = 1 - smoothstep(0.985, 1.01, r), out_ = saturate((1 / Edge - r) / (1 / Edge - 1)); float3 halo = _Color.rgb * (0.50 + _Flare) * out_ * out_ * exp(-(r - 1) * 5);
                return float4(saturate(c) * inside + halo * (1 - inside), inside);
            }
            ENDCG
        }
    }
}
