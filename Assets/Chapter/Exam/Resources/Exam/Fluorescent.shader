Shader "AfterClass/Fluorescent"
{
 Properties { _WindowWash("Sky",Float)=.32 _View("Viewmodel",Float)=0 _Wound("Ink",Float)=0 _Avatar("Dress",Float)=0 _Faces("Visible sides",Float)=2 }
 SubShader{
  Tags{"RenderType"="Opaque"}
  Pass {
   Cull [_Faces]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _View,_Wound,_Avatar,_WindowWash;
   float4 _ExamShot,_ExamSeal;
   float _ExamTime,_ExamLight,_ExamOffset;float4 _ExamLamp;
   struct Input {float4 vertex:POSITION;float3 normal:NORMAL;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
   struct Out {float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 c:TEXCOORD3;float3 local:TEXCOORD4;};
   Out vert(Input v){
    Out o;o.pos=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xyz;o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);o.c=v.color.rgb*v.color.rgb;o.uv=v.uv;return o;
   }
   float grain(float2 p){return frac(52.982*frac(dot(p,float2(.06711056,.00583715))))-.5;}
   float grid(float2 p,float border){
    float2 d=abs(frac(p+.5)-.5);
    // A grid axis can be constant on an entire screen quad (e.g. a pillar cap).
    float2 w=max(float2(.0001,.0001),fwidth(p));
    float2 a=saturate((d-border)/w);
    a=a*a*(3.-2.*a);
    return 1.-min(a.x,a.y);}
   float3 srgb(float3 x){
    #if defined(UNITY_COLORSPACE_GAMMA)
    return LinearToGammaSpace(x);
    #else
    return x;
    #endif
   }
   float4 frag(Out i):SV_Target{
    float3 n=normalize(i.n),p=i.p,D=_WorldSpaceCameraPos.xyz-p;
    float dist=length(D);float3 V=D/max(.001,dist);
    float f=i.uv.x;
    float3 paint=i.c;
    float3 flashDist=p-_ExamShot.xyz;
    float flash=_ExamShot.w/(.65+dot(flashDist,flashDist)*1.75);
    float2 fuv=floor(i.pos.xy);
    float grainy=grain(fuv);
    float3 col;
    if(_View>1.5){
     float ndl=saturate(dot(n,normalize(float3(-.57,.7,-.49))));
     return float4(srgb(paint*(.79+.42*ndl)+float3(.04,.031,.055)*pow(1-saturate(dot(n,V)),3.)),1);
    }
    if(_View>.5){
     float3 N=mul((float3x3)UNITY_MATRIX_V,n),R=reflect(-normalize(mul((float3x3)UNITY_MATRIX_V,V)),N);
     float NdotV=saturate(dot(n,V));
     float broad=saturate(dot(N,normalize(float3(-.52,.98,.28))));
     float fres=pow(1-NdotV,3.);
     float3 lobe=lerp(float3(.56,.7,.75),float3(1.18,1.09,.82),saturate(N.y*.7+.35));
     float steel=f<.5?1.:.16;
     float2 plane=i.local.xz+float2(.81,.33)*i.local.y;
     float patina=grain(floor(plane*float2(932.,346.)));
     float stripe=grain(floor(plane*float2(3200.,62.)));
     float scuff=smoothstep(.39,.491,stripe)*smoothstep(.32,.488,patina);
     paint*=1.+patina*.12+stripe*.071;
     paint+=scuff*.063*steel;
     float textile=.046*cos(plane.x*3310.)*cos(plane.y*3600.)*(1-smoothstep(.00024,.00089,length(fwidth(plane))));
     if(f>.5&&f<1.5)paint*=1.+textile;
     float brushed=grain(floor(plane*2600))*.019;
     float bevel=(pow(saturate(R.y*.85-R.x*.5),16.)*.42+pow(saturate(-R.x),13.)*.12+pow(saturate(R.x*.91+R.y*.4),12.)*.26)*steel;
     col=paint*lobe*(.44+broad*1.03)+lobe*(.004+fres*.076+bevel+brushed*steel);
     col*=lerp(.29+_WindowWash*1.34,_WindowWash,step(.5,f))*float3(.78,.92,1.061);
     col+=flash*float3(1,.4,.12)*(.05+paint)*saturate(-N.z+.32)*2.8;
     if(f>3.5)col=paint*3.3;
     return float4(srgb(max(.001,col+grainy*.0012)),1);
    }
    // Long fluorescent islands, occlusion at the wall foot and a blurred floor reflection.
    float X=abs(p.x),Y=p.y;
    float hall=1-smoothstep(2.62,3.34,X);
    float lx=lerp(abs(frac((X-3.1)/3.22)-.5)*3.22,X,hall);
    float lz=abs(frac(p.z/4.)-.5)*4.;
    float alt=.5+.5*cos(1.5707963*floor(p.z/4.));
    float fadeLight=1-.57*smoothstep(.78,1.,alt)*(.83+.17*sin(_ExamTime*2.4+p.z*.7));
    float pool=1./(1+.26*lx*lx+.48*lz*lz);
    float k=saturate(.49+.38*n.y+.105*n.z+.06*n.x);
    float wallOcc=1-.31*exp(-abs(X-2.78)*7.)*max(0,n.y);
    float foot=1-.53*exp(-max(Y,0.)*5.)-.29*exp(-abs(Y-3.56)*5.);
    float section=floor(p.z/12.)+_ExamOffset;
    float absoluteZ=p.z+12.*_ExamOffset;
    float3 warm=lerp(float3(1.35,1.14,.64),float3(.73,1.06,1.08),.5+.5*sin(absoluteZ*.392699+3.5));
    float island=pow(saturate(.5+.5*cos((absoluteZ-2.)*.392699)),3.);
    float intermittent=pow(saturate(.5+.5*cos((absoluteZ-6.)*.314159)),10.);
    float dip=smoothstep(.83,1.,sin(_ExamTime*2.7+sin(_ExamTime*4.31)));
    float outage=smoothstep(.15,.93,cos((absoluteZ-27.)*.1308997));
    float circuit=(1.-.62*island-.27*intermittent*dip)*(1.-.79*outage);
    fadeLight=lerp(.66+.34*fadeLight,1.,.64)*circuit;
    float3 indirect=float3(.025,.034,.037)*(.94-.74*outage);
    float3 light=indirect+warm*fadeLight*(.113+1.33*pool*pool)*(.18+k*.85)*_ExamLight;
    float3 spec=0;
    float lateral=min(abs(X-2.773),abs(X-9.854));
    float doorAO=1.-.22*exp(-lateral*2.01)-.15*exp(-lateral*9.);
    float ceilingAO=1.-.36*exp(-abs(Y-3.55)*3.6);
    wallOcc*=doorAO*(n.y>.66?1.:ceilingAO);
    float lampDot=saturate(dot(-V,_ExamLamp.xyz));
    float beam=smoothstep(.905,.99,lampDot);
    float lit=_ExamLamp.w*(.44*beam+.65*pow(lampDot,95.))*saturate(dot(V,n)+.09)/(1.+.013*dist*dist);
    light+=lit*float3(1.22,1.15,.94);
    
    if(f>.5&&f<1.5){
      float joint=grid(p.xz/float2(.8,.8),.002);
      float across=abs(frac((X-4.12)/1.968+.5)-.5)*1.968;
      float along=abs(frac((fmod(p.z+1200.,12.)-4.54)/1.77+.5)-.5)*1.77;
      float underDesk=(1-smoothstep(.30,.94,across))*(1-smoothstep(.25,.85,along));
      underDesk*=smoothstep(3.34,4.,X)*(1-smoothstep(8.15,8.87,X))*smoothstep(3.31,4.3,fmod(p.z+1200.,12.))*(1-smoothstep(10.11,11.45,fmod(p.z+1200.,12.)));
      paint*=1-.54*underDesk;
      paint*=1-.18*joint;
      paint*=.99+.044*grain(floor(p.xz/.8))+.055*grain(floor(p.xz*193));
      float3 mirror=reflect(-V,n);
      float2 hit=p.xz+mirror.xz*3.54/max(.05,mirror.y);
      float2 t=float2(abs(hit.x),abs(frac(hit.y*.25)-.5)*4);
      float spread=.075+dist*.067;
      float2 metric=max(float2(0,0),t-float2(.66,.115));
      float veil=exp(-dot(metric,metric)/max(.001,spread*spread));
      spec=warm*(.29*veil/(1+spread)+pow(1-saturate(dot(V,n)),5.)*.044)*hall*fadeLight;
    }else if(f>1.5&&f<2.5){
      float2 tile=(p.xz+float2(.3,0))/float2(.6,.6);
      paint*=1-.45*grid(tile,.009);
      paint*=1+.084*grain(floor(tile))+.10*grain(floor(p.xz*90));
      light+=warm*(.037+.87*exp(-1.44*(lx*lx+lz*lz)))*fadeLight;
    }else if(f>2.5&&f<3.5){
      paint*=1+.063*grain(floor((p.zz+p.xy)*86));
      paint*=1-.08*grid(float2((p.x+p.z)/1.5,1.43),.0017);
    }
    col=paint*light*wallOcc*foot+spec;
    float3 delta=p-_ExamSeal.xyz;
    col+=paint*float3(.85,.08,.03)*_ExamSeal.w/(1+dot(delta,delta)*1.45);
    col+=paint*float3(1,.48,.2)*flash*(.35+saturate(dot(n,normalize(-flashDist))));
    if(f>3.5)col=paint*(f>4.5?.79:(Y>3.24?3.6*circuit:2.86)*_ExamLight);
    // Shallow luminous haze in the air beneath the nearest fixtures.
    if (p.y>2.44 && hall>.01){
       float halo=exp(-3.7*abs(p.y-3.44)-2.3*max(0,lx-.72)-3.4*lz);
       col+=warm*halo*.11*fadeLight;
    }
    if(_Avatar>.5)col=paint*(.44+light*.49+.14*abs(n.y))+paint*flash*.31;
    col+=_Wound*float3(1.7,.44,.14);
    float mist=1-exp(-pow(dist*.041,1.84));
    col=lerp(col,unity_FogColor.rgb,mist);
    col+=grainy*.006;
    return float4(srgb(max(.0001,col)),1);
   }
   ENDCG
  }
 }
}