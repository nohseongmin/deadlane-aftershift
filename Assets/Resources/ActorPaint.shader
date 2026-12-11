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
 #pragma multi_compile_local __ VEHICLE_SURFACE
 #pragma target 3.5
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
 #if defined(VEHICLE_SURFACE)
 Texture2D _MainTex;
 SamplerState vehicle_trilinear_clamp_sampler;
 SamplerState roof_trilinear_clamp_aniso4_sampler;
 #else
 sampler2D _MainTex;
 #endif
 float4 _MainTex_TexelSize;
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
     Varying o;float4 clip=UnityObjectToClipPos(v.vertex);o.depth=clip.w;
     #if defined(VEHICLE_SURFACE)
     o.pos=clip;
     #else
     o.pos=RetroSnap(clip);
     #endif
     o.color=fixed4(v.color.rgb,lighting);o.paint=float4(v.paint,pose.y);
     return o;
 }
 fixed4 frag(Varying i):SV_Target{
     float2 uv=i.paint.xy;
     const float2 islandGrid=float2(4,8);
     float coverage=saturate(i.paint.z);
     float rim=max(0,i.paint.z-1);
     if(rim>.001){
         float2 tile=floor(uv*islandGrid);
         float2 face=(uv*islandGrid-tile-.025)/.95;
         float2 radius=max(fwidth(face)*.5,.0001);
         float2 lo=max(0,face-radius),hi=min(1,face+radius);
         float2 inside=saturate((min(hi,1-rim)-max(lo,rim))/max(hi-lo,.0001));
         coverage=inside.x*inside.y;
         uv=(tile+.025+.95*saturate((face-rim)/(1-2*rim)))/islandGrid;
     }
     #if defined(VEHICLE_SURFACE)
     float2 dx=ddx(uv),dy=ddy(uv),texels=uv*_MainTex_TexelSize.zw;
     float2 inset=min(.42,(abs(dx)+abs(dy)+_MainTex_TexelSize.xy)*islandGrid*.5);
     // Retain hard painted pixels when magnified, integrate their footprint at oblique angles,
     // and keep the filtering footprint inside this pane of glass or body panel on the atlas.
     float2 width=fwidth(texels);
     float2 sampled=lerp((floor(texels)+.5)*_MainTex_TexelSize.xy,uv,smoothstep(.35,1.,max(width.x,width.y)));
     float2 island=floor(uv*islandGrid);
     sampled=(island+clamp(sampled*islandGrid-island,inset,1-inset))/islandGrid;
     fixed3 pigment;
     if(rim>.001){
         // One print covers the roof up to its silhouette. Grazing rays need to
         // integrate along the grain without smearing the stripes across the roof.
         float2 bounded=(island+clamp(uv*islandGrid-island,inset,1-inset))/islandGrid;
         fixed3 roofBase=_MainTex.SampleGrad(vehicle_trilinear_clamp_sampler,bounded,dx*1.35,dy*1.35).rgb;
         fixed3 stripe=_MainTex.SampleGrad(roof_trilinear_clamp_aniso4_sampler,bounded,dx*1.20,dy*1.20).rgb;
         pigment=lerp(roofBase,stripe,.20);
     }else pigment=_MainTex.SampleGrad(vehicle_trilinear_clamp_sampler,sampled,dx,dy).rgb;
     #else
     fixed3 pigment=tex2D(_MainTex,uv).rgb;
     #endif
     fixed3 surface=lerp(i.color.rgb,pigment,coverage)*i.color.a;
     surface=lerp(surface,float3(1,.45,.27),i.paint.w*.56);
     // Mark only the sedan's printed enamel in the opaque framebuffer. The
     // display can leave its pigments anchored to the car during an orbit.
     return fixed4(lerp(surface,_Haze.rgb,smoothstep(32,155,i.depth)*.80),rim>.001?.25:1);
 }
 ENDCG
 }} }
