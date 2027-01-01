Shader "Room307/Daylit surface"
{
 Properties
 {
  _MainTex ("Base colour",2D)="white"{}
  _Tint ("Colour linear",Vector)=(1,1,1,1)
  _NormalTex ("Normal RGB",2D)="bump"{}
  _Bump ("Normal strength",Range(0,2))=0
  _ORM ("ORM linear",2D)="white"{}
  _HasORM ("Use ORM",Float)=0
  _Metal ("Metallic",Range(0,1))=0
  _Rough ("Roughness",Range(.03,1))=.56
  _Glow ("Emission",Vector)=(0,0,0,0)
  _Outside ("Campus",Float)=0
  _Tube ("Light fitting",Float)=0
  _Tile ("Terrazzo",Float)=0
  _Contact ("Desk contact",Range(0,1))=.9
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  LOD 300
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  #pragma multi_compile_instancing
  sampler2D _MainTex, _NormalTex, _ORM;
  float4 _Tint, _Glow;
  half _Bump, _Metal, _Rough, _HasORM, _Outside, _Tile, _Tube, _Contact;
  half _RoomLights;
  float _ChapterStage,_SchoolSeatsReady;
  sampler2D _SchoolSeats;
  struct Input { float2 uv_MainTex;float3 worldPos;float facing:VFACE; };
  void surf(Input IN,inout SurfaceOutputStandard o)
  {
   float2 uv=IN.uv_MainTex;
   float3 p=IN.worldPos;
   float baseY=floor((p.y+.055)/4.)*4.;
   p.y-=baseY;
   p.z-=round(p.z/11.23)*11.23;
   half3 albedo=tex2D(_MainTex,uv).rgb;
   half3 norm=tex2D(_NormalTex,uv).xyz*2.0-1.0;
   half3 orm=tex2D(_ORM,uv).rgb;
   half3 tint=_Tint.rgb;
   #if defined(UNITY_COLORSPACE_GAMMA)
   tint=LinearToGammaSpace(tint);
   #endif
   o.Normal=normalize(half3(norm.xy*_Bump,lerp(1,max(.08,norm.z),saturate(_Bump))));
   if(IN.facing<0)o.Normal.z=-o.Normal.z;
   o.Metallic=lerp(_Metal,orm.b,_HasORM)*.85;
   o.Smoothness=1.0-clamp(lerp(_Rough,orm.g,_HasORM),.11,.96);
   half interior=step(abs(p.x),4.29)*step(abs(p.z),5.42)*(1-_Outside);
   float reach=saturate(1-(p.x+4.2)*.168);
   float ambient=.71+.32*reach+.15*smoothstep(.0,1.4,p.y);
   float corner=min(4.2-abs(p.x),5.4-abs(p.z));
   ambient*=.81+.19*smoothstep(0.,.36,p.y+max(0.,corner));
   half contact=1;
   half3 reflection=0;
   bool floorTile=_Tile>.5&&interior>.5&&abs(p.y)<.01;
   bool deskTop=interior>.5&&abs(p.y-.76)<.0016;
   if(_SchoolSeatsReady>.5&&(floorTile||deskTop)&&baseY>=0.&&baseY<12.){
    float2 slot=float2(1.+round(IN.worldPos.z/11.23),baseY*.25);
    float2 address=(p.xz/float2(8.6,11.2)+.5+slot)/3.;
    half2 occ=tex2Dlod(_SchoolSeats,float4(address,0,0)).rg;
    contact=1.-_Contact*(floorTile?occ.r:occ.g);
    if(deskTop){
     // Soft handling marks and the grain under the varnish.
     half wear=smoothstep(.12,.65,abs(albedo.r-albedo.b)+.3*albedo.g);
     o.Smoothness=clamp(o.Smoothness+.055*wear-.025*(1.-wear),.06,.82);
    }
   }
   if(floorTile){
    float3 ray=reflect(normalize(IN.worldPos-_WorldSpaceCameraPos),float3(0,1,0));
    float3 hit=p+ray*((-4.2-p.x)/min(-.02,ray.x));
    float b=abs(hit.z-clamp(round(hit.z/3.44),-1.,1.)*3.44);
    float window=(1-smoothstep(.92,1.39,b))*smoothstep(.62,1.19,hit.y)*(1-smoothstep(2.93,3.33,hit.y));
    reflection=half3(.10,.155,.21)*window*smoothstep(.1,.9,-ray.x)*contact;
   }
   o.Occlusion=lerp(1,saturate(ambient*contact),interior);
   o.Albedo=albedo*tint*lerp(1.0,.86+.14*reach,interior)*lerp(1.,contact,.59);
   o.Emission=_Glow.rgb*(1.0+_RoomLights*_Tube*3.35)+reflection+.11*_Outside*albedo*tint;
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
