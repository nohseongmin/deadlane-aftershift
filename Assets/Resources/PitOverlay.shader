Shader "Deadlane/PitOverlay" {
    Properties { _MainTex ("Pixel surface", 2D) = "white" {} }
    SubShader { Pass {
        ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        struct V { float4 p : POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };
        struct F { float4 p : SV_POSITION; float2 uv : TEXCOORD0; fixed4 tint : COLOR; };
        F vert(V v) { F o; o.p=UnityObjectToClipPos(v.p); o.uv=v.uv; o.tint=v.tint; return o; }
        fixed4 frag(F f):SV_Target { return tex2D(_MainTex,f.uv)*f.tint; }
        ENDCG
    } }
}
