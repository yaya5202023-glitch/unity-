Shader "AfterClass/Wet stone"
{
 Properties {
   _MainTex("Aggregate",2D)="white"{}
   _NormalTex("Normal",2D)="bump"{}
   _ORM("Occlusion and roughness",2D)="white"{}
   _Mirror("Planar reflection",2D)="black"{}
   _Surge("Lightning",Float)=0
   _Pane("Window",Vector)=(1,2.27,11.62,7)
   _Circuit("Lamp",Float)=1
 }
 SubShader{
  Tags{"Queue"="Geometry" "RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows addshadow
  sampler2D _MainTex,_NormalTex,_ORM,_Mirror;
  half _Surge,_Circuit;float4 _Pane;
  struct Input{float2 uv_MainTex;float3 worldPos;float4 screenPos;float3 viewDir;};
  void surf(Input i,inout SurfaceOutputStandard o){
    float2 uv=i.uv_MainTex;
    float2 p=i.worldPos.xz;
    half3 tile=tex2Dbias(_MainTex,float4(uv,0,.29)).rgb;
    half3 base=tex2Dbias(_MainTex,float4(uv,0,1.45)).rgb;
    tile=lerp(tile,base,.34);
    half3 arm=tex2D(_ORM,uv).rgb;
    half3 bump=tex2D(_NormalTex,uv).rgb*2-1;
    half rough=tex2D(_ORM,uv*.43+float2(.273,.651)).g;
    half2 grain=tex2D(_MainTex,uv*.38+float2(.4,.73)).rg;
    float2 lineDist=abs(frac((p+.0005)/.8+.5)-.5)*.8;
    float seam=1-smoothstep(.001,.004+min(.02,fwidth(p.y)*.6),min(lineDist.x,lineDist.y));
    float hall=1-smoothstep(2.73,2.98,abs(p.x));
    half pool=smoothstep(.26,.65,grain.x*.54+(1-rough)*.79+.115*bump.x+.084*sin(p.y*2.65+p.x));
    half stains=tex2D(_MainTex,uv*.64+float2(.331,.171)).r;
    pool*=smoothstep(.18,.45,stains+.1*bump.x+.05*sin(p.y*4.2+p.x*2.1));
    float sx=p.x*_Pane.x;
    float z=frac(p.y/12)*12;
    float reach=max(0,sx+2.82);
    float projected=z-reach*.37;
    float width=max(.01,_Pane.z-_Pane.y);
    float panes=(projected-_Pane.y)/width;
    float aperture=smoothstep(0,.033,panes)*(1-smoothstep(.972,1,panes));
    float frame=abs(frac(panes*_Pane.w+.5)-.5);
    float bands=smoothstep(.016,.05+.036*reach,frame);
    float sky=aperture*(.065+.935*bands)*(1-smoothstep(1.35,5.84,reach));
    float doorway=1-smoothstep(.73,1.25+.085*abs(sx-2.8),abs(z-2.48+.16*(sx-2.8)));
    float slit=doorway*exp(-.56*abs(sx-2.8))*_Circuit;
    half wet=lerp(.018,.19+.65*pool+.16*aperture,hall);
    float3 eye=normalize(_WorldSpaceCameraPos-i.worldPos);
    half fresnel=pow(saturate(1-abs(eye.y)),2.5);
    float2 project=i.screenPos.xy/max(.0001,i.screenPos.w);
    float2 ripple=(bump.xy*.073+(tile.rg-tile.gb)*.044+float2(.001,.0027)*sin(p.y*91+p.x*4.8+tile.r*32))*(1.18-.66*pool);
    float2 sampleUV=project+ripple;
    float2 blur=float2(.0015,.0042)*(1.33-.91*pool);
    half3 reflected=tex2D(_Mirror,sampleUV).rgb*.36;
    reflected+=.16*(tex2D(_Mirror,sampleUV+blur).rgb+tex2D(_Mirror,sampleUV-blur).rgb
          +tex2D(_Mirror,sampleUV+blur*float2(-1,1)).rgb+tex2D(_Mirror,sampleUV+blur*float2(1,-1)).rgb);
    half edge=saturate(1-abs(abs(p.x)-2.78)*3);
    half ao=arm.r*(1-.38*seam)*(1-.26*edge);
    o.Albedo=tile*half3(.586,.718,.836)*ao*(1-.36*wet);
    o.Normal=normalize(half3(bump.xy*(.7-.46*wet),1));
    o.Metallic=.015;
    o.Smoothness=saturate(.34+.6*wet-.08*arm.g-.19*seam);
    o.Occlusion=ao;
    half3 spill=half3(.46,.7,1)*sky*(.20+.39*_Surge)+half3(.84,.914,1)*slit*.179;
    o.Emission=reflected*(.104+.77*fresnel)*wet*(1-.52*seam)+tile*spill*ao;
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
