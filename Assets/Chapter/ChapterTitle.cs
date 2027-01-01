using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        Texture2D wordmark,reticle;
        float handX,handY,arrival;
        bool AtTitle {get{return mode==ScreenMode.Title||mode==ScreenMode.TitleOut;}}
        bool HasResume {get{return previous!=null&&previous.pos!=null&&previous.pos.f>=1&&previous.pos.f<=4;}}

        void SetupTitle()
        {
            wordmark=Resources.Load<Texture2D>(Assets+"Title");
            reticle=new Texture2D(48,48,TextureFormat.RGBA32,false);
            for(int x=0;x<48;x++)for(int y=0;y<48;y++){
                float r=new Vector2(x-23.5f,y-23.5f).magnitude;
                Color c=Color.Lerp(new Color(1,.986f,.94f,.95f),new Color(.025f,.09f,.134f,.79f),Ease((r-10)/3.4f));
                c.a*=1-Ease((r-12)/11f);
                reticle.SetPixel(x,y,c);
            }
            reticle.Apply();
        }
        void ReleaseTitle(){if(reticle)Destroy(reticle);}

        // Separate opening pose. Never overwrite the walker when framing the desk.
        void FrameTitle()
        {
            float t=elapsed;
            var m=Input.mousePosition;
            float speed=1-Mathf.Exp(-Time.unscaledDeltaTime*2.2f);
            float aspect=(float)Screen.width/Mathf.Max(1,Screen.height);
            bool tall=aspect<1,compact=aspect<1.36f;
            handX=Mathf.Lerp(handX,Mathf.Clamp(2*m.x/Mathf.Max(1,Screen.width)-1,-1,1),speed);
            handY=Mathf.Lerp(handY,Mathf.Clamp(1-2*m.y/Mathf.Max(1,Screen.height),-1,1),speed);
            float wave=Mathf.Sin(.249f*t),drift=Mathf.Sin(t*.37f+.7f);
            float x=-1.765f+wave*.043f+handX*.016f,y=-15.102f+.036f*drift+handY*.012f;
            float h=.987f+.009f*Mathf.Sin(t*.39f)+handY*.005f;
            float yaw=(tall?-.52f:compact?-.329f:-.215f)-wave*.043f-handX*.014f;
            float pitch=(tall?-.086f:-.099f)+.008f*Mathf.Sin(t*.29f)+handY*.009f;
            var pos=new Vector3(x,h,y);
            eyes.transform.SetPositionAndRotation(pos,Quaternion.Euler(-pitch*Mathf.Rad2Deg,yaw*Mathf.Rad2Deg,0));
            float z=tall?.07f:compact?.37f:.62f;
            eyes.fieldOfView=2*Mathf.Atan(Mathf.Tan((tall?38f:29.5f)*Mathf.Deg2Rad)/(1+z*.58f))*Mathf.Rad2Deg;
            grade.focalDistance=Vector3.Dot(eyes.transform.forward,new Vector3(-2.166f,.842f,-14.466f)-pos);
        }
        void DrawReticle()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float s=Mathf.Clamp(Screen.height/83f,9.5f,19f);
            if(hud&&reticle)GUI.DrawTexture(new Rect((Screen.width-s)/2,(Screen.height-s)/2,s,s),reticle);
            if(arrival>0)Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.027f,.066f,.083f,Ease(arrival)));
        }
        void DrawTitle(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;
            bool tall=w<h,leaving=mode==ScreenMode.TitleOut;
            float fade=leaving?Ease(timer/.76f):0;
            float a=Ease(elapsed/.96f)*(1-fade);
            float width=tall?w*.76f:Mathf.Min(w*.42f,h*.81f);
            var area=new Rect(w*(tall?.5f:.724f)-width*.5f,h*(tall?.305f:.445f)-width*.16964f,width,width*(380f/1120f));
            Fade(a);
            if(wordmark)GUI.DrawTexture(area,wordmark,ScaleMode.ScaleToFit,true);
            else Label(area,"放学以后",Mathf.RoundToInt(width*.196f),cream,TextAnchor.MiddleCenter);
            int font=Mathf.RoundToInt(tall?w*.0376f:Mathf.Clamp(w*.0123f,17,24));
            string prompt=HasResume?"点击任意位置继续":"点击任意位置开始";
            float y=h*(tall?.90f:.92f)-font,space=font*1.36f;
            Fade(a*(.89f-.11f*Mathf.Cos(elapsed*1.428f)));
            for(int i=0;i<prompt.Length;i++){
                float x=w/2+(i-(prompt.Length-1)*.5f)*space;
                var r=new Rect(x-space*.5f,y-1.15f*font,space,2.3f*font);
                string c=prompt[i].ToString();
                Label(new Rect(r.x+1,r.y+1.35f,r.width,r.height),c,font,new Color(.013f,.063f,.1f,.82f),TextAnchor.MiddleCenter);
                Label(r,c,font,cream,TextAnchor.MiddleCenter);
            }
            for(int i=0;i<24;i++){
                float len=w*.052f/24,dist=space*prompt.Length*.5f+font+i*len;
                Color c=gold;c.a=.76f*(1-i/24f);
                Fill(new Rect(w*.5f-dist-len,y,len+.5f,1),c);
                Fill(new Rect(w*.5f+dist,y,len+.5f,1),c);
            }
            var second=ExamRect(w,h);
            bool over=Hot(second);
            Fade(a);
            Label(new Rect(second.x+1,second.y+2,second.width,second.height),"2    第二章  ·  混乱的考场",19,new Color(.012f,.026f,.038f,.88f),TextAnchor.MiddleCenter,false,keyFont);
            Label(second,"2    第二章  ·  混乱的考场",19,over?Color.white:cream,TextAnchor.MiddleCenter,false,keyFont);
            Fill(new Rect(second.center.x-(over?91:32),second.yMax-4,over?182:64,1),gold);
            Fade(1);
            if(leaving)Fill(new Rect(0,0,w,h),new Color(.027f,.066f,.083f,fade));
        }
    }
}
