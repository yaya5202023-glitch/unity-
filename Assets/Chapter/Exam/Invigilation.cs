using System;
using System.Collections.Generic;
using UnityEngine;
using Random=UnityEngine.Random;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        sealed class Echo{
            public Transform pivot,ring,pages,eye,shadow,disguise;
            public int type;public bool extra,asleep;public float rising;
            public long id=-1;
            public float hp,charge,stun,flight,flinch;
            public bool locked,whispered,touched;
            public Vector3 aim,launch,travel;
            public bool keeper=>type==Encounter.Watch;
        }
        sealed class Dart{
            public Transform node;public Vector3 speed;public float life;
        }
        readonly Echo[] echoes=new Echo[RadiusSlots*2];
        readonly Dart[] darts=new Dart[20];
        string prompt="";
        bool Finishable=>data.freed==7;
        void MakeThreats(){
            var b=build;
            b.Ring(0,0,0,.447f,.428f,.045f,0x411c18,36);
            b.Ring(0,0,-.027f,.431f,.418f,.021f,0xf02e14,36,4);
            for(int j=0;j<12;j++){
                float angle=j*30*Mathf.Deg2Rad;
                b.Box(.472f*Mathf.Sin(angle),.472f*Mathf.Cos(angle),0,.046f,j%3==0?.181f:.079f,.038f,0x86231b,5,0,0,-j*30);
            }
            Mesh dial=Bake("缺席 / 刻度");
            for(int j=0;j<14;j++){
                float a=j*2.39996f,r=j%3==0?.485f:.319f;
                b.At(V(Mathf.Sin(a)*r,Mathf.Cos(a)*r,j%2==1?.04f:.14f),Quaternion.Euler(j*25,j*8,j*43));
                b.Box(0,0,0,.204f,.262f,.013f,0xf7ebcb,5);
                b.Box(0,.094f,0,.153f,.021f,.017f,0x733127);
                for(int line=0;line<5;line++)b.Box(0,.061f-.028f*line,0,.138f,.004f,.018f,0x574d3c);
                b.Box(.049f,-.09f,0,.046f,.036f,.019f,0xc64122);
            }
            Mesh leaves=Bake("未署名的卷子");
            b.Block(0,0,0,.385f,.386f,.144f,.032f,0x2a1514);
            b.Ring(0,0,-.083f,.184f,.15f,.017f,0xff4113,26,4);
            b.Block(0,0,-.099f,.157f,.157f,.024f,.012f,0xff3918,4);
            b.Box(0,0,-.115f,.059f,.059f,.017f,0xffe07a,4);
            Mesh core=Bake("红印");
            var shade=HazeQuad(0x070e16,.63f);
            var groundPoints=shade.vertices;
            for(int j=0;j<groundPoints.Length;j++)groundPoints[j]*=1.63f;
            shade.vertices=groundPoints;shade.RecalculateBounds();
            shade.name="漫反射暗部";
            b.Tube(V(0,0,-.25f),V(0,0,.046f),.011f,.084f,0xf03612,5,1,4);
            b.Tube(V(0,0,.046f),V(0,0,.22f),.084f,.001f,0xffda8d,5,1,4);
            b.Box(0,0,0,.374f,.02f,.13f,0xfdfbe2,5,0,0,13);
            Mesh dart=Bake("飞来的纸角");
            b.Box(0,.015f,0,.268f,.03f,.365f,0x49576b);
            b.Box(.008f,.019f,0,.269f,.019f,.357f,Paper);
            b.Box(.013f,.036f,0,.293f,.008f,.368f,Paper,0,0,8);
            b.Box(.012f,.043f,.102f,.17f,.009f,.013f,Red);
            for(int j=0;j<6;j++)b.Box(.013f,.042f,.062f-.032f*j,.185f,.006f,.003f,Trim);
            var counterfeit=Bake("合上的习题册");
            BuildEncounterMeshes(leaves,counterfeit);
            for(int i=0;i<echoes.Length;i++){
                Echo e=echoes[i]=new Echo();e.pivot=Child("空的座号",transform);
                e.ring=Part(e.pivot,"倒数",dial,white);
                e.pages=Part(e.pivot,"漩涡",leaves,pageInk);
                e.disguise=Part(transform,"伪装",counterfeit,pageInk);
                e.eye=Part(e.pivot,"印记",core,white,V(0,0,-.16f));
                e.shadow=Part(transform,"暗影",shade,vapour);e.shadow.rotation=Quaternion.Euler(90,0,0);
            }
            for(int i=0;i<darts.Length;i++)darts[i]=new Dart{node=Part(transform,"纸刃",dart,white)};
        }
        void Retire(Echo e){e.id=-1;e.asleep=false;e.disguise.gameObject.SetActive(false);e.pivot.gameObject.SetActive(false);e.shadow.gameObject.SetActive(false);}
        void ClearThreats(){
            foreach(var e in echoes)Retire(e);
            foreach(var d in darts){d.life=0;d.node.gameObject.SetActive(false);}
        }
        void ShiftTargets(Vector3 s){
            foreach(var e in echoes)if(e.id>=0){
                e.pivot.position+=s;e.shadow.position+=s;e.disguise.position+=s;
                // Only the origin of a rush is a world position. Aim and travel are vectors.
                e.launch+=s;
            }
            foreach(var d in darts)if(d.life>0)d.node.position+=s;
        }
        void SpawnTargets(){
            if(waitingInHall||finishTime>0)return;
            foreach(var e in echoes)if(e.id>=0&&Math.Abs(e.id-here)>4)Retire(e);
            for(long id=Math.Max(0,here-4);id<=here+4;id++){
                int slot=(int)(id%RadiusSlots);
                if(!data.absent.Contains(id))AssignEcho(echoes[slot],id,false);
                if(data.unmasked.Contains(id)&&!data.defeated.Contains(id))
                    AssignEcho(echoes[slot+RadiusSlots],id,true);
            }
        }
        void AssignEcho(Echo e,long id,bool extra){
                if(e.id==id)return;
                e.id=id;e.extra=extra;e.type=extra?Encounter.Book:ExamRules.Enemy(id,data.seed);
                e.hp=e.keeper?142:80;
                e.asleep=!extra&&e.type>=Encounter.Book&&!data.roused.Contains(id);
                e.locked=e.touched=e.whispered=false;
                e.rising=e.charge=e.stun=e.flinch=e.flight=0;
                e.aim=e.launch=e.travel=Vector3.zero;
                e.pivot.gameObject.SetActive(!e.asleep);e.shadow.gameObject.SetActive(!e.asleep);
                e.disguise.gameObject.SetActive(e.asleep);
                e.disguise.GetComponent<MeshFilter>().sharedMesh=e.type==Encounter.Page?looseSheet:boundBook;
                e.pages.GetComponent<MeshFilter>().sharedMesh=paperBodies[e.type];
                int side=Find(id).side;
                bool book=e.type==Encounter.Book;
                e.disguise.position=V(side*(book?4.61f:7.28f),.009f,Z(id)+(book?2.67f:3.02f));
                e.disguise.rotation=Quaternion.Euler(0,side*(book?16:-23),0);
                if(extra){
                    e.disguise.position=Find(id).spirit.position+Vector3.down*1.13f;
                    e.stun=.91f;e.rising=.38f;
                }
                e.pivot.position=RestingPoint(e,t+(id%100)*1.71f);e.shadow.position=Ground(e.pivot.position);
                e.shadow.localScale=Vector3.one;
                var away=e.pivot.position-cam.transform.position;
                e.pivot.rotation=away.sqrMagnitude>.001f?Quaternion.LookRotation(away):Quaternion.identity;
                e.pivot.localScale=Vector3.one*(e.keeper?1.24f:1);
                e.ring.gameObject.SetActive(e.keeper);
                e.eye.localScale=e.pages.localScale=Vector3.one;
                e.pages.localRotation=Quaternion.identity;
        }
        void Wake(Echo e){
            if(!e.asleep)return;
            e.asleep=false;e.rising=.54f;e.stun=Mathf.Max(e.stun,.69f);
            e.disguise.gameObject.SetActive(false);e.pivot.gameObject.SetActive(true);e.shadow.gameObject.SetActive(true);
            e.pivot.position=e.disguise.position+Vector3.up*.14f;
            e.pivot.localScale=Vector3.one*.13f;
            e.shadow.position=Ground(e.pivot.position);
            Burst(e.disguise.position,Vector3.up,6);Play("paper",.82f,1.42f);
            if(!data.roused.Contains(e.id))data.roused.Add(e.id);
        }
        void Threats(){
            foreach(var e in echoes)if(e.id>=0)UpdateEcho(e);
            foreach(var d in darts){
                if(d.life<=0)continue;
                Vector3 p=d.node.position,end=p+d.speed*dt;
                d.life-=dt;
                if(Physics.Linecast(p,end,out var wallHit,WorldMask)){d.life=0;Burst(wallHit.point,wallHit.normal,3);}
                else{
                    var center=Position+Vector3.up*Mathf.Clamp(end.y,.31f,body.height-.08f);
                    Vector3 v=end-p;
                    var nearest=p+Mathf.Clamp01(Vector3.Dot(center-p,v)/Mathf.Max(.00001f,v.sqrMagnitude))*v;
                    if((center-nearest).sqrMagnitude<.112f){d.life=0;Damage(p);}
                    d.node.position=end;d.node.Rotate(0,0,630*dt);
                }
                if(d.life<=0)d.node.gameObject.SetActive(false);
            }
        }
        void LaunchPaper(Vector3 p,Vector3 dir){
            foreach(var d in darts)if(d.life<=0){
                d.node.gameObject.SetActive(true);d.node.SetPositionAndRotation(p,Quaternion.LookRotation(dir));
                d.speed=dir*6.66f;d.life=3.32f;return;
            }
        }
        void Damage(Vector3 from){
            if(grace>0||ending||failed)return;
            grace=.66f;PayAttention(23,true);bruise=1;shake=1;
            var d=cam.transform.InverseTransformDirection(from-Position);
            warningAngle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            Play("hurt",.65f,.9f);
            if(failed)Save();
        }
        static float Sphere(Vector3 center,float radius,Vector3 p,Vector3 d){
            var offset=center-p;float dot=Vector3.Dot(offset,d);
            if(dot<0)return 150;
            float disc=radius*radius+dot*dot-offset.sqrMagnitude;
            return disc<0?150:Mathf.Max(0,dot-Mathf.Sqrt(disc));
        }
        static float DecoyDistance(Echo e,Vector3 p,Vector3 dir){
            // Test in local coordinates so empty air above the sheet is a miss.
            bool book=e.type==Encounter.Book;
            var size=book?V(.315f,.065f,.384f):V(.316f,.044f,.426f);
            var bounds=new Bounds(Vector3.up*(size.y*.5f),size);
            var ray=new Ray(e.disguise.InverseTransformPoint(p),e.disguise.InverseTransformDirection(dir));
            return bounds.IntersectRay(ray,out float distance)?distance:150f;
        }
        bool Trace(Vector3 p,Vector3 dir,int power,bool lead){
            float range=49;
            bool blocked=Physics.Raycast(p,dir,out var hit,range,WorldMask,QueryTriggerInteraction.Ignore);
            if(blocked)range=hit.distance;
            Echo target=null;Bay alarm=null;
            foreach(var e in echoes){
                if(e.id<0)continue;
                float r=e.asleep?DecoyDistance(e,p,dir)
                    :Sphere(e.pivot.position,.532f*e.pivot.localScale.x,p,dir);
                if(r<range){range=r;target=e;}
            }
            foreach(var b in bays){
                if(!b.clock.gameObject.activeSelf)continue;
                var face=-b.clock.forward;
                float incidence=Vector3.Dot(dir,face);
                if(incidence>=-.001f)continue;
                Vector3 center=b.clock.position+face*.077f;
                float at=Vector3.Dot(center-p,face)/incidence;
                if(at>0&&at<range&&(p+dir*at-center).sqrMagnitude<.238f){range=at;alarm=b;target=null;}
            }
            Vector3 point=p+dir*range;
            if(lead&&range>1)Streak(point);
            if(alarm!=null){
                data.broken.Add(alarm.id);data.stamps++;
                blink=1;
                float pan=Vector3.Dot((point-p).normalized,cam.transform.right);
                Play("glass",.82f,Random.Range(.94f,1.045f),pan*.7f);
                Shatter(point,-alarm.clock.forward);
                RefreshBay(alarm);
                foreach(var foe in echoes)if(foe.id==alarm.id)BreakAttack(foe,2.5f);
                Say("钟停了。那些卷子也慢了下来。",2.2f);
                Save();return true;
            }
            if(target!=null){
                bool caught=target.asleep;if(caught)Wake(target);
                bool critical=caught||Sphere(target.eye.position,.203f*target.pivot.localScale.x,p,dir)<range+1.08f;
                float drop=Pump?Mathf.Lerp(1,.32f,Mathf.InverseLerp(7,20,range)):Mathf.Lerp(1,.74f,Mathf.InverseLerp(18,40,range));
                target.hp-=power*drop*(critical?2.55f:1);
                target.flinch=critical?1:.62f;
                float pause=Encounter.Recovery(target.type,critical);
                if(critical)BreakAttack(target,pause);
                else target.stun=Mathf.Max(target.stun,pause);
                if(lead||!Pump)Play("hit",.43f,critical?1.39f:1);
                if(target.hp<=0){
                    (target.extra?data.defeated:data.absent).Add(target.id);data.kills++;
                    Burst(target.pivot.position,-dir,15);Play("paper",.89f,.69f);Retire(target);
                }else Burst(point,-dir,2);
                return true;
            }
            if(blocked){Dent(hit.point,hit.normal);if(lead){Burst(point,hit.normal,3);Play("tick",.27f,Random.Range(.86f,1.3f));}}
            return false;
        }
        void UseRoom(bool pressed){
            prompt="";
            Bay b=Find(here);
            Vector3 eye=cam.transform.position;
            if(!data.armed){
                float delta=(Position-rifleTable.position).sqrMagnitude;
                if(here==0&&delta<6.5f){
                    prompt="E   拿起值班桌上的步枪";
                    if(pressed||delta<1.08f){TakeGun();prompt="";}
                }else if(here>0||localZ>4.7f||Mathf.Abs(Position.x)>3.12f)TakeGun();
                return;
            }
            // Nearby targets compete by aim and distance, with a clear line of
            // sight. The bottle and the magazine can share the same podium.
            int choice=-1;float best=100;
            void Offer(Transform item,int id,float max,float lift){
                if(!item.gameObject.activeInHierarchy)return;
                var end=item.position+Vector3.up*lift;
                var v=end-eye;float distance=v.magnitude;
                if(distance>max||Physics.Linecast(eye,end,WorldMask))return;
                float alignment=Vector3.Dot(cam.transform.forward,v.normalized);
                if(alignment<.19f&&distance>1.21f)return;
                float score=distance-.97f*alignment+(id==2&&health>=100?.58f:0);
                if(score<best){best=score;choice=id;}
            }
            Offer(b.slip,0,2.22f,.08f);
            Offer(b.spirit,1,2.12f,.11f);
            Offer(b.box,2,1.98f,.116f);
            Offer(b.cache,3,2.03f,.19f);
            // Only a deliberate downward look offers the decoy. A nearby drink
            // or story item keeps priority over this optional interaction.
            var mimic=echoes[(int)(here%RadiusSlots)];
            if(choice<0&&mimic.id==here&&mimic.asleep){
                Vector3 p=mimic.disguise.position+Vector3.up*.055f;
                Vector3 diff=p-eye;
                if(diff.sqrMagnitude<9.61f&&Vector3.Dot(cam.transform.forward,diff.normalized)>.975f
                    &&!Physics.Linecast(eye,p,WorldMask)){
                    prompt=mimic.type==Encounter.Book?"E   翻开习题册":"E   捡起答题卡";
                    if(pressed){Wake(mimic);pressBuffer=0;triggerGuard=true;prompt="";Save();}
                }
                return;
            }
            switch(choice){
                case 0:
                    prompt="E   翻开"+Letters[b.token];
                    if(pressed)ReadSlip(b.token);break;
                case 1:
                    if(b.witness<0){
                        prompt=b.visitor==Margin?"E   听听窗边的声音":"E   听一听";
                        if(pressed)Hear(b);
                        break;
                    }
                    if(data.returnedAt.Contains(b.id)){
                        prompt="E   再听一遍";
                        if(pressed)Resolve(b);
                        break;
                    }
                    bool have=(data.keepsakes&(1<<b.witness))!=0;
                    prompt=have?(b.witness==2&&(data.clues&4)==0?"E   拆开信封":"E   归还"+Objects[b.witness]):"E   听一听";
                    if(pressed)Resolve(b);break;
                case 2:
                    prompt=health>=100?"薄荷汽水   /   暂时不渴":"E   喝下薄荷汽水";
                    if(!pressed||health>=100)break;
                    health=Mathf.Min(100,health+36);data.drinks.Add(b.id);
                    RefreshBay(b);Play("click",.62f,1.32f);Say("有点凉。",1.65f);Save();break;
                case 3:
                    prompt="E   拿取备用弹药";
                    if(!pressed)break;
                    if(data.reserve>=112&&data.box>=24){Say("已经装不下了。");break;}
                    data.reserve=Math.Max(data.reserve,Math.Min(data.reserve+18,112));
                    data.box=Math.Max(data.box,Math.Min(data.box+3,24));
                    data.taken.Add(b.id);RefreshBay(b);Play("in",.7f);Say("剩下的子弹不多了。",1.65f);Save();
                    if(Loaded==0)BeginLoad();break;
            }
        }
        void ContinueHall(){
            ending=false;skip=.25f;grace=4;sight.farClipPlane=2.5f;
            apparition.gameObject.SetActive(false);view.gameObject.SetActive(data.armed);
            ResetHands();SpawnTargets();Lock(true);Say("那天放学，我在楼下等了很久。",3);
        }
    }
}
