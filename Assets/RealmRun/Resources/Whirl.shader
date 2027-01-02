// What turns inside the gate on the menu, with the letter of its rank burning in it. Drawn on one flat square, two metres across at size 2.
Shader "RealmRun/Whirl"
{
    Properties { _Color ("Colour", Color) = (1,1,1,1) _Flare ("Flares up", Float) = 0 _MainTex ("Letters: how far inside their edge", 2D) = "black" {} _Rank ("Which letter", Float) = 0 _Shut ("Closed", Float) = 0 _Blank ("Without its letter", Float) = 0 }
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
            sampler2D _MainTex; float4 _Color; float _Flare, _Rank, _Shut, _Blank;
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
                // The letter: the whirl goes dark around it, it glows at the edge, and it comes apart in the current while the gate flares up
                float2 l = i.at / Edge + (float2(slow, quick) - 0.5) * (0.012 + _Flare * 0.5), cell = l / 1.30 + 0.5; float2 off = abs(cell - 0.5); float there = step(max(off.x, off.y), 0.49);
                float2 on = float2((clamp(cell.x, 0.02, 0.98) + _Rank) / 7, cell.y); float d = lerp(-1, tex2D(_MainTex, on).a * 2 - 1, there), px = max(fwidth(d), 0.02) * (1 - step(0.5, fwidth(d))) + 0.02;
                float body = smoothstep(-px, px, d), near = saturate(1 + d), show = saturate(1 - _Flare * 1.2) * (1 - _Blank);
                c *= 1 - 0.85 * near * show; c += _Color.rgb * near * near * near * 0.45 * show;
                const float2 Step = float2(0.012 / 7, 0.012); float2 lean = float2(tex2D(_MainTex, on + Step * float2(1, 0)).a - tex2D(_MainTex, on - Step * float2(1, 0)).a, tex2D(_MainTex, on + Step * float2(0, 1)).a - tex2D(_MainTex, on - Step * float2(0, 1)).a); float tilt = dot(lean / max(length(lean), 1e-4), normalize(float2(-0.5, 0.86))), cut = 1 - smoothstep(0.10, 0.34, d); // its edges are cut on a slant and catch the light from above
                float3 hot = lerp(_Color.rgb * 0.85, 1, 0.30 + 0.45 * saturate(cell.y * 1.6 - 0.3)); hot = lerp(hot, tilt < 0 ? 1 : _Color.rgb * 0.55, cut * abs(tilt) * 0.85) + _Color.rgb * exp(-abs(d) * 14) * 0.35;
                hot = lerp(hot, _Color.rgb * (0.7 + 0.9 * cut), _Shut); c = lerp(c, hot, body * show);
                float inside = 1 - smoothstep(0.985, 1.01, r), out_ = saturate((1 / Edge - r) / (1 / Edge - 1)); float3 halo = _Color.rgb * (0.50 + _Flare) * out_ * out_ * exp(-(r - 1) * 5);
                return float4(saturate(c) * inside + halo * (1 - inside), inside);
            }
            ENDCG
        }
    }
}
