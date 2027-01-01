using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        bool showID;
        Texture2D idPicture;
        void ShowPass(){
            if(idPicture)return;
            // Placeholder portrait. No second copy of the avatar, iris mesh or
            // camera is loaded when the player checks their identification.
            idPicture=Keep(new Texture2D(150,180,TextureFormat.RGBA32,false){name="未登记"});
            var px=new Color32[150*180];
            for(int y=0;y<180;y++)for(int x=0;x<150;x++){
                float a=x-74.5f,h=y-111;
                float mask=Mathf.Min((a*a+h*h)/1000f,(a*a/3920f)+(y-6)*(y-6)/3330f);
                float u=1-Ease((mask-.952f)/.073f);
                var col=Color.Lerp(new Color(.68f,.736f,.772f),new Color(.881f,.9f,.903f),u);
                if(y==39||y==40||y==96)col*=.91f;
                col.a=1;px[y*150+x]=col;
            }
            idPicture.SetPixels32(px);idPicture.Apply(false,true);
        }
        Texture2D stationery;
        Vector2 letterOrigin;
        bool puttingAway;
        float pickedAt,pocketAt,pocketStart;
        float LetterWeight=>test?1:Ease((Time.unscaledTime-pickedAt)/.39f);
        void LetterView(float w,float h){
            if(!stationery)stationery=Keep(ChapterArtifacts.Load("Verso"));
            float t=puttingAway?pocketStart:LetterWeight;
            float away=puttingAway?Ease((Time.unscaledTime-pocketAt)/.28f):0;
            Vector2 pos=Vector2.Lerp(letterOrigin,new Vector2(.5f,.48f),t);
            pos=Vector2.Lerp(pos,new Vector2(.31f,1.22f),away);
            float scale=Mathf.Lerp(.095f,1.14f,t)*(1-away*.82f);
            var saved=GUI.matrix;
            GUI.matrix=saved*Matrix4x4.TRS(V(pos.x*w,pos.y*h,0),Quaternion.Euler(0,0,Mathf.Lerp(-11,-1.6f,t)+7*away),V(scale,scale,1));
            const float x=-335,y=-213;
            RectInk(x+5,y+8,670,426,Alpha(coal,.27f));
            GUI.DrawTexture(new Rect(x,y,670,426),stationery);
            RectInk(x+69,y,1,426,Alpha(stamp,.25f));
            Word(Letters[openPage],x+94,y+28,537,47,28,coal,TextAnchor.MiddleLeft,false,serif);
            for(int i=0;i<6;i++){
                float line=y+91+40*i;
                RectInk(x+39,line+37,588,1,Alpha(coal,.16f));
                Word(Notes[openPage][i],x+94,line,539,39,19,coal,TextAnchor.MiddleLeft,false,serif);
            }
            Word(Objects[openPage],x+94,y+350,501,40,18,stamp,TextAnchor.MiddleRight,false,serif);
            GUI.matrix=saved;
        }
        void Pass(float x,float y){
            ShowPass();
            RectInk(x,y,248,432,new Color(.91f,.928f,.93f));
            RectInk(x+13,y+12,222,1,Alpha(coal,.52f));
            Center("准  考  证",x+124,y+43,220,46,25,coal,false,serif);
            GUI.DrawTexture(new Rect(x+49,y+79,150,180),idPicture,ScaleMode.StretchToFill,false);
            Word("姓名     # ?  ×  %  /",x+31,y+268,207,34,17,coal,TextAnchor.MiddleLeft,false);
            Word("考号     7F / ?? 3E _",x+31,y+300,207,34,17,coal,TextAnchor.MiddleLeft,false);
            Word("考场     % ?  X  #  ? ",x+31,y+332,207,34,17,coal,TextAnchor.MiddleLeft,false);
            RectInk(x+31,y+377,183,1,Alpha(coal,.25f));
            for(int j=0;j<60;j++)RectInk(x+34+j*3,y+390,1+(j%5*7)%3,18,Alpha(coal,.79f));
        }
        void FinishOverlay(float w,float h){
            if(finishTime<2.33f)Underlay(w*.5f,h*.8f,795,94,.68f);
            if(finishTime<2.33f)Center(Answers[lastReturned],w*.5f,h*.8f,w*.88f,50,22,ivory,true,serif);
            if(finishTime>3.02f&&finishTime<4.1f)Center("「你怎么还在这里？」",w*.5f,h*.79f,w*.88f,50,23,ivory,true,serif);
            RectInk(0,0,w,h,Alpha(Color.black,Ease((finishTime-4.03f)/.5f)));
            if(finishTime>5.24f)
                Center("第三章    /    理想的校园",w*.5f,h*.5f,w*.88f,56,27,Alpha(ivory,Ease((finishTime-5.24f)/.91f)),false,serif);
        }
        static readonly string[] Tabs={"失物","夹页","考场记录"};
        static readonly string[] EchoText={
            "翅膀里面，写着一个被划掉的日期。",
            "笔帽上有一圈很浅的牙印。",
            "最后一排有人刚好闭了眼。"
        };
        void TurnIndex(int step){
            bagPage=(bagPage+step+3)%3;
            if(bagPage==1&&(data.clues&(1<<noteIndex))==0)BrowseNote(1);
            Play("paper",.17f,1.07f);
        }
        void BrowseNote(int step){
            if((data.clues&7)==0)return;
            for(int n=0;n<3;n++){
                noteIndex=(noteIndex+3+step)%3;
                if((data.clues&(1<<noteIndex))!=0)break;
            }
        }
        string ReturnedWhere(int index){
            foreach(long id in data.returnedAt)
                if(ExamRules.Witness(id,data.seed)==index)return "留在 "+(2701+id)+" 考场";
            return "已归还";
        }
        string ObjectPlace(int index){
            int bit=1<<index;
            if((data.freed&bit)!=0)return ReturnedWhere(index);
            bool carried=(data.keepsakes&bit)!=0;
            long mark=data.metAt[index];
            if(mark==0)return carried?"随身":"未找到";
            return (carried?"随身　·　":"")+"在 "+(2700+mark)+" 见过她";
        }
        void LostAndFound(float x,float y){
            for(int j=0;j<3;j++){
                float v=y+90+j*93;
                bool found=(data.keepsakes&(1<<j))!=0,done=(data.freed&(1<<j))!=0;
                var ink=done?ice:ivory;
                if(found)Belonging(x+55,v+43,j,Alpha(ink,done?.6f:.94f));
                else Word("0"+(j+1),x+32,v+9,70,55,28,Alpha(muted,.65f),TextAnchor.MiddleLeft,true,serif);
                bool asked=(data.asked&(1<<j))!=0;
                Word(found||asked||done?Objects[j]:"……",x+127,v+1,190,41,23,ink,TextAnchor.MiddleLeft,true,serif);
                Word(ObjectPlace(j),x+307,v+6,293,30,16,done?ice:muted,TextAnchor.MiddleRight);
                string line=done?Answers[j]:found?EchoText[j]:asked?Requests[j]:" ";
                Word(line,x+129,v+39,484,38,17,Alpha(ice,.93f),TextAnchor.MiddleLeft,true,serif);
                if(j<2)RectInk(x+126,v+84,475,1,Alpha(ivory,.14f));
            }
        }
        void ReadBack(float x,float y){
            if((data.clues&7)==0){
                Word("还没有收到那几页纸。",x+17,y+132,556,50,25,ivory,TextAnchor.MiddleLeft,true,serif);
                Word("讲台尽头的小桌上，压着几份没有交的卷子。",x+18,y+211,557,44,18,ice);
                return;
            }
            int page=noteIndex;
            Word(Letters[page],x+14,y+83,450,51,25,ivory,TextAnchor.MiddleLeft,true,serif);
            if(ExamRules.Count(data.clues)>1)
                Word("W / S    换页",x+415,y+91,181,36,15,ice,TextAnchor.MiddleRight);
            for(int j=0;j<6;j++)
                Word(Notes[page][j],x+16,y+141+35*j,576,35,19,ivory,TextAnchor.MiddleLeft,true,serif);
        }
        void Register(float x,float y){
            Word("第 "+(2701+here)+" 考场",x+13,y+94,345,43,26,ivory,TextAnchor.MiddleLeft,true,serif);
            Word("理智    "+Mathf.CeilToInt(health)+" %",x+348,y+98,247,39,19,health>33?ice:amber,TextAnchor.MiddleRight);
            Word(Goal+"　　停摆的钟    "+data.stamps,x+15,y+151,574,36,18,ice);
            Word(waitingInHall?"走廊里，好像有人在等我。":
                data.finished?"那三样东西，都留在她们的课桌上了。":
                data.asked!=0?"见过她们的地方，我记在失物旁边了。":"蓝雾在等失物。变成金色时，就能把东西还给她了。",
                x+16,y+193,590,34,17,ivory,TextAnchor.MiddleLeft,true,serif);
            RectInk(x+15,y+251,584,1,Alpha(ivory,.17f));
            if(data.armed){
                Word("留白    "+(data.single?"单发":"连发"),x+15,y+275,223,38,18,ivory);
                Word(data.rounds+" / "+data.reserve,x+156,y+275,113,38,19,ice,TextAnchor.MiddleRight);
                Word("退潮    泵动",x+330,y+275,208,38,18,ivory);
                Word(data.shells+" / "+data.box,x+477,y+275,113,38,19,ice,TextAnchor.MiddleRight);
            }
            Word(data.seatTag?"座签背面，是我的笔迹。":data.pinkClue?"下次见面，记得翻一翻座签。":
                "有的人，会把考场的门牌念错。",x+14,y+318,575,33,17,muted,TextAnchor.MiddleLeft,true,serif);
        }
        void Guide(float w,float h){
            float x=.5f*w-152,y=.5f*h-218;
            var before=GUI.matrix;
            GUI.matrix=Spin(before,x-212,y+207,-3.8f);
            RectInk(x-328,y+14,249,431,Alpha(coal,.71f));
            Pass(x-337,y);
            GUI.matrix=before;
            for(int j=0;j<3;j++){
                float left=x+15+j*156;
                bool active=bagPage==j;
                Word(Tabs[j],left,y+6,154,47,active?24:19,active?ivory:muted,TextAnchor.MiddleLeft,true,serif);
                if(active)RectInk(left,y+64,48,2,ivory);
            }
            RectInk(x+15,y+65,584,1,Alpha(ivory,.24f));
            if(bagPage==0)LostAndFound(x,y);
            else if(bagPage==1)ReadBack(x,y);
            else Register(x,y);
            RectInk(x+15,y+377,584,1,Alpha(ivory,.24f));
            Word(bagPage==1?"收起的夹页   "+ExamRules.Count(data.clues)+" / 3":"归还的失物   "+ExamRules.Count(data.freed)+" / 3",x+15,y+391,323,36,16,ice);
            Word("A / D    翻页      松开 Tab 收起",x+300,y+391,299,36,15,muted,TextAnchor.MiddleRight);
        }
    }
}
