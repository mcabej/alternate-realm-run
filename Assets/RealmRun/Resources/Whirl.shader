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
            #include "Whirl.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };
            v2f vert(float4 p : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(p); o.at = uv * 2 - 1; return o; }
            float4 frag(v2f i) : SV_Target { return Whirl(i.at); }
            ENDCG
        }
    }
}
