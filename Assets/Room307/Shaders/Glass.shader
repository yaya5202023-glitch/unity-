Shader "Room307/Window panes"
{
 Properties { _MainTex ("Surface",2D)="white"{} _Tint("Linear tint",Vector)=(1,1,1,.085) }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off
  ZWrite Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Tint;
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float fresnel:TEXCOORD1;float3 world:TEXCOORD2;};
   v2f vert(appdata_base v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 dir=normalize(WorldSpaceViewDir(v.vertex));
    o.fresnel=pow(saturate(1-abs(dot(dir,UnityObjectToWorldNormal(v.normal)))),4);
    return o;
   }
   float4 frag(v2f i):SV_Target{
    float3 pane=tex2D(_MainTex,i.uv).rgb;
    float3 dir=normalize(_WorldSpaceCameraPos-i.world);
    float sill=1.-smoothstep(.85,1.36,frac((i.world.y+.02)*.25)*4.);
    float residue=tex2D(_MainTex,i.uv*float2(5.21,.65)).g;
    float dust=sill*saturate(.6-residue);
    float sky=smoothstep(-.24,.45,-dir.y);
    float3 cool=lerp(float3(.14,.21,.26),float3(.52,.67,.78),sky);
    float3 color=pane*_Tint.rgb*(1.04+i.fresnel)+cool*(.09+.28*i.fresnel);
    return float4(color,saturate(_Tint.a+.20*i.fresnel+.068*dust));
   }
   ENDCG
  }
 }
}
