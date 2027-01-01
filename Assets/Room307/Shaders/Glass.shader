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
   struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float fresnel:TEXCOORD1;};
   v2f vert(appdata_base v){
    v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;
    float3 dir=normalize(WorldSpaceViewDir(v.vertex));
    o.fresnel=pow(saturate(1-abs(dot(dir,UnityObjectToWorldNormal(v.normal)))),4);
    return o;
   }
   float4 frag(v2f i):SV_Target{
    return float4(tex2D(_MainTex,i.uv).rgb*_Tint.rgb*(1.1+i.fresnel),saturate(_Tint.a+.225*i.fresnel));
   }
   ENDCG
  }
 }
}
