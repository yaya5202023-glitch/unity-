using UnityEngine;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        GUIStyle type;
        readonly Color ivory=new Color(.949f,.944f,.928f),amber=new Color(.94f,.63f,.64f),ice=new Color(.796f,.858f,.91f),
            muted=new Color(.713f,.753f,.803f),coal=new Color(.118f,.14f,.166f),stamp=new Color(.541f,.357f,.385f);
        static Color Alpha(Color c,float a){c.a*=a;return c;}
        void RectInk(float x,float y,float w,float h,Color c){
            if(w<=0||h<=0)return;
            var save=GUI.color;GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=save;
        }
        Texture2D captionShade;
        void Underlay(float x,float y,float width,float height,float weight){
            if(!captionShade){
                captionShade=Keep(new Texture2D(128,32,TextureFormat.RGBA32,false){name="字幕 / 柔边",wrapMode=TextureWrapMode.Clamp});
                var pixels=new Color32[4096];
                for(int v=0;v<32;v++)for(int u=0;u<128;u++){
                    float a=Ease((1-Mathf.Abs(u/63.5f-1))*3.25f)*Ease((1-Mathf.Abs(v/15.5f-1))*1.36f);
                    pixels[u+128*v]=new Color32(5,10,15,(byte)(a*255));
                }
                captionShade.SetPixels32(pixels);captionShade.Apply(false,true);
            }
            Color save=GUI.color;GUI.color=Alpha(Color.white,weight);
            GUI.DrawTexture(new Rect(x-width*.5f,y-height*.5f,width,height),captionShade);GUI.color=save;
        }
        void Word(string s,float x,float y,float w,float h,int size,Color c,TextAnchor side=TextAnchor.MiddleLeft,bool shadow=true,Font use=null){
            type.font=use?use:font;type.fontSize=size;type.alignment=side;
            if(shadow){
                type.normal.textColor=new Color(.014f,.036f,.031f,c.a*.88f);
                GUI.Label(new Rect(x+1,y+1.6f,w,h),s,type);
            }
            type.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),s,type);
        }
        void Center(string s,float x,float y,float w,float h,int size,Color c,bool shadow=true,Font use=null){
            Word(s,x-w*.5f,y-h*.5f,w,h,size,c,TextAnchor.MiddleCenter,shadow,use);
        }
        bool Button(string s,float x,float y,float w,float h){
            var rect=new Rect(x,y,w,h);bool hot=rect.Contains(Event.current.mousePosition);
            Tile(hot?"菜单_选中条":"菜单_普通分隔",x,hot?y:y+h-13,w,hot?h:13,Alpha(Color.white,hot?.91f:.52f));
            Center(s,x+w*.5f,y+h*.48f,w-5,h,hot?23:21,hot?Color.white:ivory,true,serif);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        void Slider(string label,float x,float y,float w,ref float value,float low,float high){
            Word(label,x,y-20,140,40,18,muted,TextAnchor.MiddleLeft,false);
            float left=x+130,len=w-195;
            var r=new Rect(left,y-17,len,34);
            var e=Event.current;int id=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseDown&&e.button==0&&r.Contains(e.mousePosition)){GUIUtility.hotControl=id;e.Use();}
            if(GUIUtility.hotControl==id){
                value=Mathf.Lerp(low,high,(e.mousePosition.x-left)/len);
                if(e.type==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
            }
            float k=Mathf.InverseLerp(low,high,value);
            RectInk(left,y,len,2,Alpha(ivory,.26f));RectInk(left,y,len*k,2,ice);RectInk(left+len*k-2,y-6,4,14,ivory);
            Word(value.ToString("0.00"),x+w-66,y-20,66,40,17,ivory,TextAnchor.MiddleRight,false);
        }
        static Matrix4x4 Spin(Matrix4x4 basis,float x,float y,float angle){
            var center=V(x,y,0);
            return basis*Matrix4x4.Translate(center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle))*Matrix4x4.Translate(-center);
        }
        string Goal=>data.finished?"铃声停了，走廊仍在延伸":!data.armed?"值班桌上有一把步枪":"想起的同学    "+ExamRules.Count(data.freed)+" / 3";
        void Hud(float w,float h){
            if(Event.current.type!=EventType.Repaint)return;
            if(conversation!=null){VisitorView(w,h);return;}
            if(readingNote){LetterView(w,h);return;}
            if(finishTime>0){FinishOverlay(w,h);return;}
            if(showID){Guide(w,h);return;}
            float x=w*.5f,y=h*.5f;
            if(bruise>0){
                RectInk(0,0,w,h,Alpha(stamp,bruise*.13f));
                var m=GUI.matrix;GUI.matrix=Spin(m,x,y,warningAngle);
                RectInk(x-33,y-95,66,3,Alpha(stamp,bruise));GUI.matrix=m;
            }
            if(!quiet){
                float fade=Ease((3.8f-t)/.95f);
                if(t<3.8f&&!data.armed)
                    Word("第 "+(2701+here)+" 考场",w*.052f,h*.071f,380,46,23,Alpha(ivory,fade),TextAnchor.MiddleLeft,true,serif);
                float pressure=Ease((53-health)/38);
                float pulse=.77f+.23f*Mathf.Cos(t*(3.6f+pressure*2));
                float a=(.32f+.46f*pressure+.16f*pulse)*(1-ads*.84f);
                Color ink=Alpha(Color.Lerp(ivory,amber,pressure),a);
                float u=w*.049f,v=h*.914f;
                float amplitude=.76f+.14f*pulse+pressure*.37f;
                Slice("HUD_理智波形",u,v-15*amplitude,113,30*amplitude,new Rect(96/310f,0,162/310f,38/62f),ink);
                if(lossFade>0&&lastLoss>0)
                    Word("理智  −"+lastLoss,u+12,v-43,174,32,16,Alpha(amber,Ease(lossFade*2)));
                if(prompt.Length>0&&(!data.armed||talk<=0)){
                    Underlay(x,h*.668f,Mathf.Min(502,prompt.Length*23+120),64,.57f);
                    Center(prompt,x,h*.668f,466,37,17,ivory);
                }else if(talk>0){
                    float fadeOut=Ease(talk*3);
                    Underlay(x,h*.816f,Mathf.Min(w*.88f,whisper.Length*28+165),100,.79f*fadeOut);
                    Center(whisper,x,h*.816f,w*.82f,53,21,Alpha(ivory,fadeOut),true,serif);
                }
                
            }

            if(intro>.001f)RectInk(0,0,w,h,Alpha(Color.black,Ease(intro)));
        }
        bool settings;
        void Menu(float w,float h){
            float top=h*.5f-191,left=w*.744f-128;
            if(controls){ControlPage(w,h);return;}
            if(failed||ending||confirm||settings){
                float m=w*.5f-256,n=h*.5f-201;
                Tile("容器_雾面板",m-62,n-35,636,470,Alpha(Color.white,.25f));
                Word(failed?"又听见上课铃了。":ending?"第三章    理想的校园":confirm?"重新开考？":"设  置",m,n,527,58,32,ivory,TextAnchor.MiddleLeft,true,serif);
                RectInk(m,n+75,512,1,Alpha(ivory,.4f));
                if(failed||ending){
                    Word(ending?"「同学，你好。请问新生报到处怎么走？」":"我认得这盏灯。刚才，明明已经走过这里。",m,n+97,525,50,20,ivory,TextAnchor.MiddleLeft,true,serif);
                    Word("最远门牌  "+(2701+data.furthest)+"      停摆的钟  "+data.stamps+"      消散的异常  "+data.kills,m,n+167,522,40,17,ice);
                    Word(data.reply?"那封信，终于有了回音。":"书页里还有没写完的话。",m,n+209,510,40,17,muted);
                    if(ending)Word("再走一遍，或许能找到那张空着的座签。",m,n+261,490,37,16,ice);
                    if(Button(ending?"E    回到考场":"E    从本间考场继续",m,n+342,252,54)){if(failed)Spawn(true);else ContinueHall();}
                    else if(Button("Esc    返回",m+284,n+342,226,54))Exit();
                }else if(confirm){
                    Word(data.finished?"下一次，留意那张空着的座签。":"第二章将从头开始，第一章的手记会保留。",m,n+128,512,70,19,ivory,TextAnchor.MiddleLeft,true,serif);
                    if(Button("取消",m,n+293,205,57))confirm=false;
                    else if(Button("重新开考",m+293,n+293,215,57)){data=RestartSheet();Spawn(false);Save();}
                }else{
                    Slider("音量",m,n+128,510,ref vol,0,1);
                    Slider("鼠标灵敏度",m,n+181,510,ref sensitivity,.3f,2f);
                    if(Button(data.steady?"稳定灯光    开":"稳定灯光    关",m,n+226,234,56)){data.steady=!data.steady;LightField();reflection.Invalidate();Save();}
                    else if(Button("步行晃动    "+(data.motion==2?"标准":data.motion==1?"轻微":"关"),m+278,n+226,234,56)){data.motion=(data.motion+2)%3;Save();}
                    else if(Button("返 回",m+133,n+328,246,56)){settings=false;Save();}
                }
                return;
            }
            float l=w*.098f,baseLine=h*.59f;
            Word("第  二  章",l+3,baseLine-49,410,33,17,ice,TextAnchor.MiddleLeft,true,serif);
            Word("混乱的考场",l,baseLine-8,522,78,47,ivory,TextAnchor.MiddleLeft,true,serif);
            RectInk(l+4,baseLine+88,64,1,Alpha(ivory,.66f));
            Word("第 "+(2701+here)+" 考场       "+(data.secondVisit?"重考":"初考")+"       已归还  "+ExamRules.Count(data.freed)+" / 3",l+4,baseLine+111,492,38,18,ice);
            Tile("图标_波形",left+105,top-16,53,53,ice);
            if(Button("继  续",left,top+53,262,56))Pause(false);
            else if(Button("操作说明",left,top+116,262,56))controls=true;
            else if(Button("设  置",left,top+179,262,56))settings=true;
            else if(Button(data.finished?"再次开考":"重新开考",left,top+242,262,56))confirm=true;
            else if(Button("保存并返回",left,top+305,262,56))Exit();
        }
        bool controls;
        static readonly string[] ControlKeys={"W A S D","Shift / Ctrl / 空格","E / F","鼠标左键 / 右键","R / B / V","1 / 2 / 滚轮","T / H","按住 Tab"};
        static readonly string[] ControlLabels={"移动","跑步、蹲下、跳跃","拾取或回应、指出门牌有误","开火、瞄准","装填、切换射击模式、检视","切换武器","手电、隐藏界面","A / D 翻页，W / S 重读夹页"};
        void ControlPage(float w,float h){
            float x=w*.5f-336,y=h*.5f-224;
            Word("操作说明",x,y,480,53,30,ivory,TextAnchor.MiddleLeft,true,serif);
            RectInk(x,y+71,672,1,Alpha(ivory,.45f));
            for(int i=0;i<ControlKeys.Length;i++){
                Word(ControlKeys[i],x,y+91+39*i,230,34,18,ice);
                Word(ControlLabels[i],x+242,y+91+39*i,455,34,19,ivory);
            }
            if(Button("返 回",w*.5f-100,y+412,200,52))controls=false;
        }
        void OnGUI(){
            if(!ready||exiting)return;
            if(type==null)type=new GUIStyle(GUI.skin.label){padding=new RectOffset(),margin=new RectOffset(),clipping=TextClipping.Clip,wordWrap=false,richText=false};
            var saved=GUI.matrix;var tint=GUI.color;GUI.color=Color.white;
            float scale=Mathf.Max(.1f,Mathf.Min(Screen.height/810f,Screen.width/1080f));
            GUI.matrix=Matrix4x4.Scale(V(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            DrawWave(w,h);
            GUI.matrix=saved;GUI.color=tint;
        }
    }
}