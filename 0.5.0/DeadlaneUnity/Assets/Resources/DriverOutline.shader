Shader "Deadlane/DriverOutline" {
 Properties {[PerRendererData] _MainTex("Car",2D)="white"{} _Color("Tint",Color)=(1,1,1,1)
 [HideInInspector] _RendererColor("Renderer color",Color)=(1,1,1,1)
 [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)}
 SubShader {Tags{"Queue"="Transparent+15" "RenderType"="Transparent" "DisableBatching"="True"}
 Cull Off ZWrite Off ZTest Greater Offset 0,-1 Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex SpriteVert
 #pragma fragment frag
 #include "UnitySprites.cginc"
 float4 _MainTex_TexelSize;
 fixed4 frag(v2f i):SV_Target{
  float2 uv=i.texcoord, d=_MainTex_TexelSize.xy;
  clip(tex2D(_MainTex,uv).a-.5);
  float edge=min(min(tex2D(_MainTex,uv+float2(d.x,0)).a,tex2D(_MainTex,uv-float2(d.x,0)).a),
                 min(tex2D(_MainTex,uv+float2(0,d.y)).a,tex2D(_MainTex,uv-float2(0,d.y)).a));
  float2 border=min(uv,1-uv)/d;
  clip(.5-min(edge,min(border.x,border.y)-.5));
  return fixed4(.56,1,.91,.86);
 }
 ENDCG
 } }} 
