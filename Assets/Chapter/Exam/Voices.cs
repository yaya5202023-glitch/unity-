using System.Collections.Generic;
using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        // A pair always has one story witness. The remaining seat is optional.
        // Its identity cannot change when the pool is recycled or a save is loaded.
        const int Peer=0, Forgery=1, Margin=2, RadiusSlots=9;
        Bay conversation;
        string testimony;
        float lossFade;
        int lastLoss;
        static readonly string[] PeerLines={
            "我在门外站了十分钟。进去以后，还是把名字写错了。",
            "早上我妈煮了两个鸡蛋。我一路攥着，忘了吃。",
            "楼下的车铃响了。我以为是我爸，差点就交卷了。",
            "他们把后门锁了。可我还是听见有人在那儿等我。",
            "昨天我又梦见交白卷。醒来的时候，手里还握着笔。",
            "我在准考证后面画了张地图。从这里到家，一共六个路口。"
        };
        static int Visitor(long id,int seed){
            long pair=id/2;
            if(pair<3)return (int)pair;
            int order=(int)(ExamRules.Draw(pair/3,seed,81)%3);
            return (order+(int)(pair%3))%3;
        }
        void ReadyVisitors(){
            data.returnedAt ??= new List<long>();
            if(data.metAt==null||data.metAt.Length!=3)data.metAt=new long[3];
            for(int i=0;i<3;i++){
                long mark=data.metAt[i];
                if(mark<=0||mark>1000000000000L||ExamRules.Witness(mark-1,data.seed)!=i)data.metAt[i]=0;
            }
            data.spoken ??= new List<long>();
            data.settled ??= new List<long>();
            data.unmasked ??= new List<long>();
            data.defeated ??= new List<long>();
            conversation=null;lossFade=0;
        }
        Sheet RestartSheet(){
            bool next=data.finished||data.secondVisit;
            return new Sheet{steady=data.steady,motion=data.motion,secondVisit=next,
                pinkClue=next&&data.pinkClue,seatTag=next&&data.seatTag};
        }
        int MistColour(Bay b){
            if(b.witness>=0&&data.returnedAt.Contains(b.id))return 5;
            if(b.witness>=0)return (data.keepsakes&(1<<b.witness))==0?0:1;
            return b.visitor==Margin?2:3;
        }
        void ColourSpirit(Bay b){
            int colour=MistColour(b);
            if(colour==b.tint)return;
            b.tint=colour;
            foreach(Transform p in b.spirit)
                p.GetComponent<MeshFilter>().sharedMesh=fogSheets[colour==3&&p.GetSiblingIndex()==1?4:colour];
        }
        void PayAttention(int amount,bool canFall=false){
            int old=Mathf.CeilToInt(health);
            health=Mathf.Max(canFall?0:1,health-amount);
            lastLoss=old-Mathf.CeilToInt(health);lossFade=1.6f;still=0;
            if(health<=0){failed=true;Lock(false);}
        }
        void Hear(Bay b){
            if(data.settled.Contains(b.id)){
                Say(b.visitor==Margin?(data.seatTag?"座签还在我这里。":"空椅子还在她身旁。"):
                    b.visitor==Forgery?"她不再答到。":PeerLines[(int)(ExamRules.Draw(b.id,data.seed,86)%PeerLines.Length)],3.6f);
                return;
            }
            conversation=b;pressBuffer=0;triggerGuard=true;prompt="";talk=0;
            int line=(int)(ExamRules.Draw(b.id,data.seed,86)%PeerLines.Length);
            if(b.visitor==Margin)
                testimony=data.secondVisit?"上次你坐在这里。那张空白的座签，还替你留着。":"名单上少了一个人。下次来，翻一翻我的座签。";
            else {
                long room=2701+b.id;
                string words=PeerLines[line];
                if(b.visitor==Forgery){
                    room+=1+(long)(ExamRules.Draw(b.id,data.seed,87)%3);
                    words="别回头看门牌。你只要替我答到就好。";
                }
                testimony="这里是 "+room+" 考场。"+words;
            }
            lossFade=0;
            if(!data.spoken.Contains(b.id)){data.spoken.Add(b.id);PayAttention(4);Save();}
            Play("paper",.3f,.81f);
        }
        void AnswerVisitor(bool dispute,bool leave=false){
            var b=conversation;if(b==null)return;
            conversation=null;triggerGuard=true;pressBuffer=0;skip=.19f;
            if(leave)return;
            if(data.settled.Contains(b.id))return;
            data.settled.Add(b.id);
            if(b.visitor==Margin){
                data.pinkClue=true;
                if(data.secondVisit)data.seatTag=true;
                Say(data.secondVisit?"座签的背面，是我的笔迹。":"她把空椅子，往我这边推了推。",3.4f);
                Play("bell",.19f,.87f);
            }else if(b.visitor==Forgery){
                if(dispute){
                    data.unmasked.Add(b.id);SpawnTargets();
                    grace=Mathf.Max(grace,.8f);Play("paper",.74f,1.36f);
                    Say("那不是这间教室的门牌。",2.3f);
                }else{
                    PayAttention(32,true);bruise=1;shake=.85f;warningAngle=0;
                    Play("hurt",.56f,.78f);Say("她用我的声音，答了一声「到」。",3.6f);
                }
            }else{
                if(dispute)PayAttention(6);
                Say(dispute?"他指了指门外，没再说话。":"我坐了一会儿，等他的手不再发抖。",3.6f);
            }
            foreach(var slot in bays)RefreshMemories(slot);
            Save();
        }
        void VisitorView(float w,float h){
            bool pink=conversation.visitor==Margin;
            float x=w*.5f-455,y=h*.71f;
            Underlay(w*.5f,y+90,1150,298,.51f);
            Tile("对话_底板",x-38,y-16,986,201,Alpha(Color.white,.39f));
            RectInk(x+46,y+54,62,1,Alpha(pink?amber:ice,.6f));
            Word("第 "+(2701+here)+" 考场",x+47,y+14,460,41,19,pink?new Color(1,.79f,.89f):ice,TextAnchor.MiddleLeft,true,serif);
            Word("「"+testimony+"」",x+41,y+57,846,58,21,ivory,TextAnchor.MiddleLeft,true,serif);
            string reply=pink?(data.secondVisit?"E   收好座签":"E   记下这句话"):"E   相信对方        F   指出门牌不对";
            Word(reply+"        Esc   离开",x+46,y+112,820,40,16,ivory);
            if(lossFade>0&&lastLoss>0)Word("理智  −"+lastLoss,x+670,y+16,185,36,17,amber,TextAnchor.MiddleRight);
        }
    }
}
