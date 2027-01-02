// The look of everybody and everything: two soft bands of light, cool shadows, a thin rim, glowing parts and mist.
// The picture's alpha says what a spot is: 0 is cut away, half is plain, full glows. With _Alpha at 1 it only says how much it glows.
Shader "RealmRun/Figure"
{
    Properties
    {
        _MainTex ("Colours", 2D) = "white" {}
        _Alpha ("1: alpha is glow only, 2: nothing glows", Float) = 0
        _World ("Pattern follows the hall, metres across", Float) = 0
        _Rim ("Rim", Float) = 1
        _Shade ("Dusk falls on it", Color) = (1,1,1,1)
        _Fire ("How much the torches light it", Float) = 0.5
        _Edge ("By night: the light along its edges. Alpha 1: the mist spares it", Color) = (0,0,0,0)
        _Lift ("By night: how much brighter than the hall it is kept", Float) = 1
        _Beacon ("By night: how much it smoulders where the dark would hide it", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Night.cginc"

            sampler2D _MainTex; float4 _Edge; float _Lift, _Beacon; float _Alpha, _World, _Rim, _Fire; float4 _Shade, _FogColor, _FogRange, _Torch; // _Torch: how far from the middle, how high, metres between two on one side
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)  // multiplies
                UNITY_DEFINE_INSTANCED_PROP(float4, _Over)  // laid over it, alpha says how much
                UNITY_DEFINE_INSTANCED_PROP(float4, _More)  // glow, eclipsed, gone, lit
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 second : TEXCOORD1; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float4 color : TEXCOORD3; float depth : TEXCOORD4; float4 second : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };

            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float4 world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)); o.world = world.xyz; o.pos = mul(UNITY_MATRIX_VP, world); o.depth = -mul(UNITY_MATRIX_V, world).z;
                float3x3 m = (float3x3)unity_ObjectToWorld; float3 sq = float3(dot(m._m00_m10_m20, m._m00_m10_m20), dot(m._m01_m11_m21, m._m01_m11_m21), dot(m._m02_m12_m22, m._m02_m12_m22));
                o.normal = mul(m, v.normal / max(sq, 1e-6)); o.uv = v.uv; o.color = v.color; o.second = v.second; return o;
            }

            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y), lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z); }

            float4 frag(v2f i, fixed front : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float3 n = normalize(i.normal) * (front < 0 ? -1 : 1); float2 uv = i.uv;
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint), over = UNITY_ACCESS_INSTANCED_PROP(Props, _Over), more = UNITY_ACCESS_INSTANCED_PROP(Props, _More);
                if (_World > 0) { float3 a = abs(n); uv = (a.y > a.x && a.y > a.z ? i.world.xz : a.x > a.z ? i.world.zy : i.world.xy) / _World; }
                float4 t = tex2D(_MainTex, uv); float glow = t.a;
                if (_World > 0 || _Alpha > 1.5) glow = 0; else if (_Alpha < 0.5) { clip(t.a - 0.25); glow = saturate(t.a * 2 - 1); }
                float3 base = t.rgb * i.color.rgb;
                if (i.color.a < 0.5) // dyed: the picture's red is how light a spot is, with the dye in the middle, and its green how far it goes to the second dye
                {
                    float3 dye = lerp(i.color.rgb, i.second.rgb, max(t.g, i.second.a)), root = sqrt(dye);
                    base = t.r < 0.5 ? lerp(0.55 * dye * root + 0.02, dye, t.r * 2) : lerp(dye, root, t.r * 2 - 1);
                }
                base *= tint.rgb;
                float burn = 0; if (more.z > 0) { float d = noise(i.world * 9) * 0.75 + noise(i.world * 23) * 0.25 - more.z; clip(d); burn = 1 - saturate(d / 0.10); }

                float3 view = normalize(_WorldSpaceCameraPos - i.world); float sun = dot(n, float3(-0.2798, 0.8393, -0.4663));
                float lit = smoothstep(-0.05, 0.28, sun) * 0.62 + smoothstep(0.35, 0.8, sun) * 0.38;
                float3 light = lerp(float3(0.50, 0.53, 0.74), float3(1.12, 1.09, 1.03), lit) * (0.88 + 0.12 * n.y);
                float3 c; float rim;
                if (_Night > 0) { rim = pow(1 - saturate(dot(n, view)), 2.8); c = ByNight(base, n, view, i.world, lit, _Torch, _Fire, _Edge.rgb, _Lift, _World, rim); if (more.w > 0) c += more.w * ByHero(base, n, i.world, rim); }
                else
                {
                    c = base * light * _Shade.rgb;
                    for (int k = -1; k < 2; k += 2) // the nearest torch on each side: they stand in step, so nobody has to list them
                    {
                        float along = i.world.z - _Torch.z * (k < 0 ? 0.25 : 0.75), nth = round(along / _Torch.z); float3 to = float3(k * _Torch.x - i.world.x, _Torch.y - i.world.y, nth * _Torch.z - along); float far = dot(to, to);
                        float flick = 1 + 0.10 * sin(_Time.y * 13 + nth * 4.2 + k) + 0.06 * sin(_Time.y * 21 + nth); c += base * float3(1.55, 0.92, 0.36) * _Fire * flick * saturate(dot(n, to) / sqrt(far) * 0.7 + 0.3) / (1.4 + far * 0.45);
                    }
                    c = lerp(c, float3(0.055, 0.04, 0.12), saturate(-i.world.y * 0.24)); // pits have no floor to see
                    rim = pow(1 - saturate(dot(n, view)), 3) * _Rim; c += rim * float3(0.16, 0.24, 0.42) * (0.4 + 0.6 * saturate(n.y + 0.4));
                }
                if (_Night <= 0 && i.color.a < 0.5) c = min(c, 0.72) + 0.28 * (1 - exp(-max(c - 0.72, 0) / 0.28)); // somebody can choose white: full light may not burn the folds out of it
                c = lerp(c, base * (1.25 + more.x * 0.9), glow);
                c = lerp(c, 0.012 + float3(1.0, 0.89, 0.74) * rim * 0.5, more.y); // eclipsed: it gives back no light but along its rim
                c = lerp(c, over.rgb * (0.45 + 0.65 * lit) * (0.62 + 1.1 * dot(base, 0.333)), over.a);
                c = lerp(c, float3(0.66, 0.42, 1.0) * 1.5, burn);
                c = _Night > 0 ? lerp(saturate(c), NightMist(-view), NightFog(i.depth, i.world.y < -0.03 ? lerp(_Edge.a, 1, _NightRift.a) : _Edge.a)) + _Edge.rgb * (_NightPierce * (NightFog(i.depth, 0) * rim * _Edge.a * 0.4 + max(NightFog(i.depth, 0), 0.75) * _Beacon * (0.06 + dot(base, 0.6)))) : lerp(saturate(c), _FogColor.rgb, smoothstep(_FogRange.x, _FogRange.y, i.depth));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = float3(GammaToLinearSpaceExact(c.r), GammaToLinearSpaceExact(c.g), GammaToLinearSpaceExact(c.b));
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
