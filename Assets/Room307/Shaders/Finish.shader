Shader "Hidden/Room307/Silver"
{
 Properties { _MainTex("Source",2D)="white"{} _Cool("Cold grade",Range(0,1))=.72 _Exposure("Exposure",Float)=1.05 }
 SubShader
 {
  Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Mask,_Soft;
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   float _Highlight,_Study,_Fixed,_SchoolFilm;
   float _Cool,_Exposure,_ChapterStage,_WakeBlur;
   float4 _MainTex_TexelSize;
   float _Title,_TitleTime,_FocusDistance;
   float speckHash(float2 p){return frac(52.982*frac(dot(p,float2(.06711056,.00583715))));}
   float titleDust(float2 st,float t)
   {
    float2 grid=floor(st);
    float n=speckHash(grid*8.3);
    float2 drift=.32*float2(sin(5.1*n+t*.48),cos(t*.52+n*11.));
    float dist=length(frac(st)-.5-drift);
    float glow=1.-smoothstep(.001,.009+.031*n,dist);
    return glow*smoothstep(.2,.65,n)*(.52+.46*sin(12.*n+t*.81));
   }
   float4 frag(v2f_img i):SV_Target
   {
    float2 pt=i.uv;
    float3 x=max(0.,tex2D(_MainTex,pt).rgb);
    UNITY_BRANCH if(_Title>.5){
     // Keep the fold on the desk in focus. Reject foreground samples on depth edges.
     float2 duv=pt;
     #if UNITY_UV_STARTS_AT_TOP
     if(_MainTex_TexelSize.y<0)duv.y=1.-duv.y;
     #endif
     float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,duv));
     float tall=step(_ScreenParams.x,_ScreenParams.y);
     float coc=saturate(abs(1.-_FocusDistance/max(.1,z))-.15);
     float2 blurR=float2(_ScreenParams.y/_ScreenParams.x,1.)*(.00035+coc*.012)*(1.-tall*.24);
     float seed=speckHash(duv*_ScreenParams.xy)*6.283185;
     float3 acc=x;
     float weights=1.;
     for(int j=0;j<18;j++){
      float ang=seed+j*2.39996;
      float2 delta=float2(cos(ang),sin(ang))*blurR*sqrt((float(j)+.5)/18.);
      float2 sampleUv=pt+delta;
      #if UNITY_UV_STARTS_AT_TOP
      if(_MainTex_TexelSize.y<0)delta.y=-delta.y;
      #endif
      float alt=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,duv+delta));
      float ratio=lerp(.12,1.,smoothstep(-.28,0.,alt-min(z,_FocusDistance)));
      acc+=tex2D(_MainTex,sampleUv).rgb*ratio;
      weights+=ratio;
     }
     x=acc/weights;
    }
    // Keep the projection fixed. Hand-held objects and type are composited afterwards.
    float3 diffusion=0.;
    if(_Study>.001||_SchoolFilm>.5){
     diffusion=tex2D(_Soft,pt).rgb;
     x=lerp(x,diffusion,_Study);
    }
    if(_WakeBlur>.001){
     float2 stepUV=_MainTex_TexelSize.xy*_WakeBlur*6.5;
     float3 soft=tex2D(_MainTex,i.uv+stepUV).rgb+tex2D(_MainTex,i.uv-stepUV).rgb;
     soft+=tex2D(_MainTex,i.uv+stepUV*float2(-1,1)).rgb+tex2D(_MainTex,i.uv+stepUV*float2(1,-1)).rgb;
     x=lerp(x,soft*.25,saturate(_WakeBlur*.9));
    }
    #if defined(UNITY_COLORSPACE_GAMMA)
    x=GammaToLinearSpace(x);
    diffusion=GammaToLinearSpace(diffusion);
    #endif
    const float3 luma=float3(.2126,.7152,.0722);
    if(_SchoolFilm>.5){
     float softY=dot(diffusion,luma);
     float y=dot(x,luma);
     // Resolve a small amount of veiling light only around bright windows.
     float3 glow=diffusion/max(.001,softY)*smoothstep(.7,2.8,softY);
     float detail=clamp(y-softY,-.06,.06)*.086*(1.-_Study)*(1.-_Title);
     x=max(0.,x+detail*smoothstep(.035,.25,y)+min(glow,1.5)*.018);
    }
    x*=_Exposure*lerp(float3(1,1,1),float3(.758,.935,1.145),_Cool);
    float3 grey=dot(x,float3(.2126,.7152,.0722)).xxx;
    x=lerp(grey,x,1.-.1*_Cool-.50*smoothstep(1.,2.,_ChapterStage));
    if(_SchoolFilm>.5){
     // Blend an RGB shoulder with a luminance-preserving curve for window light.
     float y=max(.00001,dot(x,luma));
     float highlights=smoothstep(.46,2.1,y);
     float shade=1.-smoothstep(.018,.38,y);
     x*=lerp(float3(1.,1.,1.),float3(.95,1.008,1.052),shade);
     x*=lerp(float3(1.,1.,1.),float3(1.037,1.006,.955),highlights*(1.-.69*_Cool));
     float3 roll=x*(2.08*x+.059)/(2.16*x*x+.735*x+.172);
     float3 keep=x*(2.08*y+.059)/(2.16*y*y+.735*y+.172);
     x=lerp(roll,keep,.29*(1.-highlights));
     float grain=speckHash(floor(pt*_ScreenParams.xy))-.5;
     x=saturate(x+float3(.003,.0045,.0063)*shade+grain*.008*sqrt(saturate(x.g))*(1.-_Title));
    }else x=saturate((x*(2.12*x+.038))/(x*(2.05*x+.692)+.179));
    float2 d=i.uv-.5;
    x*=1-lerp(.335,.246,_SchoolFilm)*dot(d,d);
    #if defined(UNITY_COLORSPACE_GAMMA)
    x=LinearToGammaSpace(x);
    #endif
    if(_Study>.001){
     float rim=smoothstep(.14,.75,length(d*float2(1.,1.14)));
     float3 shade=x*float3(.57,.65,.72)*(.85-.42*rim)+float3(.004,.009,.013);
     x=lerp(x,shade,_Study*lerp(1.,.48,_SchoolFilm));
    }
    UNITY_BRANCH if(_Title>.5){
     float2 v=i.uv;
     #if UNITY_UV_STARTS_AT_TOP
     if(_MainTex_TexelSize.y<0)v.y=1.-v.y;
     #endif
     #if !defined(UNITY_COLORSPACE_GAMMA)
     x=LinearToGammaSpace(x);
     #endif
     float t=_TitleTime;
     float portrait=step(_ScreenParams.x,_ScreenParams.y);
     float daylight=.52+.34*sin(.37*t)+.14*sin(.83*t);
     float w=saturate(1.13-v.x*.93);
     float ray=v.x*.98+v.y*.52;
     float beam=.55+.17*cos(ray*22.+.7*sin(t*.41))+.13*cos(ray*37.+t*.28)+.08*sin(ray*79.+.2*sin(t*.73));
     float gleam=w*w*w*smoothstep(.14,.96,v.y);
     x*=float3(1.04,1.014,.985)*(.995+.045*daylight);
     float shade=1.-smoothstep(.14,.86,dot(x,float3(.21,.72,.07)));
     x=x*lerp(float3(1.03,1.017,1.),float3(.65,.84,.97),shade)+float3(.023,.064,.087)*shade;
     x+=float3(1.,.866,.55)*gleam*beam*(.22+.06*daylight);
     float2 dustUv=float2(v.x*_ScreenParams.x/_ScreenParams.y,v.y);
     float dust=titleDust(dustUv*9.,t)+.52*titleDust(dustUv*14.1+11.,t*1.34);
     x+=float3(1.,.853,.55)*(.13+.46*gleam)*dust;
     float fall=lerp(smoothstep(.26,.88,v.x)*(.48+.31*v.y),smoothstep(.42,.95,v.y)*.81,portrait);
     x=lerp(x,float3(.024,.091,.143),fall*.75);
     x*=1.-.48*dot(v-.5,v-.5);
     x=lerp(float3(.014,.057,.094),x,.48+.52*smoothstep(-.04,.32,v.y));
     x+=(speckHash(floor(v*_ScreenParams.xy))-.5)*.009;
     #if !defined(UNITY_COLORSPACE_GAMMA)
     x=GammaToLinearSpace(saturate(x));
     #endif
    }
    if(_Highlight>.5){
     float2 uv=i.uv;
     #if UNITY_UV_STARTS_AT_TOP
     if(_MainTex_TexelSize.y<0)uv.y=1-uv.y;
     #endif
     float2 stepUV=abs(_MainTex_TexelSize.xy)*max(1.,_ScreenParams.y/815.);
     float seen=tex2D(_Mask,uv).r,inside=0,halo=0;
     float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
     for(int j=0;j<12;j++){
      float a=j*.523599;
      float2 delta=stepUV*float2(cos(a),sin(a));
      float2 nearMask=tex2D(_Mask,uv+delta).rg,farMask=tex2D(_Mask,uv+delta*2.28).rg;
      inside+=nearMask.x*step(nearMask.y*8.,z+.12);
      halo+=farMask.x*step(farMask.y*8.,z+.12);
     }
     float rim=saturate(inside*.37);
     float alpha=saturate(rim*.54+min(halo*.017,.11))*(1.-seen)*(.92+.07*sin(_Time.y*2.48));
     x=lerp(x,lerp(float3(1.,.69,.36),float3(1.,.964,.805),rim),alpha);
    }
    return float4(x,1);
   }
   ENDCG
  }
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment reduce
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Spread;
   half4 reduce(v2f_img i):SV_Target {
     float2 d=_Spread.xy,b=d*float2(-1,1);
     return .25h*(tex2D(_MainTex,i.uv+d)+tex2D(_MainTex,i.uv-d)
                  +tex2D(_MainTex,i.uv+b)+tex2D(_MainTex,i.uv-b));
   }
   ENDCG
  }
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment soften
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Spread;
   half4 soften(v2f_img i):SV_Target {
     float2 a=_Spread.xy*1.384615,b=_Spread.xy*3.230769;
     return tex2D(_MainTex,i.uv)*.227027h+
       (tex2D(_MainTex,i.uv+a)+tex2D(_MainTex,i.uv-a))*.316216h+
       (tex2D(_MainTex,i.uv+b)+tex2D(_MainTex,i.uv-b))*.070270h;
   }
   ENDCG
  }
 }
}
