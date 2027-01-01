Shader "AfterClass/Driving rain"
{
 Properties { _Surge("Distant lightning",Float)=0 }
 SubShader{
  Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
  Pass{
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma target 3.5
   #include "UnityCG.cginc"
   float _ExamTime,_ExamOffset,_Surge;
   struct F {float4 pos:SV_POSITION;float3 p:TEXCOORD0;UNITY_FOG_COORDS(1)};
   F vert(appdata_base v){
      F o;o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
      UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   float hash(float2 p){
      float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
      h+=dot(h,h.yxz+33.33);return frac((h.x+h.y)*h.z);
   }
   float value(float2 p){
      float2 k=floor(p),u=frac(p);u=u*u*(3-2*u);
      return lerp(lerp(hash(k),hash(k+float2(1,0)),u.x),lerp(hash(k+float2(0,1)),hash(k+1),u.x),u.y);
   }
   float haze(float2 p){
      return value(p)*.54+value(p*2.17)*.26+value(p*4.52)*.13+value(p*9.07)*.07;
   }
   float bead(float2 q,float speed){
      float track=hash(float2(floor(q.x),69.1));
      q.y+=speed*_ExamTime*(.53+track*.88);
      float2 id=floor(q),u=frac(q)-.5;
      float seed=hash(id);
      u.x+=.71*(seed-.5);
      u.y+=.52*(frac(seed*36.81)-.5);
      float v=length(u*float2(1,1.37));
      float d=(1-smoothstep(.027,.127,v))*smoothstep(.44,.79,seed);
      return d*(.36+.64*saturate(.53-u.y*5.5));
   }
   float rain(float2 a,float speed){
      a.x+=a.y*.114;
      float n=hash(float2(floor(a.x),39));
      float z=a.y+speed*_ExamTime*(.68+.44*n)+n*17;
      float2 uv=frac(float2(a.x,z));
      return smoothstep(.61,.97,n)*(1-smoothstep(.004,.093,abs(uv.x-.5)))*smoothstep(.0,.1,uv.y)*(1-smoothstep(.09,.77,uv.y));
   }
   float3 school(float2 q,float3 sky){
      float wing=floor((q.x+1.8)/31);
      float top=4.3+floor(3.5*hash(float2(wing,.17)))*3.43;
      float border=abs(frac((q.x+1.8)/31)-.5);
      float mask=(1-smoothstep(top-.055,top+.055,q.y))*(1-smoothstep(.419,.425,border));
      float2 grid=float2(q.x/2.58,(q.y+.92)/3.43);
      float2 id=floor(grid),uv=frac(grid);
      float lit=hash(id+12.18);
      float2 pane=smoothstep(.1,.17,uv)*(1-smoothstep(.835,.895,uv));
      float window=pane.x*pane.y*(1-smoothstep(.43,.54,uv.y));
      window*=.55+.45*smoothstep(.015,.036,abs(frac(uv.x*3)-.5));
      float bal=1-smoothstep(.03,.086,abs(uv.y-.08));
      float3 faces=float3(.022,.036,.055)*(.9+.14*value(q*2.5)+.18*hash(id)+bal*.77-.49*window);
      faces+=smoothstep(.948,.984,lit)*window*lerp(float3(.13,.21,.31),float3(.33,.234,.154),step(.978,lit));
      float antenna=(1-smoothstep(.028,.072,abs(frac((q.x+1)/12)-.28)*12))*step(top,q.y)*step(q.y,top+2.62)*step(border,.38);
      return lerp(sky,faces+.035*_Surge,saturate(mask+antenna)*.87);
   }
   float4 frag(F i):SV_Target{
      float3 p=i.p;
      float3 ray=normalize(p-_WorldSpaceCameraPos);
      float3 dir=ray/max(.285,abs(ray.x));
      // The origin moves in 12 m increments. Use a periodic exterior to keep rain on the same pane.
      float2 q=float2(p.z+_ExamOffset*12,p.y);
      float aa=length(fwidth(q));
      float nearPane=1-smoothstep(.009,.061,aa);
      float seed=hash(float2(floor(q.x*18),1.137));
      float path=q.x*18+.077*sin(19*q.y+seed*45)+.067*sin(q.y*7.4+seed*81);
      float trickle=(1-smoothstep(.011,.062,abs(frac(path)-.5)))*smoothstep(.57,.95,seed)*(.22+.78*smoothstep(.12,.88,frac(q.y*.39+seed*35+_ExamTime*(.19+.17*seed))));
      float drops=bead(q*float2(26,21),.47)+.64*bead(q*float2(54,44)+.31,.15);
      float film=haze(q*float2(4,.32)+float2(0,.201*_ExamTime));
      float2 outside=q+dir.zy*26;
      outside.x+=sign(p.x)*193;
      outside+=float2(.11,.065)*(film-.5)+nearPane*(trickle*.41+drops*.36);
      float clouds=haze(outside*float2(.052,.079)+float2(_ExamTime*.029,0));
      float skyLevel=.62+.54*smoothstep(-6.,8.,outside.y)+.54*(clouds-.5);
      float3 sky=float3(.066,.098,.157)*skyLevel*(1+.8*(clouds-.46));
      sky+=_Surge*float3(.27,.37,.54)*(.43+clouds);
      // A bolt follows the horizon behind the distant building. Intermediate
      // coordinates use the world origin offset so it does not swim on the glass.
      if(_Surge>.025){
         float2 storm=float2(frac((q.x+dir.z*26+3.8)/48.)*48.-24.,outside.y);
         float wav=value(float2(storm.y*.58,36))*3.6+value(float2(storm.y*2.16,17))*.96+value(float2(storm.y*6.1,3))*.42;
         float thread=storm.x+5.4-storm.y*.21+wav;
         float fork=abs(thread+max(0,storm.y-9.2)*.93+value(float2(storm.y*1.62,91))*.83);
         float bolt=1-smoothstep(.018,.126+aa,abs(thread));
         bolt+=.63*(1-smoothstep(.011,.074+aa,fork))*smoothstep(9.,10.,storm.y)*(1-smoothstep(14.,18.,storm.y));
         sky+=float3(.68,.78,1)*_Surge*(1.98*bolt+.47*exp(-abs(thread)*.6))*smoothstep(1.,4.,storm.y);
      }
      float3 outColor=school(outside,sky);
      // Irregular treetops in the lower foreground.
      float2 branch=q+dir.zy*11;
      float crown=haze(branch*float2(.38,.56))+.18*value(branch*7.2)+.16*value(branch*17.4);
      float tree=1-smoothstep(.0,.20,branch.y+1.89+3.4*value(float2(branch.x*.2,57))-crown*5.91);
      outColor=lerp(outColor,float3(.009,.018,.027)*(.65+crown)+_Surge*.013,tree*.84);
      float cable=abs(branch.y-3.66-.67*pow(abs(frac(branch.x/17)-.5)*2,2));
      outColor*=.52+.48*smoothstep(.009,.033+aa,cable);
      float streaks=rain((q+dir.zy*.56)*float2(21,3.31),17)+.67*rain((q+dir.zy*1.73)*float2(36,4.89),25);
      float mist=saturate(.11+.17*film+.09*streaks);
      float3 glass=lerp(outColor,sky*.82,mist);
      float3 wash=float3(.57,.77,1);
      glass+=wash*(.012*film+(.148*trickle+.244*drops)*nearPane+.106*streaks)*(.66+_Surge);
      // Interior lamps reflected at their projected height on the opposite wall.
      float2 spec=q+dir.zy*7.61;
      float lamp=1-smoothstep(.023,.17+aa,abs(spec.y-3.43));
      lamp*=1-smoothstep(.12,.46+aa,abs(frac(spec.x/4)-.5)*4);
      glass+=wash*(.104*lamp+.013*pow(1-abs(ray.x),3))*(.43+film);
      glass*=.81+.19*smoothstep(.1,.7,min(p.y,3.21-p.y));
      float4 c=float4(glass,1);
      UNITY_APPLY_FOG(i.fogCoord,c);return c;
   }
   ENDCG
  }
 }
}
