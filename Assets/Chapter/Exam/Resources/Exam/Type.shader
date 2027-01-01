Shader "AfterClass/ExamLegend" {
 Properties{ _MainTex("Font atlas",2D)="white"{} }
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent"}
  Pass{
   ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct O {float4 pos:SV_POSITION;float4 col:COLOR;float2 uv:TEXCOORD0;};
   O vert(appdata_full v){
    O o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;
    float z=length(mul(UNITY_MATRIX_MV,v.vertex).xyz);
    o.col=float4(v.color.rgb*v.color.rgb,v.color.a*(1-smoothstep(8.,27.,z)));return o;
   }
   sampler2D _MainTex;
   fixed4 frag(O i):SV_Target{return float4(i.col.rgb,i.col.a*tex2D(_MainTex,i.uv).a);}
   ENDCG
  }
 }
}