Shader "Deadlane/DesertGround" {
 Properties {
    _MainTex ("Loose sand",2D)="white" {}
    _Stone ("Sandstone strata",2D)="white" {}
    _Trail ("Compacted trail",2D)="white" {}
 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "RetroRaster.cginc"
 sampler2D _MainTex,_Stone,_Trail;
 float4 _Haze;
 struct v2f { float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 screen:TEXCOORD2; };
 v2f vert(appdata_base v){
    v2f o;o.pos=RetroSnap(UnityObjectToClipPos(v.vertex));o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);o.screen=ComputeScreenPos(o.pos);return o;
 }
 fixed4 frag(v2f i):SV_Target{
    float3 w=i.world,n=normalize(i.normal);
    fixed3 broad=tex2D(_MainTex,w.xz/15).rgb;
    fixed3 crossgrain=tex2D(_MainTex,float2(w.z+w.x*.22,-w.x)/8.5).rgb;
    fixed3 sand=lerp(broad,crossgrain,.49);
    sand=lerp(sand,float3(.70,.44,.255),.43);
    float ridge=sin(dot(w.xz,float2(.082,.136)))+.5*sin(dot(w.xz,float2(-.154,.091)));
    float bedding=(w.y+.36*ridge)/5.0;
    fixed3 faceX=tex2D(_Stone,float2(w.z/12,bedding)).rgb;
    fixed3 faceZ=tex2D(_Stone,float2(w.x/12,bedding)).rgb;
    float faceWeight=abs(n.x)/(abs(n.x)+abs(n.z)+.001);
    fixed3 strata=lerp(faceZ,faceX,faceWeight);
    float steep=smoothstep(.045,.30,1-n.y);
    float altitude=smoothstep(5,16,w.y+ridge);
    float exposure=saturate((.80*steep+.28*altitude)*smoothstep(1.2,6.5,w.y+ridge));
    fixed3 surface=lerp(sand,lerp(strata,sand,.17),exposure);
    float north=abs(w.x-9*sin(max(0,abs(w.z)-40)*.049));
    float east=abs(w.z+64-7*sin(max(0,55-w.x)*.045));
    float track=(1-smoothstep(2.6,4.8,min(north,east)+ridge*.32))*(1-exposure);
    surface=lerp(surface,tex2D(_Trail,w.xz/9).rgb,track*.76);
    float3 facet=normalize(cross(ddy(w),ddx(w)));
    facet*=facet.y<0?-1:1;
    float light=.68+.40*dot(normalize(lerp(n,facet,.88)),normalize(float3(-.66,.72,-.42)));
    return fixed4(lerp(surface*light,_Haze.rgb,smoothstep(23,150,i.screen.w)*.88),1);
 }
 ENDCG
 } } }
