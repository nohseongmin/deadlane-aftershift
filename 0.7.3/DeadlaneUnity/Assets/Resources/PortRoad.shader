Shader "Deadlane/PortRoad" {
 Properties { _MainTex("Asphalt",2D)="white"{} }
 SubShader {Tags{"Queue"="Geometry" "RenderType"="Opaque"} Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Cell;float4 _Haze;
 struct v2f{float4 pos:SV_POSITION;float2 road:TEXCOORD0;float depth:TEXCOORD1;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.road=mul(unity_ObjectToWorld,v.vertex).xz;o.depth=o.pos.w;return o;}
 fixed4 frag(v2f i):SV_Target{
    float2 w=i.road;
    float2 block=abs(frac(w/_Cell+.5)-.5)*_Cell;
    float lane=min(block.x,block.y), along=max(block.x,block.y);
    float3 asphalt=tex2D(_MainTex,frac(w/6.0)).rgb;
    float sidewalk=step(6.0,lane);
    float seam=step(.95,max(frac(w.x/2.4),frac(w.y/2.4)));
    float3 c=lerp(asphalt,asphalt*1.16+float3(.08,.065,.055)-seam*.06,sidewalk);
    float paint=1-smoothstep(.07,.15,abs(lane-.13));
    float dash=step(.48,frac(along/5.0))*step(6.6,along);
    c=lerp(c,float3(.80,.60,.25),paint*dash*.83);
    c=lerp(c,float3(.58,.58,.54),(1-smoothstep(.04,.12,abs(lane-5.3)))*step(6.5,along)*.76);
    return fixed4(lerp(c,_Haze.rgb,smoothstep(27,155,i.depth)*.88),1);
 }
 ENDCG
 }}}