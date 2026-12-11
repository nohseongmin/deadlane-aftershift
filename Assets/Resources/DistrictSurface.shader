Shader "Deadlane/DistrictSurface" {
 Properties { _MainTex ("Generated pixels",2D)="white" {} _Tint("Tint",Color)=(1,1,1,1) }
 SubShader { Tags{"RenderType"="Opaque"}
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Tint; float4 _MainTex_ST,_MainTex_TexelSize,_Haze;
 struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float shade:TEXCOORD1;float depth:TEXCOORD2;};
 v2f vert(appdata_base v){
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.depth=o.pos.w;
    o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
    o.shade=.74+.26*saturate(dot(UnityObjectToWorldNormal(v.normal),normalize(float3(-.55,.86,-.48))));return o;
 }
 fixed4 frag(v2f i):SV_Target{
    // Keep painted texels square up close. Use the unmodified perspective
    // derivatives for filtering when several texels occupy a single pixel.
    float2 p=i.uv*_MainTex_TexelSize.zw,footprint=fwidth(p);
    float blend=smoothstep(.36,1.15,max(footprint.x,footprint.y));
    float2 uv=lerp((floor(p)+.5)*_MainTex_TexelSize.xy,i.uv,blend);
    fixed3 rgb=tex2Dgrad(_MainTex,uv,ddx(i.uv),ddy(i.uv)).rgb*_Tint.rgb*i.shade;
    return fixed4(lerp(rgb,_Haze.rgb,smoothstep(26,155,i.depth)*.86),1);
 }
 ENDCG
 }} }

