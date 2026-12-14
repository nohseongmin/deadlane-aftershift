Shader "Deadlane/ActorPaint" {
 Properties { _MainTex("Painted actor islands",2D)="white" {} _Pose("Motion phase, impact",Vector)=(0,0,0,0)
 _WheelTravel("Suspension",Vector)=(0,0,0,0)
 _LeftFoot("Left ankle",Vector)=(0,0,0,0) _RightFoot("Right ankle",Vector)=(0,0,0,0)
 _LeftKnee("Left knee",Vector)=(0,0,0,0) _RightKnee("Right knee",Vector)=(0,0,0,0)
 _LeftSole("Left sole attitude",Vector)=(0,0,0,1) _RightSole("Right sole attitude",Vector)=(0,0,0,1)
 _Weight("Weight transfer",Vector)=(0,0,0,0) }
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
 UNITY_DEFINE_INSTANCED_PROP(float4,_WheelTravel)
 UNITY_DEFINE_INSTANCED_PROP(float4,_LeftFoot)
 UNITY_DEFINE_INSTANCED_PROP(float4,_RightFoot)
 UNITY_DEFINE_INSTANCED_PROP(float4,_LeftKnee)
 UNITY_DEFINE_INSTANCED_PROP(float4,_RightKnee)
 UNITY_DEFINE_INSTANCED_PROP(float4,_LeftSole)
 UNITY_DEFINE_INSTANCED_PROP(float4,_RightSole)
 UNITY_DEFINE_INSTANCED_PROP(float4,_Weight)
 UNITY_INSTANCING_BUFFER_END(Actor)
 float4 _Haze;
 sampler2D _MainTex;
 struct Input {float4 vertex:POSITION;float3 normal:NORMAL;fixed4 color:COLOR;float2 joint:TEXCOORD0;float3 pivot:TEXCOORD1;float3 tip:TEXCOORD2;float3 paint:TEXCOORD3;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Varying {float4 pos:SV_POSITION;fixed4 color:COLOR0;float depth:TEXCOORD0;float4 paint:TEXCOORD1;};
 float2 turn(float2 v,float angle){float s,c;sincos(angle,s,c);return float2(c*v.x-s*v.y,s*v.x+c*v.y);}
 float3 spin(float4 q,float3 v){return v+2*cross(q.xyz,cross(q.xyz,v)+q.w*v);}
 float3 alignBone(float3 v,float3 axis,float3 target){
     float3 k=cross(axis,target);
     return v+cross(k,v)+cross(k,cross(k,v))/max(.03,1+dot(axis,target));
 }
 Varying vert(Input v){
     UNITY_SETUP_INSTANCE_ID(v);
     float4 pose=UNITY_ACCESS_INSTANCED_PROP(Actor,_Pose);
     float mode=v.joint.x;
     if(pose.z<.5){
         if(mode>.5){
             v.vertex.yz=v.pivot.yz+turn(v.vertex.yz-v.pivot.yz,pose.x);
             v.normal.yz=turn(v.normal.yz,pose.x);
             float4 travel=UNITY_ACCESS_INSTANCED_PROP(Actor,_WheelTravel);
             v.vertex.y+=v.pivot.z>0?(v.pivot.x<0?travel.x:travel.y):(v.pivot.x<0?travel.z:travel.w);
         }
     }else{
         float3 shift=UNITY_ACCESS_INSTANCED_PROP(Actor,_Weight).xyz;
         if(mode<2.5){
             float angle=mode>1.5?pose.x*v.joint.y*.55:0;
             v.vertex.yz=v.pivot.yz+turn(v.vertex.yz-v.pivot.yz,angle);
             v.normal.yz=turn(v.normal.yz,angle);
             v.vertex.xyz+=shift;
         }else{
             float4 ankle=v.joint.y<0?UNITY_ACCESS_INSTANCED_PROP(Actor,_LeftFoot):UNITY_ACCESS_INSTANCED_PROP(Actor,_RightFoot);
             float3 knee=v.joint.y<0?UNITY_ACCESS_INSTANCED_PROP(Actor,_LeftKnee).xyz:UNITY_ACCESS_INSTANCED_PROP(Actor,_RightKnee).xyz;
             if(mode>5.5){
                 float4 rotation=v.joint.y<0?UNITY_ACCESS_INSTANCED_PROP(Actor,_LeftSole):UNITY_ACCESS_INSTANCED_PROP(Actor,_RightSole);
                 v.vertex.xyz=ankle.xyz+spin(rotation,v.vertex.xyz-v.pivot);
                 v.normal=spin(rotation,v.normal);
             }else{
                 float3 start=mode<3.5?v.pivot+shift:knee;
                 float3 tip=mode<3.5?knee:ankle.xyz;
                 float3 bone=v.tip-v.pivot;
                 float u=dot(v.vertex.xyz-v.pivot,bone)/max(.0001,dot(bone,bone));
                 float3 axis=normalize(bone),target=normalize(tip-start);
                 float3 off=v.vertex.xyz-(v.pivot+u*bone);
                 v.vertex.xyz=lerp(start,tip,u)+alignBone(off,axis,target);
                 v.normal=alignBone(v.normal,axis,target);
             }
         }
     }
     float3 normal=UnityObjectToWorldNormal(v.normal);
     float lighting=.71+.27*saturate(dot(normal,normalize(float3(-.52,.83,-.37))))+.07*saturate(normal.y);
     Varying o;float4 clip=UnityObjectToClipPos(v.vertex);o.pos=RetroSnap(clip);o.depth=clip.w;
     o.color=fixed4(v.color.rgb,lighting);o.paint=float4(v.paint,pose.y);
     return o;
 }
 fixed4 frag(Varying i):SV_Target{
     fixed3 surface=lerp(i.color.rgb,tex2D(_MainTex,i.paint.xy).rgb,i.paint.z)*i.color.a;
     surface=lerp(surface,float3(1,.45,.27),i.paint.w*.56);
     return fixed4(lerp(surface,_Haze.rgb,smoothstep(32,155,i.depth)*.80),1);
 }
 ENDCG
 }} }
