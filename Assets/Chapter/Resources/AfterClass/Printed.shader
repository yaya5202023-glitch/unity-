Shader "AfterClass/Printed"
{
 Properties
 {
  _MainTex ("Paper or paint",2D)="white"{}
  _Light ("Internal light",Float)=0
  _UnderNote ("Slip under rankings",Float)=0
  _Pigment ("Pigment",Color)=(1,1,1,1)
  _Gloss ("Finish",Range(0,1))=.21
  _Metallic ("Metal",Range(0,1))=.018
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  sampler2D _MainTex;
  half _UnderNote,_Light,_Gloss,_Metallic;half4 _Pigment;
  struct Input { float2 uv_MainTex;float4 color:COLOR;float facing:VFACE; };
  void surf(Input IN,inout SurfaceOutputStandard o)
  {
   float2 uv=IN.uv_MainTex;
   // Slots 22 and 18 belong to the same atlas row.
   if(_UnderNote>.5 && uv.x>.625 && uv.x<.75 && uv.y>.625 && uv.y<.75) uv.x-=.5;
   half3 rgb=tex2D(_MainTex,uv).rgb*IN.color.rgb*_Pigment.rgb;
   o.Albedo=rgb;o.Emission=rgb*(_Light+.065);
   o.Normal=float3(0,0,IN.facing<0?-1:1);
   o.Smoothness=_Gloss;o.Metallic=_Metallic;o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
