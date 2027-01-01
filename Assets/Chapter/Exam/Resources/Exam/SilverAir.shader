Shader "Hidden/AfterClass/SilverAir"
{
 Properties{_MainTex("World",2D)="black"{} _SoftLight("Glow",2D)="black"{} _Low("Pressure",Float)=0}
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex,_SoftLight;
  float4 _MainTex_TexelSize,_Stride;
  float _Low,_ExamTime;
  half4 source(v2f_img i):SV_Target{
    float2 s=_MainTex_TexelSize.xy*1.28;
    float2 r=s*float2(-1,1);
    half3 c=(tex2D(_MainTex,i.uv+s).rgb+tex2D(_MainTex,i.uv-s).rgb+tex2D(_MainTex,i.uv+r).rgb+tex2D(_MainTex,i.uv-r).rgb)*.25;
    return half4(max(0,c-.29),1);
  }
  half4 diffuse(v2f_img i):SV_Target{
    float2 a=_Stride.xy*1.39,b=_Stride.xy*3.28,d=_Stride.xy*5.2;
    return tex2D(_MainTex,i.uv)*.201+
     (tex2D(_MainTex,i.uv+a)+tex2D(_MainTex,i.uv-a))*.235+
     (tex2D(_MainTex,i.uv+b)+tex2D(_MainTex,i.uv-b))*.128+
     (tex2D(_MainTex,i.uv+d)+tex2D(_MainTex,i.uv-d))*.0365;
  }
  half4 compose(v2f_img i):SV_Target{
     float2 uv=i.uv;
     float2 delta=uv-.5;
     float rim=saturate(3.3*dot(delta,delta));
     uv+=delta*rim*_Low*(.0075*sin(_ExamTime*1.53+.85*uv.y)+.0025*sin(uv.y*31+_ExamTime*1.7));
     half3 c=tex2D(_MainTex,uv).rgb;
     // Bound the unsharp mask to local contrast. Avoid white outlines at the window frame.
     float2 d=abs(_MainTex_TexelSize.xy);
     half3 u=tex2D(_MainTex,uv+float2(0,d.y)).rgb;
     half3 v=tex2D(_MainTex,uv-float2(0,d.y)).rgb;
     half3 l=tex2D(_MainTex,uv+float2(d.x,0)).rgb;
     half3 r=tex2D(_MainTex,uv-float2(d.x,0)).rgb;
     half3 avg=(u+v+l+r)*.25;
     half3 span=max(max(u,v),max(l,r))-min(min(u,v),min(l,r));
     half3 detail=c-avg;
     // Smooth isolated sparkling samples; keep coherent surface detail.
     half3 isolation=saturate((abs(detail)-span*.48)*11);
     c-=detail*isolation*.52;
     c+=clamp(detail,-.016,.016)*saturate(.31-1.6*span)*(1-isolation);
     half3 lamp=tex2D(_SoftLight,uv).rgb;
     half luminance=dot(c,half3(.2126,.7152,.0722));
     c=lerp(c,luminance,.072);
     c*=lerp(half3(.967,.987,1.012),half3(1.023,1.014,.98),smoothstep(.075,.69,luminance));
     c+=lamp*half3(.29,.35,.395)*(1+.27*_Low);
     c=max(0,c);
     c*=1-.086*rim;
     return half4(c,1);
  }
  ENDCG
  Pass{
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment source
   ENDCG
  }
  Pass{
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment diffuse
   ENDCG
  }
  Pass{
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment compose
   ENDCG
  }
 }
}
