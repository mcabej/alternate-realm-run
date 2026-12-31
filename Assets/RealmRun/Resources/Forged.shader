// Everything the screens are built from: steel plates with cut corners and a lit seam, slanted bars, hearts cut like gems, and a slab
// of the gate itself for the main button. _Kind comes with each corner, so they all share one material. Sizes are in points.
Shader "RealmRun/Forged"
{
    Properties { [PerRendererData] _MainTex ("Grain", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex; float4 _ClipRect;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 at : TEXCOORD0; float4 how : TEXCOORD1; float4 light : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 at : TEXCOORD0; float4 how : TEXCOORD1; float4 light : TEXCOORD2; float2 canvas : TEXCOORD3; };
            // at: from the middle, and half the size. how: how full, how full a moment ago, how bright, which kind. light: the colour of what glows, and marks across a bar
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.at = v.at; o.how = v.how; o.light = v.light; o.canvas = v.vertex.xy; return o; }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            float cloud(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * noise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 3.7; a *= 0.5; } return s; }
            float grain(float2 p) { return dot(tex2D(_MainTex, p / 230).rgb, 0.333) * 1.7; }

            float slab(float2 p, float2 h) // a box with its top left and bottom right corners cut
            {
                float cut = min(11, min(h.x, h.y) * 0.5); float2 a = abs(p) - h; float box = length(max(a, 0)) + min(max(a.x, a.y), 0); return max(box, (abs(p.y - p.x) - (h.x + h.y - cut)) * 0.7071);
            }
            float heart(float2 p) { p.x = abs(p.x); if (p.y + p.x > 1) return length(p - float2(0.25, 0.75)) - 0.35355; float2 a = p - float2(0, 1), b = p - 0.5 * max(p.x + p.y, 0); return sqrt(min(dot(a, a), dot(b, b))) * sign(p.x - p.y); }
            float cover(float d, float px) { return saturate(0.5 - d / px); }
            float3 steel(float lit, float g) { return lerp(float3(0.07, 0.08, 0.14), float3(0.78, 0.84, 1.0), saturate(lit)) * (0.72 + 0.5 * g); }

            float4 plate(v2f i, float px, bool main)
            {
                float2 p = i.at.xy, h = i.at.zw; float d = slab(p, h), T = _Time.y, bright = i.how.z; float3 light = i.light.rgb; float g = grain(i.canvas);
                float2 n = float2(slab(p + float2(0.4, 0), h) - slab(p - float2(0.4, 0), h), slab(p + float2(0, 0.4), h) - slab(p - float2(0, 0.4), h)) / 0.8; float up = dot(n, float2(-0.45, 0.89));
                float rim = 3.2, inside = -d - rim; float3 face;
                if (main)
                {
                    float2 q = i.canvas / 62; float bend = cloud(q * float2(0.7, 1) + float2(T * 0.10, -T * 0.16)), swirl = cloud(q * 1.5 + float2(bend * 2.6 - T * 0.12, bend * 1.8 - T * 0.22)); float vein = smoothstep(0.17, 0.0, abs(swirl - 0.5));
                    face = light * (0.30 + 0.40 * smoothstep(0.25, 0.8, swirl)) + (light * 0.55 + 0.1) * vein * 0.6; face += light * 0.75 * exp(-inside / 7); float sweep = frac(T * 0.22) * 2.6 - 0.8; face += 0.35 * light * smoothstep(0.10, 0, abs(p.x / h.x * 0.5 + 0.5 - sweep + p.y / h.x * 0.6)); face *= 0.8;
                }
                else
                {
                    face = i.color.rgb * (0.55 + 0.75 * g) * lerp(0.72, 1.3, saturate(p.y / h.y * 0.5 + 0.5)); face *= lerp(0.45, 1, smoothstep(0, 9, inside)); face += light * bright * (0.42 * exp(-inside / 10) + 0.06);
                }
                float3 c = lerp(face, steel(0.42 + up * 0.46, g), saturate(0.5 - inside / px)); c = lerp(c, 0.02, saturate(1 - abs(inside) / 0.9) * 0.75); // the edge, and the dark line where it meets the face
                float seam = saturate(1.1 - abs(inside - 3.4) / 0.75); c += light * seam * (main ? 0.5 : 0.34 + bright * 0.75);
                float a = cover(d, px), under = 0.55 * exp(-max(slab(p + float2(0, 3), h), 0) / 4), halo = bright * 0.55 * exp(-max(d, 0) / 5) * (1 - a) * smoothstep(13, 8, d); under *= smoothstep(13, 8, d);
                return float4(c * a + light * halo, a * 0.96 + (1 - a) * max(under, halo * 0.3));
            }

            float4 bar(v2f i, float px) // leans the way the bars over their heads do
            {
                float2 p = i.at.xy, h = i.at.zw; p.x -= p.y * 0.5; h.x -= h.y * 0.5; float rim = min(1.8, h.y * 0.32); float2 a = abs(p) - h; float d = max(a.x, a.y), inside = -d - rim; float3 light = i.light.rgb;
                float x = (p.x + h.x - rim) / (2 * (h.x - rim)), full = cover((x - i.how.x) * 2 * h.x, px), was = cover((x - i.how.y) * 2 * h.x, px); float y = p.y / h.y;
                float3 c = float3(0.035, 0.04, 0.08); c = lerp(c, float3(1, 0.86, 0.80), was); float3 lit = light * (y > 0.05 ? 1.18 : 0.74) + 0.22 * smoothstep(0.75, 0.35, abs(y - 0.45)); lit += (1 - light) * 0.65 * smoothstep(5, 0, (i.how.x - x) * 2 * h.x); c = lerp(c, lit, full);
                if (i.light.a > 0) { float m = frac(x * i.light.a + 0.5) - 0.5; c = lerp(c, 0.02, step(0.02, x) * step(x, 0.98) * cover(abs(m) / i.light.a * 2 * h.x - 1.2, px)); }
                c = lerp(c, steel(a.y > a.x ? 0.45 + 0.4 * sign(p.y) : 0.5, 0.6), saturate(0.5 - inside / px)); float all = cover(d, px), under = 0.5 * exp(-max(d, 0) / 2.2) * smoothstep(6, 3, d);
                return float4(c * all, all + (1 - all) * under);
            }

            float4 gem(v2f i, float px) // a life
            {
                float s = i.at.w * 2 / 1.12; float2 p = i.at.xy / s + float2(0, 0.53); float d = heart(p) * s, on = i.how.x; float3 light = i.light.rgb; float2 q = p - float2(0, 0.56);
                float side = atan2(q.x, q.y), facet = (floor(side / 0.785398 + 0.5)) * 0.785398; float lit = 0.5 + 0.5 * dot(float2(sin(facet), cos(facet)), float2(-0.6, 0.8)); float table = heart((p - float2(0, 0.56)) * 1.75 + float2(0, 0.56)) * s; float top = cover(table, px * 1.5);
                float3 c = light * lerp(0.38, 1.25, lit); c = lerp(c, light * (0.95 + 0.35 * p.y) + 0.10, top); c += 0.75 * smoothstep(0.13, 0.02, length((p - float2(-0.20, 0.82)) * float2(1, 1.5))); c = lerp(float3(0.10, 0.12, 0.21) * (0.7 + 0.7 * lit), c, on);
                float rim = saturate(0.5 - (-d - 1.5) / px); c = lerp(c, steel(0.40 + 0.5 * (p.y - 0.4) - 0.3 * p.x, 0.7), rim); float a = cover(d, px), under = 0.6 * exp(-max(d, 0) / 2), halo = on * i.how.z * exp(-max(d, 0) / 3.5) * (1 - a); float fade = smoothstep(9, 5, d);
                return float4(c * a + light * halo * fade, a + (1 - a) * under * fade);
            }

            float4 frag(v2f i) : SV_Target
            {
                float px = max(fwidth(i.canvas.x), 1e-4) * 1.1; float kind = i.how.w; float4 c = kind < 0.5 ? plate(i, px, false) : kind < 1.5 ? bar(i, px) : kind < 2.5 ? gem(i, px) : plate(i, px, true);
                if (kind > 0.5) c.rgb *= i.color.rgb; c *= i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                c *= UnityGet2DClipping(i.canvas, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
