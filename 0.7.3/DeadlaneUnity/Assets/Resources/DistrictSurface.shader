Shader "Deadlane/DistrictSurface" {
 Properties { _MainTex ("Generated pixels",2D)="white" {} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader { Tags{"RenderType"="Opaque"}
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "RetroRaster.cginc"
 sampler2D _MainTex; fixed4 _Tint; float4 _MainTex_ST,_Haze;
 struct v2f{float4 pos:SV_POSITION;float3 uv:TEXCOORD0;float shade:TEXCOORD1;float4 screen:TEXCOORD2;};
 v2f vert(appdata_base v){v2f o;o.pos=RetroSnap(UnityObjectToClipPos(v.vertex));o.screen=ComputeScreenPos(o.pos);float weight=lerp(1.0,clamp(o.pos.w,.25,80.0),.24);o.uv=float3(TRANSFORM_TEX(v.texcoord,_MainTex)*weight,weight);o.shade=.74+.26*saturate(dot(UnityObjectToWorldNormal(v.normal),normalize(float3(-.55,.86,-.48))));return o;}
 fixed4 frag(v2f i):SV_Target{
 fixed3 rgb=tex2D(_MainTex,i.uv.xy/i.uv.z).rgb*_Tint.rgb*i.shade;
 return fixed4(lerp(rgb,_Haze.rgb,smoothstep(26,155,i.screen.w)*.86),1);}
 ENDCG
 }} }

