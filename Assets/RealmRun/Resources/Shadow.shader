// The shadow somebody throws on the floor under him: his own shape, pressed flat along the light.
Shader "RealmRun/Shadow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Offset -1, -1
            Stencil { Ref 1 Comp NotEqual Pass Replace } // once per spot, so it never doubles up
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _FogRange; float _Night;
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Floor)
            UNITY_INSTANCING_BUFFER_END(Props)
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 fade : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; float ground = UNITY_ACCESS_INSTANCED_PROP(Props, _Floor), up = max(0, w.y - ground);
                w += float3(0.30, 0, 0.42) * up; w.y = ground + 0.022; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1)); o.fade = float2(up, -mul(UNITY_MATRIX_V, float4(w, 1)).z); return o;
            }
            float4 frag(v2f i) : SV_Target { float a = 0.42 * saturate(1.15 - i.fade.x * 0.28) * (1 - smoothstep(_FogRange.x, _FogRange.y, i.fade.y)); return _Night > 0 ? float4(0.01, 0.01, 0.04, a * 1.6) : float4(0.10, 0.09, 0.20, a); }
            ENDCG
        }
    }
}
