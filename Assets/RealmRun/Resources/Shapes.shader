// The prototype's flat light: a soft sky, one sun and some fog. Works in the built-in pipeline and in URP.
// Colours arrive as sRGB and are lit as sRGB, the way the web version does it, then converted if the project is linear.
Shader "RealmRun/Shapes"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "UnityCG.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ShapeColor)
            UNITY_INSTANCING_BUFFER_END(Props)

            float4 _FogColor;  // sRGB
            float4 _FogRange;  // start, end

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 color : TEXCOORD0; float depth : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float4 world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1));
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.depth = -mul(UNITY_MATRIX_V, world).z;
                float3 n = normalize(mul((float3x3)unity_ObjectToWorld, v.normal)); // enough for boxes and round discs
                float3 light = lerp(float3(0.604, 0.627, 0.659), float3(1, 1, 1), n.y * 0.5 + 0.5) * 0.72 + 0.42 * saturate(dot(n, float3(-0.2798, 0.8393, -0.4663)));
                o.color = UNITY_ACCESS_INSTANCED_PROP(Props, _ShapeColor).rgb * light;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = lerp(saturate(i.color), _FogColor.rgb, smoothstep(_FogRange.x, _FogRange.y, i.depth));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = float3(GammaToLinearSpaceExact(c.r), GammaToLinearSpaceExact(c.g), GammaToLinearSpaceExact(c.b));
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
