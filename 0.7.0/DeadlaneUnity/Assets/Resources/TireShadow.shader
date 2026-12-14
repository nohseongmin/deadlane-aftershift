Shader "Deadlane/TireShadow" {
 SubShader { Tags {"Queue"="Transparent-30" "RenderType"="Transparent"}
 Cull Off ZWrite Off Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "RetroRaster.cginc"
 struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
 struct Output { float4 vertex:SV_POSITION; fixed4 color:COLOR0; };
 Output vert(Input v){Output o;o.vertex=RetroSnap(UnityObjectToClipPos(v.vertex));o.color=v.color;return o;}
 fixed4 frag(Output i):SV_Target{return i.color;}
 ENDCG
 } } }

