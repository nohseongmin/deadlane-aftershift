Shader "Deadlane/DiscDisplay" {
 Properties { _MainTex("Native frame",2D)="white"{} _UI("Bitmap instruments",2D)="black"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex,_UI;
 float _HasUI;
 float4 _MainTex_TexelSize,_OutputSize;
 float Threshold(float2 p){
     float2 a=fmod(p,2),b=fmod(floor(p*.5),2);
     float lo=2*a.x+3*a.y-4*a.x*a.y,hi=2*b.x+3*b.y-4*b.x*b.y;
     return (lo*4+hi+.5)/16;
 }
 fixed4 frag(v2f_img i):SV_Target {
     float2 extent=_MainTex_TexelSize.zw;
     float2 margin=floor((_OutputSize.xy-extent*_OutputSize.z)*.5);
     float2 position=(i.uv*_OutputSize.xy-margin)/_OutputSize.z;
     float2 pixel=floor(position);
     if(any(pixel<0)||any(pixel>=extent))return fixed4(0,0,0,1);
     float4 scene=tex2D(_MainTex,(pixel+.5)/extent);
     float3 rgb=saturate(scene.rgb);
     float roof=1-step(.006,abs(scene.a-.25));
     if(_HasUI>.5){
         fixed4 ui=tex2D(_UI,position/extent);
         rgb=ui.rgb+rgb*(1-ui.a);
         roof*=1-ui.a;
     }
     float3 raster=floor(rgb*31+.5+(Threshold(pixel)-.5)*.64)/31;
     // Screen-space Bayer cells slide under a rotating roof. Its source paint
     // already has a limited palette; preserve the integrated pigment here.
     return fixed4(lerp(raster,rgb,roof),1);
 }
 ENDCG
 } } }
