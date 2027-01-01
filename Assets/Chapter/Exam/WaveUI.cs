using System.Collections.Generic;
using UnityEngine;
using Weijing.Room307;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        readonly Dictionary<string,Texture2D> wave=new Dictionary<string,Texture2D>();
        RoomGrade mistGrade;
        int bagPage,noteIndex,previousOverlay;
        bool dissolve;
        static bool UsesMist(int state)=>state==1||state==2||state==5;
        float changedAt=-20;
        void LoadWave(RoomGrade grade){
            mistGrade=grade;
            foreach(var texture in Resources.LoadAll<Texture2D>("Exam/Wave"))wave[texture.name]=texture;
        }
        int Overlay=>ending||failed?5:paused?1:showID?2:conversation!=null?3:readingNote?4:0;
        float CurtainTime=>test||!dissolve?2:Time.unscaledTime-changedAt;
        static float FogWeight(float elapsed){
            return Ease(elapsed/.16f)*(1-Ease((elapsed-.16f)/.35f));
        }
        void LateUpdate(){
            if(!ready||exiting)return;
            int state=Overlay;
            if(state!=previousOverlay){
                dissolve=UsesMist(state)||UsesMist(previousOverlay);
                previousOverlay=state;changedAt=Time.unscaledTime;
            }
            // Do not pause the operating system clock or the physics loop for the UI.
            float a=CurtainTime;
            float blur=state==1||state==2||state==5?.925f:state==3?.24f:state==4?.52f:0;
            if(!test)blur=Mathf.Lerp(blur,.87f,FogWeight(a));
            mistGrade.study=blur;
            sight.enabled=state==0;
            reflection.hold=state!=0;
        }
        void Slice(string id,float x,float y,float width,float height,Rect uv,Color tint){
            if(!wave.TryGetValue(id,out var asset)||Event.current.type!=EventType.Repaint)return;
            Color old=GUI.color;GUI.color=tint;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),asset,uv,true);GUI.color=old;
        }
        void Tile(string id,float x,float y,float width,float height,Color tint){
            Slice(id,x,y,width,height,new Rect(0,0,1,1),tint);
        }
        void Belonging(float x,float y,int k,Color c){
            void Line(float a,float b,float u,float v,float thickness=1.8f){
                var basis=GUI.matrix;
                float z=Mathf.Atan2(v-b,u-a)*Mathf.Rad2Deg;
                GUI.matrix=Spin(basis,x+a,y+b,z);
                RectInk(x+a,y+b-thickness*.5f,Mathf.Sqrt((u-a)*(u-a)+(v-b)*(v-b)),thickness,c);
                GUI.matrix=basis;
            }
            if(k==0){
                Line(-42,-12,-24,-18);Line(-24,-18,-10,4);Line(-10,4,10,-28);
                Line(10,-28,7,-2);Line(7,-2,43,-14);Line(43,-14,18,16);
                Line(18,16,-9,18);Line(-9,18,-26,-11);Line(-26,-11,-42,-12);
                Line(-10,4,18,16);Line(-9,18,7,-2);Line(7,-2,-10,4);
            }else if(k==1){
                Line(-29,22,18,-25,7);Line(18,-25,24,-31,8);Line(-30,24,-36,30,3);
                Line(17,-17,24,-10);Line(24,-10,11,3);
            }else{
                var basis=GUI.matrix;GUI.matrix=Spin(basis,x,y,-9);
                Line(-34,-25,34,-25);Line(-34,25,34,25);Line(-34,25,-34,-25);Line(34,25,34,-25);
                Line(-31,17,31,17,4);Line(-24,8,-9,-7);Line(-9,-7,6,8);Line(6,8,14,-1);Line(14,-1,23,8);Line(14,-13,17,-13,5);
                GUI.matrix=basis;
            }
        }
        void DrawWave(float w,float h){
            int state=Overlay;
            float time=CurtainTime;
            float transition=FogWeight(time);
            float low=Ease((48-health)/43);
            float drift=.5f+.5f*Mathf.Sin(Time.unscaledTime*.48f);
            if(state!=0){
                RectInk(0,0,w,h,Alpha(new Color(.068f,.10f,.151f),state==3?.18f:.43f));
                Tile("薄雾",-w*.035f*drift,0,w*1.06f,h,Alpha(ice,state==3?.087f:.20f));
                Tile("浓雾",0,-h*.012f,w,h*1.13f,Alpha(ice,state==3?.068f:.122f));
            }else if(low>.01f&&!quiet){
                Tile("薄雾",-w*.065f*drift,0,w*1.08f,h,Alpha(ice,low*.39f));
                if(health<20)Tile("异常红雾",0,0,w,h,Alpha(Color.white,.18f*low*drift));
            }
            // Keep input and the prompt live on the same frame, including rapid Tab taps.
            if(paused||ending||failed)Menu(w,h);else Hud(w,h);
            if(transition>0){
                float a=transition;
                float radius=.54f+Ease(time/.51f)*.82f;
                float dx=w*(.49f+.04f*drift);
                Tile("浓雾",dx-w*radius,h*(.54f-radius),2*w*radius,2*h*radius,Alpha(ivory,a*.72f));
                Tile("薄雾",w*(.007f-time*.24f),-h*.15f,w*1.22f,h*1.28f,Alpha(ice,a*.71f));
            }
        }
    }
}
