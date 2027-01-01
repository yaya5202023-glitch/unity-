Shader "Room307/Pendulum"
{
 Properties { _Angle ("Phase", Float) = 0 _Drop ("Roll",Range(0,1)) = 1 _Length ("Length", Float) = 1 }
 SubShader
 {
  Tags { "RenderType"="Opaque" }
  Cull Off ZWrite On
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct v2f{ float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   float _Angle,_Drop,_Length;
   v2f vert(appdata_base v)
   {
    v2f o;
    float4 p=v.vertex;
    p.y*=_Drop;
    o.pos=UnityObjectToClipPos(p);
    o.uv=float2(v.texcoord.x,1.-(1.-v.texcoord.y)*_Drop);
    return o;
   }
   float ink(float dist,float radius,float aa){return 1.-smoothstep(radius-aa,radius+aa,dist);}
   float seg(float2 p,float2 a,float2 b){
    float2 v=b-a;
    return length(p-a-v*saturate(dot(p-a,v)/max(.00001,dot(v,v))));
   }
   float4 frag(v2f i):SV_Target
   {
    float2 p=i.uv*float2(2.25,1.);
    float aa=clamp(length(fwidth(p))*.54,.0007,.025);
    float3 ice=float3(.54,1.18,1.47),gold=float3(1.66,.82,.29);
    float3 film=float3(.021,.075,.121);
    float2 g=abs(frac((p-float2(.485,.5))*10.+.5)-.5)*.1;
    film+=float3(.026,.043,.045)*ink(min(g.x,g.y),.0009,aa);
    float2 pin=float2(.485,.841);
    float a=.155*sin(_Angle);
    float len=.445*_Length;
    float2 bob=pin+len*float2(sin(a),-cos(a));
    film+=ice*.33*ink(seg(p,pin,float2(pin.x,.13)),.0019,aa);
    film+=ice*.78*ink(seg(p,pin,bob),.004,aa);
    film+=ice*ink(seg(p,float2(.305,.85),float2(.665,.85)),.012,aa);
    film+=gold*(ink(length(p-bob),.043,aa)+.19*exp(-110.*dot(p-bob,p-bob)));
    float2 origin=float2(.927,.5);
    float w=1.145;
    float x=(p.x-origin.x)/w;
    float arg=_Angle-12.56637*x;
    float wave=.5+.243*sin(arg);
    float slope=2.667*cos(arg);
    float mask=step(0.,x)*step(x,1.);
    film+=ice*.47*ink(seg(p,float2(origin.x,.149),float2(origin.x,.851)),.0024,aa);
    film+=ice*.47*ink(seg(p,origin,origin+float2(w,0.)),.0024,aa);
    film+=ice*ink(abs(p.y-wave)*rsqrt(1.+slope*slope),.0055,aa)*(1.-saturate(x)*.53)*mask;
    film+=gold*ink(length(p-(origin+float2(0,.243*sin(_Angle)))),.021,aa);
    float border=min(min(p.x,2.25-p.x),min(1.-p.y,p.y-(1.-_Drop)));
    float3 col=lerp(float3(.018,.024,.032),lerp(float3(.39,.45,.49),film,smoothstep(.61,.97,_Drop)),smoothstep(.016,.021,border));
    #if defined(UNITY_COLORSPACE_GAMMA)
    col=LinearToGammaSpace(col);
    #endif
    return float4(col,1.);
   }
   ENDCG
  }
 }
}
