Shader "Deadlane/DiscDisplay" {
 Properties { _MainTex("Native frame",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize,_OutputSize;
 float Threshold(float2 p){
     float2 a=fmod(p,2),b=fmod(floor(p*.5),2);
     float lo=2*a.x+3*a.y-4*a.x*a.y,hi=2*b.x+3*b.y-4*b.x*b.y;
     return (lo*4+hi+.5)/16;
 }
 fixed4 frag(v2f_img i):SV_Target {
     float2 extent=_MainTex_TexelSize.zw;
     float2 margin=floor((_OutputSize.xy-extent*_OutputSize.z)*.5);
     float2 pixel=floor((i.uv*_OutputSize.xy-margin)/_OutputSize.z);
     if(any(pixel<0)||any(pixel>=extent))return fixed4(0,0,0,1);
     float3 rgb=saturate(tex2D(_MainTex,(pixel+.5)/extent).rgb);
     return fixed4(floor(rgb*31+.5+(Threshold(pixel)-.5)*.64)/31,1);
 }
 ENDCG
 } } }
