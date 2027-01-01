Shader "Hidden/AfterClass/Leaf"
{
 Properties {
   _MainTex ("Face",2D)="white"{}
   _Other ("Back",2D)="white"{}
   _Board ("Board",Float)=0
   _Fold ("Origami",Float)=0
   _Weather ("Daylight",Float)=0
   _Reveal ("Print boundary",Float)=-1
   _Satin ("Photographic paper",Float)=0
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #include "UnityCG.cginc"
    struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;};
    sampler2D _MainTex,_Other;
    float _Board,_Weather,_Fold,_Reveal,_Satin;
    v2f vert(appdata_base v) {
        v2f o;o.pos=UnityObjectToClipPos(v.vertex);
        o.local=v.vertex.xyz;o.uv=v.texcoord.xy;o.n=UnityObjectToWorldNormal(v.normal);return o;
    }
    float pulpNoise(float2 p){
        float2 cell=floor(p), f=frac(p);
        f=f*f*(3.-2.*f);
        float n=dot(cell,float2(1.,239.));
        float4 r=frac(52.982*frac((n+float4(0,1,239,240))*.06711056));
        return lerp(lerp(r.x,r.y,f.x),lerp(r.z,r.w,f.x),f.y)-.5;
    }
    half4 frag(v2f i, float facing:VFACE):SV_Target {
        float2 u=i.uv;
        clip(u.x-_Reveal);
        half3 front=tex2D(_MainTex,u).rgb;
        half3 back=tex2D(_Other,float2(1-u.x,u.y)).rgb;
        float3 n=normalize(i.n)*(facing<0?-1:1);
        if(_Fold>.5){
            float occ=smoothstep(.004,.085,length(i.local-float3(0,.016,0)));
            float grain=pulpNoise(float2(i.local.x+.37*i.local.y,i.local.z-i.local.y)*float2(1620,4130));
            float sun=saturate(dot(n,normalize(float3(-.63,.7,-.46))));
            float3 pulp=lerp(float3(.65,.8,.84),float3(.99,.938,.802),.53+.46*n.y);
            float3 paper=pulp*(.39+.49*sun+.105*n.y+.075*n.x)*(.64+.38*occ)+grain*.036;
            float ruled=abs(frac((i.local.z+i.local.x*.32)*89)-.5);
            paper*=1.-(1.-smoothstep(0,.037,ruled))*float3(.21,.1,.075)*smoothstep(0.,.55,n.z+.23);
            #if defined(UNITY_COLORSPACE_GAMMA)
            paper=LinearToGammaSpace(paper);
            #endif
            return half4(paper,1.);
        }
        half3 c=facing<0?back:front;
        half3 thru=facing<0?front:back;
        #if defined(UNITY_COLORSPACE_GAMMA)
        c=GammaToLinearSpace(c);thru=GammaToLinearSpace(thru);
        #endif
        float edge=min(min(u.x,1-u.x),min(u.y,1-u.y));
        float window=dot(n,normalize(float3(-.43,.61,-.75)));
        float ray=smoothstep(.33,.78,u.y-.53*u.x+.19);
        float3 light=lerp(float3(1.02,.979,.881),float3(.82,.921,1.),_Weather);
        float bright=.775+.21*window+.097*ray+.054*(1-u.x)-.062*(1-u.y);
        c*=light*bright*(.9+.1*smoothstep(0,.013,edge));
        c*=1.-(1.-thru)*.035*(1.-_Board);
        if(_Board<.5&&_Satin<.5){
            // Fibres stay attached to the paper during a turn. Suppress undersampled lines.
            float2 freq=float2(268.,914.);
            float2 coverage=fwidth(u)*freq;
            float fibre=pulpNoise(u*freq)*(1.-smoothstep(.58,1.6,max(coverage.x,coverage.y)));
            float grain=pulpNoise(u*float2(102.,148.));
            float rim=1.-smoothstep(.001,.024,edge);
            c*=1.+.045*fibre+.023*grain;
            c*=1.-rim*float3(.017,.037,.073);
        }
        if(_Satin>.5){
            float gloss=smoothstep(.80,1.0,saturate(dot(n,normalize(float3(-.19,.29,-1.)))));
            float reflectionBand=smoothstep(.31,.33,u.y-.57*u.x+n.x*1.4);
            c+=gloss*(.019*reflectionBand+.016*pow(1.-u.x,2));
            if(_Reveal>=0){
                float dist=u.x-_Reveal;
                c=lerp(float3(.92,.871,.761),c,smoothstep(.0004,.0023,dist));
            }
        }
        c+=.014*pow(saturate(window),12)+.014*(1.-smoothstep(0.,.0012,edge));
        #if defined(UNITY_COLORSPACE_GAMMA)
        c=LinearToGammaSpace(c);
        #endif
        return half4(c,1);
    }
    ENDCG
  }
 }
}
