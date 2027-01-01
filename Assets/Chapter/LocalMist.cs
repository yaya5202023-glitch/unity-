using UnityEngine;

namespace Weijing.AfterClass
{
    // Shared falloff, separate texture lifetimes for the two chapters.
    internal sealed class LocalMist
    {
        Texture2D stamp;
        public const float MaxWidth=.34f, MaxHeight=.35f, MaxOpacity=.16f;
        static float Smooth(float f)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(f));
        static float Density(float x,float y){
            float p=Mathf.PerlinNoise(x*2.2f+9,y*2.8f+3);
            float q=Mathf.PerlinNoise(x*6.1f+4,y*7.4f+7);
            float radius=Mathf.Sqrt(x*x+y*y);
            return Smooth((1-radius)*2.3f)*Mathf.Clamp01(.36f+.48f*p+.16f*q)
                *Smooth((.79f+.35f*p+.13f*q-radius)*2.45f);
        }
        public void Prepare(){
            if(stamp)return;
            const int w=192,h=128;
            stamp=new Texture2D(w,h,TextureFormat.RGBA32,false){
                name="窗边的雾",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            var texels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float v=Density(2f*x/(w-1)-1,2f*y/(h-1)-1);
                texels[y*w+x]=new Color32(215,229,237,(byte)(255*v));
            }
            stamp.SetPixels32(texels);stamp.Apply(false,true);
        }
        public static Rect Bounds(float w,float h,Vector2 center,float time){
            float factor=.42f+.58f*Smooth(time);
            float width=Mathf.Min(w*MaxWidth,h*.54f)*factor;
            float height=Mathf.Min(h*MaxHeight,w*.29f)*factor;
            return new Rect(center.x*w-width*.5f,center.y*h-height*.5f,width,height);
        }
        public void Draw(float w,float h,Vector2 anchor,float t,float strength=1){
            if(!stamp||t<=0||t>=1||Event.current.type!=EventType.Repaint)return;
            Color save=GUI.color;
            float a=Smooth(t/.38f)*Smooth((1-t)/.62f);
            GUI.color=new Color(1,1,1,MaxOpacity*a*Mathf.Clamp01(strength));
            GUI.DrawTexture(Bounds(w,h,anchor,t),stamp);
            GUI.color=save;
        }
        public void Dispose(){if(stamp)Object.Destroy(stamp);}
    }
}
