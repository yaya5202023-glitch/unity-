Shader "Hidden/AfterClass/Contour"
{
 SubShader
 {
  Pass
  {
   Cull Off ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION; float depth:TEXCOORD0;};
   v2f vert(appdata_base v){
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.depth=-UnityObjectToViewPos(v.vertex).z;
    return o;
   }
   float4 frag(v2f i):SV_Target{
    return float4(1,saturate(i.depth*.125),0,1);
   }
   ENDCG
  }
 }
}
