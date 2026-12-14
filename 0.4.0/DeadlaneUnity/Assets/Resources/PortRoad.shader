Shader "Deadlane/PortRoad" {
    Properties { _MainTex ("District", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Cell; float4 _Haze;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float depth:TEXCOORD1; };
            v2f vert(appdata_base v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=mul(unity_ObjectToWorld,v.vertex).xz / _Cell; o.depth=o.pos.w; return o;
            }
            fixed4 frag(v2f i):SV_Target { return fixed4(lerp(tex2D(_MainTex,i.uv).rgb,_Haze.rgb,smoothstep(25,155,i.depth)*.86),1); }
            ENDCG
        }
    }
}
