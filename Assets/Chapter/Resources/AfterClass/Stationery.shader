Shader "AfterClass/September stationery"
{
 Properties {
  _MainTex ("Printed matter",2D)="white"{}
  _Weave ("Canvas",2D)="gray"{}
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  sampler2D _MainTex,_Weave;
  struct Input { float2 uv_MainTex;float3 worldPos;float4 color:COLOR; };
  void surf(Input i,inout SurfaceOutputStandard o){
    // Alpha stores a per-face finish index. Printed faces have their own UV islands.
    half kind=floor(i.color.a*5.+.5);
    half cloth=1.-step(.5,abs(kind-1.));
    half metal=1.-step(.5,abs(kind-2.));
    half lacquer=1.-step(.5,abs(kind-3.));
    half label=step(4.5,kind);
    half3 pigment=i.color.rgb;
    #if !defined(UNITY_COLORSPACE_GAMMA)
    pigment=GammaToLinearSpace(pigment);
    #endif
    half3 ink=tex2D(_MainTex,i.uv_MainTex).rgb;
    float2 st=(i.worldPos.xz+float2(.23,.89)*i.worldPos.y)*8.2;
    half twill=tex2D(_Weave,st).g;
    half3 c=lerp(pigment,ink,label);
    half textureWeight=cloth+.18*label;
    c*=1.+textureWeight*(twill-.38)*.44;
    o.Albedo=c;
    o.Metallic=.012+.76*metal;
    o.Smoothness=clamp(.24+.49*metal+.46*lacquer-.11*cloth+.095*label
                      +textureWeight*(twill-.5)*.14,.08,.88);
    o.Emission=c*.032;
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
