using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        Font typeface,inkFont,captionFont,keyFont;
        GUIStyle lettering;
        Texture2D horizon;
        readonly LocalMist pageMist=new LocalMist();
        bool roomMist;
        ScreenMode confirmOrigin;
        readonly Color cream=new Color(.973f,.97f,.95f),gold=new Color(.75f,.868f,.924f);
        readonly Color pearl=new Color(.778f,.821f,.849f);
        readonly Color rule=new Color(.82f,.89f,.94f,.26f);
        float leafBeat;
        const int PerSpread=16;
        readonly List<Note> entries=new List<Note>();
        void PrepareWriting(){
            inkFont=Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","STKaiti","Kaiti SC","FangSong","SimSun","Microsoft YaHei","Noto Serif CJK SC"},30);
            captionFont=Font.CreateDynamicFontFromOSFont(new[]{"STZhongsong","SimSun","Songti SC","Noto Serif CJK SC","Microsoft YaHei"},28);
            keyFont=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","PingFang SC","Noto Sans CJK SC","SimHei"},22);
            if(!captionFont)captionFont=typeface;if(!keyFont)keyFont=typeface;if(!inkFont)inkFont=typeface;
            horizon=new Texture2D(1,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int j=0;j<128;j++){
                float a=1f-Ease(j/127f);
                horizon.SetPixel(0,j,new Color(.018f,.043f,.063f,.87f*a));
            }
            horizon.Apply(false,true);pageMist.Prepare();
        }
        void ReleaseWriting(){
            pageMist.Dispose();if(horizon)Destroy(horizon);
            if(inkFont&&inkFont!=typeface)Destroy(inkFont);
            if(captionFont&&captionFont!=typeface)Destroy(captionFont);
            if(keyFont&&keyFont!=typeface)Destroy(keyFont);
        }
        static void Fill(Rect r,Color tint){
            if(r.width<=0||r.height<=0)return;
            if(r.width<8||r.height<8){
                // Unity snaps IMGUI vertices before rotating the page.
                float pixel=1.18f/Mathf.Max(.05f,GUI.matrix.MultiplyVector(Vector3.right).magnitude);
                if(r.width<pixel){r.x-=(pixel-r.width)*.5f;r.width=pixel;}
                if(r.height<pixel){r.y-=(pixel-r.height)*.5f;r.height=pixel;}
            }
            Color prev=GUI.color;GUI.color=prev*tint;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;
        }
        void Fade(float a){GUI.color=new Color(1,1,1,Mathf.Clamp01(a));}
        void Label(Rect r,string s,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false,Font font=null){
            if(string.IsNullOrEmpty(s))return;
            lettering.font=font?font:captionFont;
            lettering.normal.textColor=c;lettering.fontSize=size;lettering.alignment=align;lettering.wordWrap=wrap;
            GUI.Label(r,s,lettering);
        }
        static bool Hot(Rect r){return r.Contains(Event.current.mousePosition)&&GUI.enabled;}
        bool QuietButton(Rect r,string text,int size=23,bool selected=false){
            bool on=selected||Hot(r);
            if(on)Fill(new Rect(r.x-18,r.center.y,10,1.5f),gold);
            Label(r,text,size,on?Color.white:pearl,TextAnchor.MiddleLeft,false,captionFont);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        bool ItemAction(ref float right,float y,string key,string title){
            float width=19*title.Length+key.Length*11+29;
            right-=width+16;
            var r=new Rect(right,y-22,width,44);
            string s=key+"   "+title;
            Label(new Rect(r.x+1,r.y+1,r.width,r.height),s,18,new Color(0,0,0,.83f),TextAnchor.MiddleRight,false,keyFont);
            Label(r,s,18,Hot(r)?Color.white:cream,TextAnchor.MiddleRight,false,keyFont);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void Whisper(float w,float y,string line,float opacity,int size=26){
            if(string.IsNullOrEmpty(line))return;
            var r=new Rect(w*.05f,y-42+(1-opacity)*5,w*.90f,84);
            var old=GUI.color;
            GUI.color=old*new Color(1,1,1,opacity);
            var shade=r;shade.x+=1.4f;shade.y+=1.8f;
            Label(shade,line,size,new Color(.01f,.025f,.036f,.89f),TextAnchor.MiddleCenter,true);
            Label(r,line,size,cream,TextAnchor.MiddleCenter,true);GUI.color=old;
        }
        bool KeyHint(float right,float y,string key,string word,out float next){
            bool small=Screen.height<540;
            int k=key.Length>2?(small?64:54):(small?36:29);
            float width=k+11+word.Length*(small?24:19)+8;
            var hit=new Rect(right-width-5,y-23,width+13,46);
            next=right-width-28;
            bool hot=Hot(hit);var c=hot?gold:cream;
            float a=hot?.98f:.75f;
            var edge=new Color(c.r,c.g,c.b,a*.66f);
            var x=hit.x+5;
            Fill(new Rect(x+1,y-13,k-2,1.25f),edge);Fill(new Rect(x+1,y+13,k-2,1.25f),edge);
            Fill(new Rect(x,y-12,1.25f,25),edge);Fill(new Rect(x+k-1.25f,y-12,1.25f,25),edge);
            Label(new Rect(x,y-16,k,32),key,key.Length>2?(small?17:13):(small?21:16),c,TextAnchor.MiddleCenter,false,keyFont);
            Label(new Rect(x+k+10,y-19,width-k,38),word,small?23:18,c,TextAnchor.MiddleLeft,false,keyFont);
            return GUI.Button(hit,GUIContent.none,GUIStyle.none);
        }
        void StartPage(float w,float h){
            Fade(Ease(timer/.64f));GUI.DrawTexture(new Rect(0,h*.32f,w,h*.68f),horizon);
            float x=w*.092f,y=h*.577f;
            Label(new Rect(x,y,400,38),"第 一 章",19,gold,TextAnchor.MiddleLeft,false,captionFont);
            Label(new Rect(x-2,y+39,400,83),"九 月",58,cream);
            Fade(Ease((timer-.28f)/.68f));
            Label(new Rect(x,y+140,w*.73f,105),data.intro,26,cream,TextAnchor.UpperLeft,true);
            Fade(Ease((timer-.81f)/.57f));
            KeyHint(w-49,h-49,"E","起身",out _);Fade(1);
        }
        void Inspect(float w,float h){
            InHand(w,h);
            if(!hud)return;
            float a=Ease((timer-.2f)/.29f)*(lowering?1-Ease(downTime/.22f):1);
            Fade(a);
            if(photoMate){CompareFooter(w,h,a);return;}
            string thought=outcome??sim.Content(reading);
            bool old=departing!=null&&storyTime<.12f;
            float reveal=old?1-Ease(storyTime/.12f):Ease((storyTime-(departing==null?.36f:.12f))/.39f);
            if(Turnable&&ShowingReverse)thought=reading.id=="P13"?"说好了的。":reading.id=="P57"?"只写了一个字。":"最后那道题，倒是算完了。";
            if(zoomAim<=1.05f)Whisper(w,h*.862f,old?departing:thought,reveal,Screen.height<525?29:25);
            Fade(1);
            if(lowering||timer<.30f||turning||Event.current.mousePosition.y<h-62)return;
            float y=h-33,x=w-22;
            string exit=fromBook?"返回":stow?"收好":reading.portable?"放回":"返回";
            if(ItemAction(ref x,y,"E",exit))Lower(false);
            if(HasPair&&ItemAction(ref x,y,"R","并排看"))ComparePhotos();
            if(CanTake&&ItemAction(ref x,y,"F","收进书包"))TakeInHand();
            if(CanUse){
                if(ItemAction(ref x,y,CanTake?"Space":"F",sim.Verb(reading)))Perform();
            }else if(Turnable&&ItemAction(ref x,y,"Space",ShowingReverse?"看正面":"翻到背面"))FlipPaper();
        }
        void RefreshPocket(){
            entries.Clear();
            for(int i=read.Count-1;i>=0;i--){
                var n=Array.Find(data.notes,x=>x.id==read[i]);
                if(n!=null&&(!bagOnly||sim.Carried(n)))entries.Add(n);
            }
            leafIndex=Mathf.Clamp(leafIndex,0,Mathf.Max(0,(entries.Count-1)/PerSpread));
        }
        void SwitchPocket(){
            bagOnly=!bagOnly;leafIndex=0;RefreshPocket();leafBeat=timer;Fx("Rustle",.24f);
        }
        void TurnLeaf(int dir){
            int before=leafIndex;leafIndex+=dir;RefreshPocket();
            if(before!=leafIndex){leafBeat=timer;Fx("Rustle",.24f,1.13f);}
        }
        void Notes(float w,float h){
            float a=Ease(timer/.24f);
            Fill(new Rect(0,0,w,h),new Color(.018f,.04f,.06f,a*.73f));
            if(roomMist)pageMist.Draw(w,h,new Vector2(.32f,.22f),timer/.68f);
            Fade(a);
            var m=GUI.matrix;
            float s=Mathf.Min(w*.865f/1000,h*.83f/650);
            GUI.matrix=m*Matrix4x4.TRS(new Vector3((w-s*1000)*.5f,(h-s*650)*.5f+8*(1-a),0),Quaternion.identity,new Vector3(s,s,1));
            if(QuietButton(new Rect(0,0,119,64),"手  记",32,!bagOnly)&&bagOnly)SwitchPocket();
            if(QuietButton(new Rect(148,0,124,64),"书  包",32,bagOnly)&&!bagOnly)SwitchPocket();
            int pages=Mathf.Max(1,(entries.Count+PerSpread-1)/PerSpread);
            Label(new Rect(580,6,420,54),"九 月     /     "+entries.Count+" 件        "+(leafIndex+1)+"  /  "+pages,19,gold,TextAnchor.MiddleRight);
            Fill(new Rect(0,80,1000,1),rule);
            int start=leafIndex*PerSpread;
            if(entries.Count==0)Label(new Rect(0,132,630,66),bagOnly?"只有几张糖纸。":"今天还没写下什么。",26,cream,TextAnchor.MiddleLeft,false,inkFont);
            Fade(a*(.65f+.35f*Ease((timer-leafBeat)/.19f)));
            for(int j=0;j<PerSpread&&start+j<entries.Count;j++){
                var note=entries[start+j];
                float x=(j/8)*536,y=100+57*(j%8);
                var row=new Rect(x,y,464,56);
                bool hover=Hot(row);
                if(hover)Fill(new Rect(x-14,y+20,1.5f,16),cream);
                Label(new Rect(x,y,80,56),note.r>0?(2600+note.r).ToString():note.x>12?"楼梯":"走廊",18,gold);
                Label(new Rect(x+84,y,320,56),note.title,24,hover?Color.white:cream);
                if(sim.Carried(note))Label(new Rect(x+404,y,60,56),"在包里",16,pearl,TextAnchor.MiddleRight);
                if(GUI.Button(row,GUIContent.none,GUIStyle.none)){
                    var pick=GUI.matrix.MultiplyPoint3x4(new Vector3(x+142,y+28,0));
                    Read(note,true);
                    origin=new Vector3(pick.x/Screen.width,1-pick.y/Screen.height,1);
                    break;
                }
            }
            Fade(a);
            Fill(new Rect(0,572,1000,1),rule);
            if(start>0&&QuietButton(new Rect(0,588,120,55),"前一页",19))TurnLeaf(-1);
            if(start+PerSpread<entries.Count&&QuietButton(new Rect(153,588,120,55),"后一页",19))TurnLeaf(1);
            Label(new Rect(306,589,507,53),"F    切换"+(pages>1?"        滚轮    翻页":""),17,pearl,TextAnchor.MiddleRight,false,keyFont);
            if(QuietButton(new Rect(892,588,108,55),"Tab   合上",19))Walk();
            GUI.matrix=m;Fade(1);
        }
        void InkSlider(float x,float y,string word,ref float value,float lo,float hi){
            Label(new Rect(x,y-22,146,44),word,21,cream);
            var track=new Rect(x+149,y-21,264,42);
            var e=Event.current;int id=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseDown&&e.button==0&&track.Contains(e.mousePosition)){GUIUtility.hotControl=id;e.Use();}
            if(GUIUtility.hotControl==id){
                value=Mathf.Lerp(lo,hi,Mathf.Clamp01((e.mousePosition.x-track.x)/track.width));
                if(e.type==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
            }
            float t=Mathf.InverseLerp(lo,hi,value);
            Fill(new Rect(track.x,y,track.width,1),rule);
            Fill(new Rect(track.x,y,track.width*t,1.5f),gold);
            Fill(new Rect(track.x+track.width*t-1,y-7,2,15),cream);
            Label(new Rect(track.xMax+15,y-22,70,44),Mathf.RoundToInt(value*100)+"%",16,pearl,TextAnchor.MiddleRight,false,keyFont);
        }
        void Confirm(){confirmOrigin=mode;Change(ScreenMode.Confirm);}
        void Pages(float w,float h){
            if(mode==ScreenMode.Book){Notes(w,h);return;}
            float a=Ease(timer/.22f);
            // Hold the same shade during confirmation. Only the lettering changes.
            Fill(new Rect(0,0,w,h),new Color(.012f,.032f,.05f,roomMist?a*.64f:.64f));
            float x=w*.116f,y=h*.5f-292+(1-a)*7;
            if(roomMist)pageMist.Draw(w,h,new Vector2((x+99)/w,(y+119)/h),timer/.69f);
            Fade(a);
            Label(new Rect(x,y,480,35),"第 一 章      /      九 月",18,gold);
            if(mode==ScreenMode.Pause){
                Label(new Rect(x-3,y+40,480,89),"课 间",48,cream);
                Fill(new Rect(x,y+151,496,1),rule);
                InkSlider(x,y+196,"音量",ref volume,0,1);
                InkSlider(x,y+249,"视角灵敏度",ref mouse,.3f,2f);
                if(QuietButton(new Rect(x,y+302,320,55),"继续",27,true))Walk();
                else if(QuietButton(new Rect(x,y+362,320,54),"回到本层入口"))Recover();
                else if(QuietButton(new Rect(x,y+420,320,54),"重新开始"))Confirm();
                Fill(new Rect(x,y+505,496,1),rule);
                Label(new Rect(x,y+519,808,36),"Tab   手记       H   隐藏文字       E   查看或放回       F   收起或使用",17,pearl,TextAnchor.MiddleLeft,false,keyFont);
                Label(new Rect(x,y+555,808,36),"左键拖动   旋看或叠照       滚轮   缩放       空格   使用或翻面       R   对照照片",17,pearl,TextAnchor.MiddleLeft,false,keyFont);
            }else{
                Label(new Rect(x,y+79,640,85),"回到九月的午后？",43,cream);
                Label(new Rect(x,y+198,640,60),"重新开始会清空这一次的进度。",23,pearl);
                if(QuietButton(new Rect(x,y+313,166,64),"取消",24,true))Change(confirmOrigin);
                else if(QuietButton(new Rect(x+216,y+313,256,64),"重新开始",24))NewStory();
            }
            Fade(1);
        }
        void OnGUI(){
            if(!ready)return;
            if(mode==ScreenMode.Walk){DrawReticle();return;}
            if(lettering==null)lettering=new GUIStyle(GUI.skin.label){richText=false,padding=new RectOffset(),margin=new RectOffset(),clipping=TextClipping.Clip};
            var m=GUI.matrix;var tint=GUI.color;
#if UNITY_EDITOR
            if(checking&&Event.current.type!=EventType.Repaint&&Event.current.type!=EventType.Layout)return;
#endif
            float scale=Mathf.Max(.1f,Mathf.Min(Screen.width/1035f,Screen.height/768f));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(AtTitle)DrawTitle(w,h);
            else if(mode==ScreenMode.Eyes){
                float depth=.50f*(1-aperture)*h;
                Fill(new Rect(0,0,w,h),new Color(.026f,.052f,.091f,1-aperture));
                Fill(new Rect(0,0,w,depth),Color.black);Fill(new Rect(0,h-depth,w,depth),Color.black);
            }else if(mode==ScreenMode.Crossing){
                Vector3 exit=eyes.WorldToViewportPoint(new Vector3(sim.exit.x,sim.exit.z,sim.exit.y));
                pageMist.Draw(w,h,new Vector2(exit.x,1-exit.y),fogFade);
                // Match the exam hall's dark entry without a white exposure jump.
                Fill(new Rect(0,0,w,h),new Color(.013f,.025f,.039f,Ease((timer-1.48f)/.46f)));
            }
            else if(mode==ScreenMode.Read)Inspect(w,h);
            else if(mode==ScreenMode.Intro)StartPage(w,h);
            else Pages(w,h);
            GUI.matrix=m;GUI.color=tint;
        }
    }
}

