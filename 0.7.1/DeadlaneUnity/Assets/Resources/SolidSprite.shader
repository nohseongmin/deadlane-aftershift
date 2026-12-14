Shader "Deadlane/SolidSprite" {
 Properties {[PerRendererData] _MainTex("Art",2D)="white"{} _Color("Tint",Color)=(1,1,1,1)
 [HideInInspector] _RendererColor("Renderer color",Color)=(1,1,1,1)
 [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)}
 SubShader {Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout" "DisableBatching"="True"}
 Cull Off ZWrite On
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnitySprites.cginc"
 float4 _Haze;
 struct FragIn {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;float depth:TEXCOORD1;};
 FragIn vert(appdata_t v){v2f s=SpriteVert(v);FragIn o;o.pos=s.vertex;o.uv=s.texcoord;o.color=s.color;o.depth=o.pos.w;return o;}
 fixed4 frag(FragIn i):SV_Target{fixed4 c=SampleSpriteTexture(i.uv)*i.color;clip(c.a-.42);return fixed4(lerp(c.rgb,_Haze.rgb,smoothstep(26,155,i.depth)*.8),1);}
 ENDCG
 } }} 
