// Everything made of light, drawn on one flat square each: sword arcs, waves, rings, sparks, dust and gates. _Kind picks which.
Shader "RealmRun/Light"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Night.cginc"
            float _Kind; float4 _FogRange, _FogColor;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _More) // glow, width, height in metres
            UNITY_INSTANCING_BUFFER_END(Props)
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float depth : TEXCOORD1; float3 world : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            v2f vert(appdata v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); float4 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)); o.pos = mul(UNITY_MATRIX_VP, w); o.uv = v.uv * 2 - 1; o.world = w.xyz; o.depth = -mul(UNITY_MATRIX_V, w).z; return o; }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            float cloud(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * noise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 3.7; a *= 0.5; } return s; } // turned at every size, so no squares show
            float line_(float d, float w) { return smoothstep(w, w * 0.45, abs(d)); }
            float ring(float r, float at, float w) { return saturate(1 - abs(r - at) / w); }
            float edge(float d, float soft) { return saturate(d / soft); }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint), more = UNITY_ACCESS_INSTANCED_PROP(Props, _More);
                float g = more.x; float2 p = i.uv, m = p * more.yz * 0.5; float r = length(p), a = atan2(p.x, p.y), T = _Time.y; float body = 0, core = 0, solid = 0; // solid hides what is behind it, the rest only adds light
                if (_Kind < 0.5) // Slash: an arc that sweeps round and fades behind the blade
                {
                    float along = -1.9 + g * 3.8 - a, tail = along >= -0.05 ? saturate(1 - along / (1.2 + g * 1.4)) : 0;
                    float thick = 0.10 + 0.24 * tail; float band = saturate(1 - abs(r - 0.86 + thick * 0.5) / thick); float out_ = 1 - smoothstep(0.86, 0.90, r); float streak = 0.75 + 0.25 * noise(float2(r * 26, a * 2));
                    body = band * tail * out_ * streak * 1.2 * (1 - g * g * 0.6); core = pow(tail, 2) * smoothstep(0.76, 0.85, r) * out_ * (1 - g * g * 0.6); solid = 0.45 * body;
                }
                else if (_Kind < 1.5) // Wave: a blade of light across the hall
                {
                    float flick = noise(float2(m.x * 2.2 - T * 3, T * 9)) * 0.5 + noise(float2(m.x * 6 + T * 5, T * 14)) * 0.3; float y = abs(p.y), ends = edge(1 - abs(p.x), 0.06);
                    core = smoothstep(0.22, 0.08, y) * ends; body = pow(saturate(1 - y / (0.45 + 0.5 * flick)), 1.4) * ends; solid = saturate(core + body * 0.75); body *= g; core *= g;
                }
                else if (_Kind < 2.5) // Glint: a four-pointed star
                {
                    float s = saturate(1 - abs(p.x) * 14 * (abs(p.y) + 0.10)) * saturate(1 - abs(p.y)) + saturate(1 - abs(p.y) * 14 * (abs(p.x) + 0.10)) * saturate(1 - abs(p.x)); core = saturate(s); body = pow(saturate(1 - r * 1.6), 3); solid = core;
                }
                else if (_Kind < 3.5) // Burst: where two blades meet
                {
                    float rays = pow(noise(float2(a * 5.1 + 7, 1)), 2) * 1.5 + pow(abs(sin(a * 6.5 + 1)), 18); float grow = 0.25 + g * 0.75, fade = 1 - g * g; core = saturate((1 - r / (0.18 + 0.22 * g)) * 2) * fade; body = saturate(rays * (1 - r / grow)) * fade * 1.6 + ring(r, grow * 0.8, 0.07) * fade; solid = core;
                }
                else if (_Kind < 4.5) // Ring: g is how thick
                {
                    float w = max(g, 0.02) * 0.83; core = ring(r, 0.833, w * 0.9); core = smoothstep(0, 0.45, core); body = ring(r, 0.833, w * 2.6) * 0.45; float there = saturate(g / 0.02); core *= there; body *= there; solid = core; // thinner than that, it fades
                }
                else if (_Kind < 5.5) // Reticle: who you would hit
                {
                    float seg = smoothstep(0.1, 0.25, abs(frac((a + T * 0.8) / 6.28318 * 4) - 0.5)); core = ring(r, 0.80, 0.07) * seg; body = ring(r, 0.80, 0.18) * 0.4 + ring(r, 0.62, 0.03) * 0.7; solid = core * 0.6;
                }
                else if (_Kind < 6.5) // Sigil: a circle of old signs where a fight is held
                {
                    float turn = a + T * 0.12, back = a - T * 0.08; float two = abs(frac(turn / 6.28318 * 6) - 0.5), cell = back / 6.28318 * 36, pick = hash(float2(fmod(floor(cell) + 360, 36), 3)); float2 s = float2((frac(cell) - 0.5) * 2, (r - 0.75) / 0.05);
                    float signs = pick < 0.25 ? max(line_(s.x, 0.14), line_(s.y - 0.4 + abs(s.x), 0.2)) : pick < 0.5 ? max(line_(length(s) - 0.55, 0.16), line_(s.x, 0.12) * step(0, s.y)) : pick < 0.75 ? max(line_(s.x - s.y * 0.6, 0.16), line_(s.x + s.y * 0.6, 0.16)) : max(line_(abs(s.x) - 0.35, 0.14), line_(s.y, 0.16) * step(abs(s.x), 0.4)); signs *= step(abs(s.x), 0.8) * step(abs(s.y), 1);
                    float2 q = float2(sin(turn), cos(turn)) * r; float tri = 1e3; for (int k = 0; k < 6; k++) { float b = k * 1.0472; float2 n = float2(sin(b), cos(b)); tri = min(tri, abs(dot(q, n) - 0.33) + step(0.66, r) * 9); }
                    body = ring(r, 0.93, 0.02) + ring(r, 0.84, 0.012) + ring(r, 0.66, 0.012) + signs * 0.9 + saturate(1 - tri / 0.012) * 0.7 + 0.10 * (1 - smoothstep(0.2, 0.95, r)); body *= 0.62 * g * step(r, 0.97);
                }
                else if (_Kind < 7.5) // Strip: on the floor from whoever cuts in to you, arrows running towards you
                {
                    float ends = edge(1 - abs(p.x), 0.05) * edge(1 - abs(p.y), 0.05); float arrows = smoothstep(0.42, 0.5, abs(frac(m.y * 0.9 + abs(m.x) * 0.9 + T * 1.6) - 0.5) + 0.12); float side = smoothstep(more.y * 0.5 - 0.10, more.y * 0.5 - 0.05, abs(m.x));
                    solid = (0.42 + 0.30 * arrows + 0.45 * side) * ends * g; body = solid; core = side * ends * g * 0.35; if (_Night > 0) { solid = (0.50 + 0.10 * arrows + 0.35 * side) * ends * g; body = solid; core = (side * 0.45 + arrows * 0.22) * ends * g; }
                }
                else if (_Kind < 8.5) // Alert: somebody is cutting in
                {
                    float d = abs(p.x) + abs(p.y); float dia = 1 - smoothstep(0.90, 0.94, d); float mark = step(abs(p.x), 0.10 + p.y * 0.05) * step(-0.12, p.y) * step(p.y, 0.55) + step(length(p - float2(0, -0.34)), 0.11);
                    solid = dia; float rim = smoothstep(0.74, 0.78, d) * dia; tint.rgb = lerp(float3(0.13, 0.09, 0.24), 1, saturate(mark + rim)); body = dia;
                }
                else if (_Kind < 9.5) // Bar: g is how full
                {
                    float2 h = more.yz * 0.5; float slant = m.y * 0.5; float x = m.x - slant; float inside = step(abs(x), h.x - h.y * 0.6); solid = inside * 0.85; float full = step(x, -h.x + h.y + (h.x - h.y) * 2 * g) * step(abs(x), h.x - h.y) * step(abs(m.y), h.y * 0.68);
                    tint.rgb = lerp(float3(0.07, 0.06, 0.12), tint.rgb * (0.85 + 0.35 * step(0, m.y)), full); body = solid;
                }
                else if (_Kind < 10.5) // Puff
                {
                    float n = noise(p * 3 + tint.rg * 9) * 0.5; body = saturate(1 - r - n * 0.4); body = body * body * (3 - 2 * body) * g; solid = body;
                }
                else if (_Kind > 20.5) // Jet: fire that stands on a row of grates, one to a metre, and reaches a quarter of a metre past both its ends. g is how high it burns
                {
                    float up = p.y * 0.5 + 0.5, y = up / max(g, 0.02), wide = more.y - 0.5, cells = max(1, round(wide)), cell = (m.x / wide + 0.5) * cells, off = abs(frac(cell) - 0.5) * 2, seed = floor(cell) + floor(i.world.z * 3); float rise = T * (3.4 + hash(float2(seed, 2)));
                    float n = cloud(float2(i.world.x * 1.5 + seed * 0.37, m.y * 0.85 - rise)), fine = noise(float2(i.world.x * 5.5, m.y * 2.4 - rise * 2.1)); float mouth = lerp(0.42, 1.25, saturate(y * 2.2)), tip = 0.62 + 0.38 * noise(float2(seed * 3.1, T * 7));
                    float heat = saturate(1 - off / mouth * 0.75) * 1.25 + 0.25 - y / tip * 0.95 - (n - 0.38) * 2.1 * (0.25 + y) - fine * 0.35 * y; heat = saturate(heat) * edge(1 - abs(p.x), 0.05 + 0.10 * n) * step(y, 1.1) * saturate(g * 12);
                    body = smoothstep(0.02, 0.45, heat); core = pow(smoothstep(0.35, 1.0, heat), 1.6) * 0.75; tint.rgb = lerp(tint.rgb * float3(0.75, 0.35, 0.3), lerp(tint.rgb, float3(1, 0.62, 0.20), 0.75), smoothstep(0.1, 0.7, heat)); solid = body * 0.72;
                }
                else if (_Kind > 19.5) // Sheath: the light that runs out round a black blade, which lies along it
                {
                    float2 h = more.yz * 0.5; float off = length(float2(max(abs(m.x) - (h.x - h.y), 0), m.y)) / h.y; float lick = noise(float2(m.x * 7 - T * 6, T * 7 + (m.y > 0 ? 9 : 0)));
                    body = pow(saturate(1 - off * (1.25 - 0.45 * lick)), 1.5) * g * 1.1; core = pow(saturate(1 - off * 1.7), 2) * g * 0.8;
                }
                else if (_Kind > 18.5) // Sun: black, and burning all round
                {
                    float2 way = p / max(r, 1e-3); float lick = noise(way * 2.3 + float2(T * 0.9, -T * 1.3)) * 0.6 + noise(way * 5.1 - T * 2.1) * 0.4; float disc = 1 - smoothstep(0.38, 0.42, r), out_ = saturate((r - 0.40) / 0.58);
                    core = ring(r, 0.42, 0.055) * g; body = pow(1 - out_, 4.5 - 2.5 * lick) * (0.35 + 0.9 * lick) * (1 - disc) * g; solid = max(disc, core) * g; tint.rgb *= 1 - disc;
                }
                else if (_Kind > 17.5) // Shade: where the floor goes dark. It has no edge
                {
                    float2 in_ = more.yz * 0.5 - abs(m); float d = min(in_.x, in_.y) + (noise(i.world.xz * 1.7) - 0.5) * 0.7; solid = smoothstep(0, 0.9, d) * (0.34 + 0.22 * noise(i.world.xz * 3.1 + 5)) * g; tint.rgb = 0;
                }
                else if (_Kind > 16.5) // Pull: a thread of light, its head at the right
                {
                    float w = p.x * 0.5 + 0.5, b = saturate(1 - abs(p.y) / lerp(0.2, 1, w)); body = b * b * w * w * edge(1 - w, 0.06) * g; core = pow(b, 5) * pow(w, 4) * edge(1 - w, 0.06) * g * 0.8;
                }
                else if (_Kind > 15.5) // Rend: a black tear right across the hall, and the light that is torn along its edges
                {
                    float lick = noise(float2(m.x * 2.6 - T * 4, T * 9 + (p.y > 0 ? 7 : 0))) * 0.6 + noise(float2(m.x * 7 + T * 6, T * 13)) * 0.4; float y = abs(p.y), ends = edge(1 - abs(p.x), 0.12), h = (0.10 + 0.34 * lick * lick + 0.06 * sin(m.x * 1.3 + T * 5)) * ends, disc = 1 - smoothstep(h - 0.04, h, y);
                    core = ring(y, h, 0.07) * ends; body = pow(saturate(1 - (y - h) / (0.25 + 0.5 * lick)), 2.5) * step(h, y) * ends * 0.8 + core; solid = max(disc, core); tint.rgb *= 1 - disc; body *= g; core *= g; solid *= g;
                }
                else if (_Kind > 14.5) // Halo: the air glows round a flame
                {
                    body = pow(saturate(1 - r), 2.6) * g;
                }
                else if (_Kind > 12.5) // Streak: what a blade leaves behind. Across it from hilt to point, and up it from old to new
                {
                    float w = p.x * 0.5 + 0.5, n = p.y * 0.5 + 0.5; float thread = 0.7 + 0.3 * noise(float2(w * 24, n * 2)); body = pow(w, 1.5) * pow(n, 1.2) * thread * edge(1 - w, 0.03) * 0.95 * g; core = smoothstep(0.80, 0.95, w) * edge(1 - w, 0.03) * n * n * g; solid = body * 0.45;
                }
                else if (_Kind > 11.5) // Sky: mist at eye level, night above it
                {
                    float3 to = normalize(i.world - _WorldSpaceCameraPos); float up = to.y; if (_Night > 0) return float4(NightSky(to), 1); float2 q = to.xz / max(0.2, to.y + 0.35); float mist = cloud(q * 2.2 + T * 0.01); float3 night = lerp(float3(0.10, 0.10, 0.22), float3(0.24, 0.17, 0.42), smoothstep(0.35, 0.75, mist));
                    float3 sky = lerp(_FogColor.rgb, night, smoothstep(0.0, 0.30, up + (mist - 0.5) * 0.10)); float2 g2 = q * 60; float star = hash(floor(g2)); float2 o2 = frac(g2) - 0.5; sky += step(0.965, star) * saturate(1 - length(o2) * 4) * smoothstep(0.08, 0.3, up) * 0.6; return float4(sky, 1);
                }
                else // Veil: the gate you run through
                {
                    float2 q = m * float2(0.9, 0.5); float bend = cloud(q + float2(T * 0.15, -T * 0.35)); float swirl = cloud(q * 1.7 + float2(bend * 2.4, bend * 1.6 - T * 0.5)); float sides = 1 - min(edge(1 - abs(p.x), 0.25), edge(1 - abs(p.y), 0.25));
                    body = (0.30 + 0.55 * smoothstep(0.30, 0.80, swirl) + 0.8 * sides * sides) * g; core = line_(swirl - 0.52, 0.16) * 0.22; solid = 0.35 * g;
                }
                float far = 1 - smoothstep(_FogRange.x * 0.8, _FogRange.y * 0.9, i.depth); float3 c = tint.rgb * max(body, solid) + core * float3(1, 1, 1); float alpha = saturate(solid);
                return float4(saturate(c) * far, alpha * far);
            }
            ENDCG
        }
    }
}
