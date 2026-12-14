Shader "Deadlane/Horizon" {
 Properties { _MainTex ("Sky",2D)="white"{} _Tint ("Light",Color)=(1,1,1,1) }
 SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; fixed4 _Tint;
 struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 fixed4 frag(v2f i):SV_Target{
    float3 d=normalize(i.dir);
    float u=frac(.5+atan2(d.x,d.z)*.15915494);
    float v=saturate(.21+asin(clamp(d.y,-1,1))*1.60);
    return fixed4(tex2D(_MainTex,float2(u,v)).rgb*_Tint.rgb,1);
 }
 ENDCG
 } }} 
