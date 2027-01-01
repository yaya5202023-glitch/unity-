Shader "AfterClass/Night furniture"
{
 Properties {
    _MainTex("Grain",2D)="white"{}
    _Pane("Window placement",Vector)=(1,2.27,11.62,7)
    _Circuit("Lamp",Float)=1
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.5
  sampler2D _MainTex;
  float4 _Pane;
  half _Circuit,_ExamStorm;
  struct Input { float2 uv_MainTex; float4 color:COLOR; float3 worldPos; float3 worldNormal; };
  float hash(float2 p){ return frac(52.982*frac(dot(p,float2(.06711056,.00583715)))); }
  float inkLine(float x,float w,float aa){return 1-smoothstep(w,w+max(.0001,aa),abs(x));}
  half3 paper(float2 u,float seed){
    // Ink on a single sheet. Fade individual strokes before they alias.
    float2 aa=fwidth(u);
    float2 v=u*float2(26,32);
    float2 cell=floor(v);
    float2 q=frac(v);
    float row=hash(float2(cell.y,seed));
    float ink=hash(cell+seed);
    float vertical=inkLine(u.x-.076,.0016,aa.x);
    float bounds=step(.119,u.x)*step(u.x,.932)*step(.107,u.y)*step(u.y,.791);
    float type=inkLine(q.y-.48,.132,aa.y*21)*step(.17,q.x)*step(q.x,.85)*step(.14,ink);
    type*=step(u.x,.64+row*.36)*step(.32,row)*bounds;
    float rules=inkLine(q.y-.91,.027,aa.y*17)*bounds;
    float box=inkLine(abs(u.x-.531)-.405,.0017,aa.x)*step(.108,u.y)*step(u.y,.805);
    box+=inkLine(abs(u.y-.455)-.35,.0013,aa.y)*step(.126,u.x)*step(u.x,.938);
    float group=step(.12,u.x)*step(u.x,.92)*inkLine(u.y-.848,.006,aa.y);
    float header=inkLine(u.y-.909,.021,aa.y)*inkLine(u.x-.51,.18,aa.x)*step(.24,frac(21*u.x));
    float dist=length((u-float2(.8,.74))*float2(.707,1));
    float stamp=inkLine(dist-.047,.003,aa.y)+inkLine(dist-.038,.001,aa.y);
    float detail=1-smoothstep(.012,.068,aa.x+aa.y);
    float broad=step(.15,u.x)*step(u.x,.882)*step(.14,u.y)*step(u.y,.76);
    float print=detail*(.65*type+.64*rules+.54*box+.76*header)+(1-detail)*(.086*bounds+.21*header+.26*broad*step(.64,frac(u.y*11))*step(aa.y,.052));
    half3 c=half3(.765,.766,.712)*(1-saturate(print));
    return lerp(c,half3(.32,.08,.062),saturate(detail*(vertical*.47+stamp*.7)+group*.55));
  }
  void surf(Input i,inout SurfaceOutputStandard o){
    float3 p=i.worldPos;
    float2 uv=i.uv_MainTex;
    float side=p.x*_Pane.x;
    float z=frac(p.z/12)*12;
    half ceiling=1-step(.7,i.color.a);
    half sheet=1-step(.1,i.color.a);
    float3 n=normalize(i.worldNormal);
    float seed=floor(abs(p.x)*.75)+floor(p.z*.25)*7;
    float noise=hash(floor(uv*636));
    float grime=hash(floor(uv*91));
    float kick=1-.51*exp(-max(0,p.y)*6);
    float wall=1-.21*exp(-abs(abs(p.x)-2.79)*6);
    float panel=(.5+.5*cos(10.472*p.x))*(.5+.5*cos(10.472*(p.z-.026)));
    half3 surface=i.color.rgb*(.886+noise*.087+grime*.042+ceiling*.1*panel);
    UNITY_BRANCH if(sheet>.5)surface=paper(uv,seed);
    o.Albedo=surface*kick*wall;
    o.Occlusion=kick*wall;
    o.Smoothness=lerp(.29+.08*noise,.146,max(sheet,ceiling));
    o.Metallic=.041*(1-sheet);
    // Low indirect light limited to the wall and ceiling near a lit fitting or pane.
    float pane=smoothstep(_Pane.y-2.85,_Pane.y+.4,z)*(1-smoothstep(_Pane.z-.46,_Pane.z+2.92,z));
    float window=pane*saturate(1-(side+2.84)*.135)*(.68+.32*saturate(-n.x*_Pane.x));
    float lampZ=abs(frac(z/4)-.5)*4;
    float dx=min(abs(side-4.71),abs(side-7.93));
    float room=exp(-.177*dx*dx-.225*lampZ*lampZ)*smoothstep(.4,3.16,side);
    float corridor=exp(-.39*side*side-.61*(z-6)*(z-6))*step(.5,fmod(_Pane.w,2.));
    float lit=_Circuit*(room+corridor);
    float bounce=(.046+.123*smoothstep(2.42,3.65,p.y))*lit;
    float pool=exp(-.385*abs(side-2.71)-.47*abs(z-2.46));
    bounce+=.033*pool*_Circuit;
    o.Emission=o.Albedo*(half3(.48,.69,1)*window*(.096+.181*_ExamStorm)+half3(.75,.89,1)*bounce);
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
