Shader "Deadlane/DiscProp" {
 Properties { _MainTex("Pigments",2D)="white"{} _Glow("Unlit",Range(0,1))=0 }
 SubShader { Tags {"RenderType"="Opaque"} Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "RetroRaster.cginc"
 sampler2D _MainTex; float4 _Haze;float _Glow;
 struct v2f {float4 vertex:SV_POSITION; float3 uv:TEXCOORD0;float shade:TEXCOORD1;float depth:TEXCOORD2;};
 v2f vert(appdata_base v){
    v2f o;o.vertex=RetroSnap(UnityObjectToClipPos(v.vertex));o.depth=o.vertex.w;
    float w=clamp(o.depth,.5,40);o.uv=float3(v.texcoord.xy*w,w);
    o.shade=lerp(.68+.34*max(0,dot(UnityObjectToWorldNormal(v.normal),normalize(float3(-.5,.85,-.4)))),1.15,_Glow);return o;
 }
 fixed4 frag(v2f i):SV_Target{
    float3 c=tex2D(_MainTex,i.uv.xy/i.uv.z).rgb*i.shade;
    return float4(lerp(c,_Haze.rgb,smoothstep(30,158,i.depth)*.88),1);
 }
 ENDCG
 } } }
