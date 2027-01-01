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
        Texture2D horizon,journal,slip;
        ScreenMode confirmOrigin;
        readonly Color cream=new Color(1,.975f,.92f),gold=new Color(.99f,.842f,.573f);
        readonly Color ink=new Color(.098f,.191f,.255f),redInk=new Color(.62f,.214f,.144f);
        readonly Color mutedInk=new Color(.26f,.366f,.384f);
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
            horizon.Apply(false,true);
        }
        void ReleaseWriting(){
            if(journal)Destroy(journal);if(slip)Destroy(slip);if(horizon)Destroy(horizon);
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
        bool PaperButton(Rect r,string title,int size=31,TextAnchor align=TextAnchor.MiddleLeft,bool active=false){
            bool hover=Hot(r);
            Color c=active||hover?redInk:ink;
            Label(r,title,size,c,align,false,inkFont);
            if(hover||active){
                float len=Mathf.Min(size*title.Length,r.width);
                float x=align==TextAnchor.MiddleCenter?r.center.x-len*.5f:align==TextAnchor.MiddleRight?r.xMax-len:r.x;
                Fill(new Rect(x,r.center.y+size*.62f,len,1.7f),new Color(c.r,c.g,c.b,.64f));
            }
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
            Fade(a);GUI.DrawTexture(new Rect(0,h*.69f,w,h*.31f),horizon);
            if(photoMate){CompareFooter(w,h,a);return;}
            string thought=outcome??sim.Content(reading);
            bool old=departing!=null&&storyTime<.12f;
            float reveal=old?1-Ease(storyTime/.12f):Ease((storyTime-(departing==null?.36f:.12f))/.39f);
            if(Turnable&&ShowingReverse)thought=reading.id=="P13"?"说好了的。":reading.id=="P57"?"只写了一个字。":"最后那道题，倒是算完了。";
            if(zoomAim<=1.05f)Whisper(w,h*.862f,old?departing:thought,reveal,Screen.height<525?29:25);
            bool enabled=GUI.enabled;GUI.enabled=!lowering&&timer>.28f;
            float y=h-37,x=w-40;
            float quiet=Ease((hintAge-(HasPair?4:2.4f))/.72f);
            GUI.enabled=GUI.enabled&&quiet<.98f;
            Fade(a*(1-quiet));
            string exit=fromBook?"返回":stow?"收好":reading.portable?"放回":"返回";
            if(KeyHint(x,y,"E",exit,out x))Lower(false);
            if(HasPair&&KeyHint(x,y,"R","并排看",out x))ComparePhotos();
            if(CanTake&&KeyHint(x,y,"F","收进书包",out x))TakeInHand();
            if(CanUse&&KeyHint(x,y,CanTake?"Space":"F",sim.Verb(reading),out x))Perform();
            else if(Turnable&&KeyHint(x,y,"Space",ShowingReverse?"看正面":"翻到背面",out x))FlipPaper();
            string guide=macro?"滚轮细看":magnification>1.14f&&face?"拖动纸面    ·    滚轮缩放":board?"滚轮细看":"按住左键旋看    ·    滚轮缩放";
            if(x>355&&Event.current.mousePosition.y>h*.86f&&Screen.height>=490)Label(new Rect(40,y-20,x-52,40),guide,17,new Color(.95f,.96f,.98f,.78f),TextAnchor.MiddleLeft,false,keyFont);
            GUI.enabled=enabled;Fade(1);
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
        void PaperAt(float w,float h,Texture2D stock,float target,float lift){
            float s=Mathf.Min(w/stock.width,h*target/stock.height);
            float x=(w-stock.width*s)*.5f,y=(h-stock.height*s)*.5f+lift;
            Fill(new Rect(x+7,y+10,stock.width*s,stock.height*s),new Color(0,0,0,.254f));
            GUI.DrawTexture(new Rect(x,y,stock.width*s,stock.height*s),stock);
        }
        void Notes(float w,float h){
            if(!journal)journal=ChapterArtifacts.Load("Index");
            float a=Ease(timer/.35f);
            Fill(new Rect(0,0,w,h),new Color(.013f,.036f,.053f,a*.63f));
            Fade(a);
            float rise=(1-a)*59;
            var m=GUI.matrix;
            float s=Mathf.Min(w*.92f/1660,h*.855f/1060);
            float top=(h-s*1060)*.5f-14+rise;
            GUI.matrix=m*Matrix4x4.TRS(new Vector3((w-s*1660)*.5f,top,0),Quaternion.identity,new Vector3(s,s,1));
            PaperAt(1660,1060,journal,1,0);
            if(PaperButton(new Rect(941,87,125,94),"手记",38,TextAnchor.MiddleCenter,!bagOnly)) {if(bagOnly)SwitchPocket();}
            if(PaperButton(new Rect(1260,87,125,94),"书包",38,TextAnchor.MiddleCenter,bagOnly)) {if(!bagOnly)SwitchPocket();}
            int start=leafIndex*PerSpread;
            if(entries.Count==0){
                Label(new Rect(261,227,477,72),bagOnly?"只有几张糖纸。":"今天还没写下什么。",37,ink,TextAnchor.MiddleLeft,false,inkFont);
            }
            Fade(a*(.56f+.44f*Ease((timer-leafBeat)/.22f)));
            for(int j=0;j<PerSpread&&start+j<entries.Count;j++){
                var note=entries[start+j];
                int x=107+(j/8)*791,y=220+82*(j%8);
                Rect row=new Rect(x,y,640,82);
                bool hover=Hot(row);
                if(hover)Fill(row,new Color(.61f,.44f,.18f,.11f));
                Label(new Rect(x+6,y,120,82),note.x>12?"楼梯":(2600+note.r).ToString(),32,mutedInk,TextAnchor.MiddleCenter,false,inkFont);
                Label(new Rect(x+162,y,451,82),note.title,36,hover?redInk:ink,TextAnchor.MiddleLeft,false,inkFont);
                if(sim.Carried(note))Label(new Rect(x+584,y,57,82),"收",26,redInk,TextAnchor.MiddleCenter,false,inkFont);
                if(GUI.Button(row,GUIContent.none,GUIStyle.none)){Read(note,true);break;}
            }
            Fade(a);
            if(start>0&&PaperButton(new Rect(115,898,158,77),"前一页",33))TurnLeaf(-1);
            if(start+PerSpread<entries.Count&&PaperButton(new Rect(1167,898,191,77),"后一页",33,TextAnchor.MiddleCenter))TurnLeaf(1);
            for(int i=0;i<2;i++)Label(new Rect(319+i*791,902,204,76),"—  "+(leafIndex*2+i+1)+"  —",28,mutedInk,TextAnchor.MiddleCenter);
            GUI.matrix=m;
            Label(new Rect(46,h-61,w-280,57),"F   "+(bagOnly?"手记":"书包")+(entries.Count>16?"        滚轮  翻页":""),18,cream,TextAnchor.MiddleLeft,false,keyFont);
            if(KeyHint(w-42,h-34,"Tab","合上",out _))Walk();
            Fade(1);
        }
        void InkSlider(float y,string word,ref float value,float lo,float hi){
            Label(new Rect(144,y-39,292,78),word,38,ink,TextAnchor.MiddleLeft,false,inkFont);
            float t=(value-lo)/(hi-lo);
            var track=new Rect(469,y-34,585,68);
            var e=Event.current;int id=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseDown&&e.button==0&&track.Contains(e.mousePosition)){GUIUtility.hotControl=id;e.Use();}
            if(GUIUtility.hotControl==id){
                t=Mathf.Clamp01((e.mousePosition.x-track.x)/track.width);value=Mathf.Lerp(lo,hi,t);
                if(e.type==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
            }
            Fill(new Rect(track.x,y-3,track.width,3),new Color(.29f,.37f,.36f,.48f));
            Fill(new Rect(track.x,y-3,track.width*t,4),ink);
            float x=track.x+track.width*t;
            Label(new Rect(x-29,y-38,58,76),"●",34,redInk,TextAnchor.MiddleCenter,false,keyFont);
        }
        void Confirm(){confirmOrigin=mode;Change(ScreenMode.Confirm);}
        void Pages(float w,float h){
            if(mode==ScreenMode.Book){Notes(w,h);return;}
            float a=Ease(timer/.28f);
            if(!slip)slip=ChapterArtifacts.Load("Ledger");
            Fill(new Rect(0,0,w,h),new Color(.014f,.043f,.064f,a*.68f));
            var m=GUI.matrix;Fade(a);
            float s=Mathf.Min(w*.8f/1260,h*.68f/788);
            GUI.matrix=m*Matrix4x4.TRS(new Vector3((w-s*1260)*.5f,(h-s*788)*.5f+26*(1-a),0),Quaternion.identity,new Vector3(s,s,1));
            GUIUtility.RotateAroundPivot(-1.35f,new Vector2(630,394));
            Fill(new Rect(11,13,1260,788),new Color(0,0,0,.25f));GUI.DrawTexture(new Rect(0,0,1260,788),slip);
            if(mode==ScreenMode.Pause){
                Label(new Rect(143,115,724,77),"课间",57,ink,TextAnchor.MiddleLeft,false,inkFont);
                InkSlider(293,"音量",ref volume,0,1);InkSlider(371,"视角灵敏度",ref mouse,.3f,2f);
                if(PaperButton(new Rect(145,503,401,76),"回到本层入口",37))Recover();
                else if(PaperButton(new Rect(145,580,401,76),"重新开始",37))Confirm();
                else if(PaperButton(new Rect(145,657,401,76),"继续",41,TextAnchor.MiddleLeft,true))Walk();
                Label(new Rect(542,503,379,76),"Tab  手记    H  隐藏界面",26,mutedInk,TextAnchor.MiddleLeft,false,inkFont);
            }else{
                Label(new Rect(148,192,1001,76),"回到九月的午后？",51,ink,TextAnchor.MiddleLeft,false,inkFont);
                Label(new Rect(148,349,932,76),"重新开始会清空这一次的进度。",34,ink,TextAnchor.MiddleLeft,false,inkFont);
                if(PaperButton(new Rect(148,580,214,76),"取消",38,TextAnchor.MiddleLeft,true))Change(confirmOrigin);
                else if(PaperButton(new Rect(505,580,301,76),"重新开始",38))NewStory();
            }
            GUI.matrix=m;Fade(1);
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
            }else if(mode==ScreenMode.Crossing)Fill(new Rect(0,0,w,h),new Color(.96f,.98f,.985f,fogFade));
            else if(mode==ScreenMode.Read)Inspect(w,h);
            else if(mode==ScreenMode.Intro)StartPage(w,h);
            else Pages(w,h);
            GUI.matrix=m;GUI.color=tint;
        }
    }
}

