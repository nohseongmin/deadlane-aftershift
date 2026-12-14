Shader "Deadlane/ActorPaint" {
 Properties { _Pose("Motion phase, impact",Vector)=(0,0,0,0) }
 SubShader { Tags { "RenderType"="Opaque" } Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 #include "RetroRaster.cginc"
 UNITY_INSTANCING_BUFFER_START(Actor)
 UNITY_DEFINE_INSTANCED_PROP(float4,_Pose)
 UNITY_INSTANCING_BUFFER_END(Actor)
 float4 _Haze;
 struct Input {float4 vertex:POSITION;float3 normal:NORMAL;fixed4 color:COLOR;float2 joint:TEXCOORD0;float3 pivot:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Varying {float4 pos:SV_POSITION;fixed3 color:COLOR0;float depth:TEXCOORD0;};
 Varying vert(Input v){
     UNITY_SETUP_INSTANCE_ID(v);
     float4 pose=UNITY_ACCESS_INSTANCED_PROP(Actor,_Pose);
     float mode=v.joint.x, wave=sin(pose.x)*v.joint.y;
     float angle=mode<.5?0:mode<1.5?pose.x:mode<2.5?wave*.47:wave*.61;
     float s,c;sincos(angle,s,c);
     float2 p=v.vertex.yz-v.pivot.yz;
     v.vertex.yz=v.pivot.yz+float2(c*p.x-s*p.y,s*p.x+c*p.y);
     float2 n=v.normal.yz;v.normal.yz=float2(c*n.x-s*n.y,s*n.x+c*n.y);
     float3 normal=UnityObjectToWorldNormal(v.normal);
     float lighting=.71+.27*saturate(dot(normal,normalize(float3(-.52,.83,-.37))))+.07*saturate(normal.y);
     Varying o;float4 clip=UnityObjectToClipPos(v.vertex);o.pos=RetroSnap(clip);o.depth=clip.w;
     o.color=lerp(v.color.rgb*lighting,float3(1,.45,.27),pose.y*.56);
     return o;
 }
 fixed4 frag(Varying i):SV_Target{
     return fixed4(lerp(i.color,_Haze.rgb,smoothstep(32,155,i.depth)*.80),1);
 }
 ENDCG
 }} }
