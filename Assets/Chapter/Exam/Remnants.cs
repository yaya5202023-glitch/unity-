using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        Mesh envelope;
        readonly Mesh[] fogSheets=new Mesh[6];
        Material vapour;
        Transform apparition,rifleTable,tableWeapon;
        float finishTime;
        bool readingNote;
        int openPage,lastReturned;
        static readonly string[] Objects={"纸鹤","蓝笔","合照"};
        static readonly string[] Letters={"练习本的背面","医务室门口的请假条","一直没寄出的信"};
        static readonly string[][] Notes={
            new[]{"老师说，只要再坚持一个月。","这句话我在九月听过。今天已经是六月了。","","夜里闭上眼，楼下的跑操声还在响。","我把那一页折成了鹤。","替我飞出去一会儿吧。"},
            new[]{"姓名那一栏，笔尖在纸上停了很久。","","每次进考场，胸口就像被什么压住。","医生问我，从哪天开始的。","我记得每次考试的分数。","那一天，却怎么也记不起来。"},
            new[]{"拍毕业照的时候，我在你身后踮了脚。","摄影师喊到三，我就又站回去了。","","要是那天我问了，你会等我一起回家吗？","","信封上只写了一个班级。"}
        };
        static readonly string[] Requests={
            "「那只纸鹤，翅膀里面还有字。你翻过讲台边的旧卷吗？」",
            "「蓝笔借你了。我得填张假条，能找回来吗？」",
            "「那张合照……别裁掉最后一排，好吗？」"
        };
        static readonly string[] Answers={
            "窗子开了。今天，让它自己选个方向吧。",
            "我替你交了假条。去睡一觉，笔我先收着。",
            "我在信的背面写下，「好。我在楼下等你。」"
        };
        Mesh HazeQuad(int colour,float alpha){
            var q=Keep(new Mesh{name="柔雾"});
            q.vertices=new[]{V(-.5f,-.5f,0),V(-.5f,.5f,0),V(.5f,.5f,0),V(.5f,-.5f,0)};
            q.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            var c=ExamMesh.Paint(colour);c.a=(byte)(255*alpha);
            q.colors32=new[]{c,c,c,c};q.triangles=new[]{0,1,2,0,2,3};return q;
        }
        void MakeMemories(){
            var haze=Keep(new Texture2D(128,128,TextureFormat.RGBA32,true){name="雾团 / 软边",wrapMode=TextureWrapMode.Clamp});
            var pixels=new Color32[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                float u=x/63.5f-1,v=y/63.5f-1;
                float n=Mathf.PerlinNoise(4+u*3,5+v*3)*.67f+Mathf.PerlinNoise(9+u*6,4+v*6)*.33f;
                float rad=u*u+v*v;
                float billow=Mathf.PerlinNoise(11+u*9,26+v*9);
                float strength=Ease((1-rad)*1.14f)*Mathf.Exp(-rad*1.54f)*(.06f+n*1.04f+billow*.39f);
                pixels[x+y*128]=new Color32(255,255,255,(byte)(Mathf.Clamp01(strength)*255));
            }
            haze.SetPixels32(pixels);haze.Apply(true,true);
            vapour=Keep(new Material(letters){name="执念 / 低对比",mainTexture=haze});
            fogSheets[0]=HazeQuad(0x6fb0ce,.48f);
            fogSheets[1]=HazeQuad(0xffd35e,.52f);
            fogSheets[2]=HazeQuad(0xff89bf,.52f);
            fogSheets[3]=HazeQuad(0x10121b,.92f);
            fogSheets[4]=HazeQuad(0xabb6ca,.46f);
            fogSheets[5]=HazeQuad(0xf4f6f9,.57f);
            apparition=Cloud(transform,3,true);
            apparition.gameObject.SetActive(false);

            var b=build;
            b.Box(0,.013f,0,.295f,.026f,.37f,0x77604c);
            b.Box(0,.03f,0,.281f,.023f,.35f,Paper,0,0,4);
            b.Box(0,.048f,.021f,.245f,.016f,.172f,0xf6ebd0,0,0,-9);
            b.Box(0,.057f,.022f,.242f,.002f,.009f,0xbd5044,0,0,-9);
            b.Box(.06f,.06f,.049f,.026f,.005f,.028f,Red);
            b.Tube(V(-.107f,.062f,-.032f),V(.066f,.062f,-.102f),.006f,.006f,0x33587a,10);
            envelope=Bake("没有交上去的那页");MakeDeposits();
            foreach(var bay in bays){
                bay.spirit=Cloud(bay.root,0,false);
                bay.slip=Part(bay.root,"未交卷",envelope,pageInk);
                bay.returned=Part(bay.root,"留在原位的失物",deposits[0],pageInk).GetComponent<MeshFilter>();
            }
            // A real copy of the rifle sits on the first duty desk. Avoid cloning
            // the camera rig, its arms, or any of the player's input components.
            rifleTable=Child("值班桌",bays[0].root,V(1.36f,0,2.9f));
            b.Box(0,.792f,0,1.27f,.057f,.65f,0x938a7a);
            b.Box(0,.782f,-.324f,1.263f,.019f,.009f,Trim);
            b.Box(0,.782f,.324f,1.263f,.019f,.009f,Trim);
            for(int i=0;i<3;i++){
                b.Box(-.417f+i*.415f,.695f,-.312f,.402f,.124f,.017f,0x758080);
                b.Box(-.417f+i*.415f,.70f,-.335f,.11f,.022f,.03f,0x2e3841);
            }
            b.Box(.445f,.825f,.123f,.272f,.008f,.268f,0xefe8d7,0,0,-9);
            b.Box(.44f,.83f,.20f,.152f,.003f,.017f,Trim,0,0,-9);
            for(int i=0;i<4;i++)b.Box(.451f,.83f,.148f-i*.026f,.194f,.002f,.003f,Trim,0,0,-9);
            b.Box(0,.701f,0,1.21f,.14f,.615f,0x535f62);
            for(int i=-1;i<2;i+=2)for(int j=-1;j<2;j+=2)b.Box(i*.56f,.35f,j*.251f,.05f,.7f,.05f,Trim);
            Part(rifleTable,"桌",Bake("值班桌"),interior);
            SolidAt(rifleTable,V(0,.41f,0),V(1.27f,.82f,.65f));
            var rest=tableWeapon=Child("留白 / 待领取",rifleTable,V(-.21f,.873f,-.004f));
            rest.localRotation=Quaternion.Euler(0,90,90);
            var rifle=models[0];
            foreach(Transform node in rifle.root.GetComponentsInChildren<Transform>(true)){
                var mf=node.GetComponent<MeshFilter>();
                if(!mf||node==rifle.flame||node.IsChildOf(rifle.arm)||node.name.Contains("袖")||node.name.Contains("手")||node.name=="镜面刻点")continue;
                var original=node.GetComponent<MeshRenderer>().sharedMaterial;
                var child=Part(rest,node.name,mf.sharedMesh,original==weaponPaint?pageInk:original);
                child.localPosition=rifle.root.InverseTransformPoint(node.position);
                child.localRotation=Quaternion.Inverse(rifle.root.rotation)*node.rotation;
            }
        }
        Transform Cloud(Transform parent,int kind,bool end){
            var cloud=Child(end?"异常体":"执念体",parent);
            for(int i=0;i<(end?16:8);i++){
                var p=Part(cloud,"薄雾",fogSheets[kind],vapour,default,0);
                p.localScale=i==0?V(.59f,.68f,1):V(.84f,1.12f,1);
            }
            return cloud;
        }
        void MoveCloud(Transform root,float at,bool last){
            for(int i=0;i<root.childCount;i++){
                var p=root.GetChild(i);
                float u=i*2.4f+at*.42f;
                float swell=1+.085f*Mathf.Sin(at*1.86f+i);
                float x=(i<2?.023f:.155f)*Mathf.Sin(u),y=(i==0?.63f:.327f*Mathf.Cos(u*.72f))+.047f*Mathf.Sin(at+i);
                float w=i==0?.62f:i%2==0?.74f:1.08f;
                float h=i==0?.68f:i==1?1.72f:1.13f;
                if(last&&i>=8){
                    float side=i%2==0?1:-1;
                    x=side*(i<10?.16f:i<12?.248f:i<14?.095f:.108f);
                    y=i<10?.33f:i<12?.072f:i<14?-.38f:-.83f;
                    h=i<10?.83f:i<12?1.06f:i<14?.68f:.82f;
                    w=i<10?.25f:i<12?.17f:i<14?.47f:.169f;
                }
                if(last&&i<8){x*=.47f;w*=.77f;if(i==0)w=.45f;}
                p.localPosition=V(x,y,(last?.084f:.198f)*Mathf.Sin(u*.86f));
                p.localScale=V(w*swell,h/swell,1);
                p.localRotation=Quaternion.Euler(0,0,last&&i>=8?3*Mathf.Sin(u):12*Mathf.Sin(u+.1f*i));
            }
        }
        void PlaceMemories(Bay b){
            b.witness=ExamRules.Witness(b.id,data.seed);
            b.token=ExamRules.Keepsake(b.id);
            b.spirit.localPosition=V(7.02f*b.side,1.14f,1.67f);
            b.slip.localPosition=V(8.79f*b.side,.841f,1.12f);
            b.slip.localRotation=Quaternion.Euler(0,-b.side*21,0);
            b.visitor=b.witness<0?Visitor(b.id,data.seed):-1;
            MoveCloud(b.spirit,t,false);
        }
        void RefreshMemories(Bay b){
            bool present;
            if(b.witness>=0){
                // A rescued student belongs to this physical room. Repeated opportunities
                // further down the corridor must not produce extra white copies.
                present=(data.freed&(1<<b.witness))==0||data.returnedAt.Contains(b.id);
            }else if(b.visitor==Margin){
                present=data.settled.Contains(b.id)||!(data.secondVisit?data.seatTag:data.pinkClue);
            }else present=!data.unmasked.Contains(b.id);
            b.spirit.gameObject.SetActive(present);
            if(present)ColourSpirit(b);
            b.slip.gameObject.SetActive(b.token>=0&&(data.clues&(1<<b.token))==0);
            MarkDesk(b);
            if(b==bays[0])rifleTable.gameObject.SetActive(b.id==0);
        }
        void AnimateMemories(){
            foreach(var b in bays){
                if(!b.spirit.gameObject.activeSelf||System.Math.Abs(b.id-here)>1)continue;
                var delta=b.spirit.position-cam.transform.position;
                if(delta.sqrMagnitude>.01f)b.spirit.rotation=Quaternion.LookRotation(delta);
                MoveCloud(b.spirit,t+(float)(b.id%71),false);
            }
        }
        void SetArmed(bool state){
            data.armed=state;view.gameObject.SetActive(state);
            tableWeapon.gameObject.SetActive(!state);
            if(state)triggerGuard=true;
        }
        void TakeGun(){
            if(data.armed)return;
            SetArmed(true);skip=.26f;grace=Mathf.Max(2,grace);
            Play("in",.51f,.86f);Say("挂在上面的是……我折的那只吗？",3);
            Save();
        }
        void ReadSlip(int index){
            if((data.clues&(1<<index))==0)PayAttention(3);
            var bay=Find(here);
            var source=bay.slip.gameObject.activeInHierarchy?bay.slip:bay.spirit;
            var at=cam.WorldToViewportPoint(source.position);
            letterOrigin=at.z>0?new Vector2(Mathf.Clamp01(at.x),1-Mathf.Clamp01(at.y)):new Vector2(.5f,.7f);
            pickedAt=Time.unscaledTime;puttingAway=false;
            openPage=noteIndex=index;readingNote=true;pressBuffer=0;triggerGuard=true;
            data.keepsakes|=1<<index;data.clues|=1<<index;
            foreach(var b in bays)RefreshMemories(b);
            Play("paper",.56f,.9f);Save();
        }
        void CloseNote(){
            readingNote=puttingAway=false;skip=.23f;grace=Mathf.Max(grace,1.5f);
            Say("把"+Objects[openPage]+"夹进了手记。",2);
        }
        void Resolve(Bay b){
            int w=b.witness;
            if(w<0)return;
            if((data.freed&(1<<w))!=0){Say(Answers[w],3);return;}
            // Record a meeting only on interaction. Streaming a room reveals nothing.
            bool moved=data.metAt[w]!=b.id+1;
            data.metAt[w]=b.id+1;
            if(w==2&&(data.clues&4)==0&&(data.keepsakes&4)!=0){
                ReadSlip(2);return;
            }
            if(!ExamRules.Return(w,data.keepsakes,ref data.freed)){
                bool first=(data.asked&(1<<w))==0;
                if(first){data.asked|=1<<w;PayAttention(2);}
                if(first||moved)Save();
                Say(Requests[w],4.3f);return;
            }
            data.returnedAt.Add(b.id);lastReturned=data.lastReturned=w;if(w==2)data.reply=true;
            data.clues|=1<<w;
            Play("paper",.51f,.72f);Play("bell",.29f,1.16f);
            health=Mathf.Min(100,health+18);grace=4.3f;
            foreach(var item in bays)RefreshBay(item);
            Say(Answers[w],4);Save();
            if(data.freed==7)BeginFinale();
        }
        bool waitingInHall;
        float arrivedAt;
        Vector3 approachStart;
        void BeginFinale(){
            if(waitingInHall||finishTime>0||data.finished)return;
            // The corridor is visible through a door. The visitor exists in the same
            // depth-tested world as the desks, never in the weapon camera.
            waitingInHall=true;arrivedAt=t;ClearThreats();ClearFX();pressBuffer=0;
            float z=Z(here)+8.55f;
            if(Mathf.Abs(Position.z-z)<4.2f&&Mathf.Abs(Position.x)<3.5f)z+=Span;
            apparition.position=V(-Find(here).side*.59f,1.11f,z);
            apparition.localScale=Vector3.one*.018f;
            apparition.gameObject.SetActive(true);MoveCloud(apparition,t,true);
        }
        void FaceVisitor(){
            var axis=Vector3.ProjectOnPlane(apparition.position-cam.transform.position,Vector3.up);
            if(axis.sqrMagnitude>.0001f)apparition.rotation=Quaternion.LookRotation(axis);
            MoveCloud(apparition,t,true);
        }
        void FollowVisitor(){
            float age=t-arrivedAt;
            apparition.localScale=Vector3.one*Mathf.Lerp(.018f,1,Ease(age/1.42f));
            FaceVisitor();
            if(age<1.4f)return;
            // She stays on the open centreline instead of walking through walls.
            var p=apparition.position;
            var target=V(0,1.11f,Position.z);
            if(Mathf.Abs(Position.x)>2.20f)target.z=Z(here)+2.46f;
            if(Mathf.Abs(p.z-target.z)>1.52f||Mathf.Abs(p.x)>.12f){
                float speed=Mathf.Abs(p.z-target.z)>8?6.6f:1.48f;
                apparition.position=Vector3.MoveTowards(p,target,dt*speed);
            }
            if(Mathf.Abs(Position.x)>2.16f||(cam.transform.position-apparition.position).sqrMagnitude>7.84f||
                Physics.Linecast(cam.transform.position,apparition.position,WorldMask))return;
            waitingInHall=false;approachStart=apparition.position;finishTime=.001f;
            pressBuffer=0;ClearFX();flash=0;showID=false;torch=false;view.gameObject.SetActive(false);
        }
        void Finale(float step){
            float last=finishTime;finishTime+=step;t+=step;
            float approach=Ease((finishTime-1.96f)/2.16f);
            float fall=Ease((finishTime-4.02f)/.64f);
            if(last<2.3f&&finishTime>=2.3f)Play("Stone2",.66f,.7f);
            if(last<4.05f&&finishTime>=4.05f)Play("hurt",.69f,.79f);
            cam.transform.rotation=Quaternion.Euler(tilt*(1-Ease(finishTime)),yaw,fall*31);
            cam.fieldOfView=65.5f-approach*8;
            var contact=cam.transform.position+Vector3.down*.31f;
            var axis=approachStart-contact;
            apparition.position=Vector3.Lerp(approachStart,contact+axis.normalized*.57f,approach);
            FaceVisitor();LightField();
            if(finishTime<6.75f)return;
            finishTime=0;data.finished=true;ending=true;Lock(false);Save();
        }
    }
}
