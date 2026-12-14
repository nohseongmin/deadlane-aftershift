Shader "Deadlane/DiscDisplay" {
 Properties { _MainTex("Game frame", 2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _DiscSize;
 float Threshold(float2 p) {
     float2 a=fmod(p,2.0),b=fmod(floor(p*.5),2.0);
     float lo=2.0*a.x+3.0*a.y-4.0*a.x*a.y;
     float hi=2.0*b.x+3.0*b.y-4.0*b.x*b.y;
     return (lo*4.0+hi+.5)/16.0;
 }
 fixed4 frag(v2f_img i):SV_Target {
     float2 pixel=floor(i.uv*_DiscSize.xy);
     float2 uv=(pixel+.5)/_DiscSize.xy;
     float3 rgb=saturate(tex2D(_MainTex,uv).rgb);
     return fixed4(floor(rgb*31.0+Threshold(pixel))/31.0,1);
 }
 ENDCG
 } } }
