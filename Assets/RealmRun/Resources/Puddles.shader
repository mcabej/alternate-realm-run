// The stones in front of the gate on the menu are wet. Water stands in the low ones, and in it you see the gate, upside down and turning.
Shader "RealmRun/Puddles"
{
    Properties { _Color ("Colour", Color) = (1,1,1,1) _Flare ("Flares up", Float) = 0 _MainTex ("Letters: how far inside their edge", 2D) = "black" {} _Rank ("Which letter", Float) = 0 _Shut ("Closed", Float) = 0 _Blank ("Without its letter", Float) = 0 _Stone ("The floor", 2D) = "grey" {} _Across ("Metres one picture of the floor is", Float) = 4 _Low ("How low the floor lies", 2D) = "black" {} _Gate ("Middle of the gate, and half its size", Vector) = (0,3,10,2.6) _Him ("Where he stands", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" } // under the shadows
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #define WHIRL_FINE 3
            #include "Whirl.cginc"
            sampler2D _Stone, _Low; float4 _Gate, _Him; float _Across;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            v2f vert(float4 p : POSITION, float2 uv : TEXCOORD0) { v2f o; o.uv = uv; o.pos = UnityObjectToClipPos(p); o.world = mul(unity_ObjectToWorld, p).xyz; return o; }

            // How much of him is in the way of somebody who looks past there. x: metres beside him, y: metres up
            float Body(float x, float y)
            {
                float wide = lerp(0.13, 0.33, smoothstep(0.25, 0.60, y)); wide = lerp(wide, 0.20, smoothstep(0.60, 1.05, y)); wide = lerp(wide, 0.27, smoothstep(1.05, 1.30, y)); wide = lerp(wide, 0.11, smoothstep(1.33, 1.48, y));
                float legs = lerp(0.65 + 0.35 * smoothstep(0.02, 0.09, abs(x)), 1, smoothstep(0.30, 0.50, y)); x = y < 0.5 ? max(0, abs(x) - 0.06) : x; return (1 - smoothstep(wide - 0.05, wide + 0.05, abs(x))) * legs * (1 - smoothstep(1.64, 1.76, y)) * step(0, y);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 w = i.world.xz; float T = _Time.y; float3 ray = normalize(i.world - _WorldSpaceCameraPos);
                float stone = dot(tex2D(_Stone, w / _Across).rgb, 0.333), ends = smoothstep(0, 4, _Gate.z - i.world.z);
                float low = tex2D(_Low, i.uv).r + (0.30 - stone) * 0.22; // it runs into the joints first
                float water = smoothstep(0.462, 0.492, low), damp = smoothstep(0.34, 0.47, low), rim = water * (1 - smoothstep(0.492, 0.515, low));
                float2 q = w * 3.1; float2 stir = float2(noise(q + float2(T * 0.5, 0)) - noise(q + float2(3.7, T * 0.45)), noise(q + float2(9.1, -T * 0.4)) - noise(q + float2(-T * 0.5, 5.3)));
                float3 back = reflect(ray, normalize(float3(stir.x * 0.007, 1, stir.y * 0.014)));
                float far = (_Gate.z - i.world.z) / max(back.z, 1e-3); float3 over = i.world + back * far; float2 hit = (over.xy - _Gate.xy) / _Gate.w;
                float4 gate = far > 0 ? Whirl(hit) : 0;
                float by = (_Him.z - i.world.z) / max(back.z, 1e-3), him = by > 0 ? Body(i.world.x + back.x * by - _Him.x, back.y * by) : 0;
                // Round the gate it sees its stones, and past those the mist and the night over it
                float3 sky = lerp(float3(0.30, 0.33, 0.50), float3(0.13, 0.10, 0.24), smoothstep(0.0, 0.42, back.y + (noise(back.xy * 9 + T * 0.03) - 0.5) * 0.10)); sky = lerp(sky, float3(0.09, 0.09, 0.14), smoothstep(1.42, 1.22, length(hit)) * 0.8);
                float3 seen = lerp(gate.rgb + sky * (1 - gate.a), float3(0.016, 0.016, 0.03), him * 0.88);
                // Stones that are only damp are too rough to show a picture, so all they have is its light, drawn out towards you
                float streak = exp(-hit.x * hit.x * 1.6) * exp(-pow(max(abs(hit.y) - 0.5, 0), 2) * 2.2) * (1 - him * 0.7);
                float3 glow = _Color.rgb * (0.9 + _Flare) * smoothstep(0.15, 0.6, stone) * (streak * (0.05 + 0.20 * damp) + 0.07);
                float mirrors = 0.62 + 0.38 * pow(1 - saturate(-ray.y), 3);
                return float4(seen * water * mirrors + _Color.rgb * rim * streak * 0.10 + glow * (1 - water), max(water * 0.80, damp * 0.34)) * ends;
            }
            ENDCG
        }
    }
}
