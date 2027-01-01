using System;
using UnityEngine;
using Random=UnityEngine.Random;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        const int Magazine=28,Tube=6;
        float ads,wall,shake,kick,bloom,flash,bolt,pumpTime,cycle,load,loadSpan,swap,inspect,pressBuffer,dry;
        float breath,loose,loadLock;
        Vector2 recoil,recover,sway;
        int desired,burstCount;
        bool reloading,loadDone,pumped,triggerDown,repeat,triggerHeld,obstructed,triggerGuard;
        bool Pump=>data.slot==1;
        int Loaded=>Pump?data.shells:data.rounds;
        int Stock=>Pump?data.box:data.reserve;
        int Capacity=>Pump?Tube:Magazine;
        float Cone=>Mathf.Max(0,(Pump?Mathf.Lerp(4.15f,2.48f,ads):Mathf.Lerp(.45f,.03f,ads))+
            pace*(1-.71f*ads)*.83f+bloom*(Pump?.48f:.52f)-duck*(Pump?.35f:.11f)*(1-ads));
        bool busy=>reloading||swap>0||inspect>0;
        void ResetHands(){
            ads=kick=shake=bloom=flash=bolt=pumpTime=cycle=load=swap=wall=inspect=pressBuffer=dry=loadLock=0;
            recoil=recover=sway=Vector2.zero;loose=1;breath=0;burstCount=0;obstructed=triggerGuard=false;
            reloading=loadDone=pumped=triggerDown=triggerHeld=false;desired=data.slot;
            for(int j=0;j<2;j++)models[j].root.gameObject.SetActive(j==data.slot);
        }
        void BeginLoad(){
            if(reloading||swap>0||Loaded>=Capacity||pumpTime>0)return;
            if(Stock==0){Say("有些讲台上还留着备用弹药。");return;}
            inspect=0;load=0;loadDone=false;reloading=true;
            loadSpan=Pump?.625f:Loaded==0?2.05f:1.69f;
            Play("out",.56f,Pump?1.26f:1f);
        }
        void ChangeWeapon(int next){
            if(swap>0||next==data.slot)return;
            swap=.52f;desired=next;load=inspect=pressBuffer=0;reloading=false;
            Play("out",.52f,.87f);
        }
        void HandsTick(){
            cycle=cycle>0?cycle-dt:0;dry-=dt;pressBuffer-=dt;loadLock-=dt;
            shake=Follow(shake,0,28);flash=Mathf.Max(0,flash-dt*17);kick=Follow(kick,0,Pump?13:19);
            bolt=Mathf.Max(0,bolt-dt*11);
            bloom=Follow(bloom,0,5.3f);breath+=dt*(1.72f+run*3.14f);
            loose+=dt;if(loose>.235f)burstCount=0;
            recoil=Vector2.SmoothDamp(recoil,Vector2.zero,ref recover,Pump?.152f:.126f,120,dt);
            inspect=Mathf.Max(0,inspect-dt);
            if(pumpTime>0){
                float previous=pumpTime;pumpTime=Mathf.Max(0,pumpTime-dt);
                if(previous>.514f&&pumpTime<=.514f){Play("out",.79f,.78f);Eject(true);}
                if(!pumped&&pumpTime<.251f){Play("in",.85f,.85f);pumped=true;}
            }
            if(swap>0){
                swap=Mathf.Max(0,swap-dt);
                if(desired!=data.slot&&swap<.26f){
                    models[data.slot].root.gameObject.SetActive(false);
                    data.slot=desired;models[desired].root.gameObject.SetActive(true);
                    pumpTime=0;bolt=0;cycle=.15f;Play("click",.45f,1.32f);
                }
            }
            if(reloading){
                load+=dt;float f=load/loadSpan;
                if(!loadDone&&f>=(Pump?.72f:.644f)){
                    if(Pump)ExamRules.Seat(ref data.shells,ref data.box,Tube,true);
                    else ExamRules.Seat(ref data.rounds,ref data.reserve,Magazine,false);
                    loadDone=true;Play("in",.85f,Pump?1.3f:.94f);
                }
                if(!Pump&&loadSpan>2&&f>.838f&&loadLock<=0){bolt=1;loadLock=.5f;Play("click",.67f,.77f);}
                if(f>=1){
                    if(Pump&&Loaded<Capacity&&Stock>0){load-=loadSpan;loadSpan=.544f;loadDone=false;Play("out",.43f,1.24f);}
                    else{reloading=false;load=0;}
                }
            }
        }
        void RefreshInput(){
            HandsTick();
            if(!data.armed)return;
            if(!Input.GetMouseButton(0))triggerGuard=false;
            Trigger(!triggerGuard&&Input.GetMouseButtonDown(0)&&skip<=0,!triggerGuard&&Input.GetMouseButton(0)&&skip<=0);
            if(Down(KeyCode.Alpha1))ChangeWeapon(0);
            else if(Down(KeyCode.Alpha2))ChangeWeapon(1);
            else if(Down(KeyCode.Q)||Mathf.Abs(Input.mouseScrollDelta.y)>.01f)ChangeWeapon(1-data.slot);
            if(Down(KeyCode.B)&&!Pump&&swap<=0){
                data.single=!data.single;Play("click",.62f,1.54f);

            }
            if(Down(KeyCode.V)&&!reloading&&swap<=0)inspect=inspect>0?0:1.98f;
            if(Down(KeyCode.R)&&!reloading)BeginLoad();
            if(Input.GetMouseButton(1))inspect=0;
            Vector3 forward=Quaternion.Euler(tilt,yaw,0)*Vector3.forward;
            var eye=Position+Vector3.up*(1.586f-.564f*duck);
            float distance=Physics.SphereCast(eye,.065f,forward,out var blocking,1.11f,WorldMask,QueryTriggerInteraction.Ignore)?blocking.distance:1.11f;
            float limit=models[data.slot].length+.12f;
            obstructed=distance<limit-.14f;
            wall=Follow(wall,1-Ease((distance-limit+.23f)/.41f),21);
            if(obstructed){pressBuffer=0;if(triggerHeld)triggerGuard=true;}
            float goal=Input.GetMouseButton(1)&&!busy&&run<.24f&&wall<.6f?1:0;
            ads=Follow(ads,goal,goal>0?16:20);
        }
        void Trigger(bool pressed,bool held){
            triggerDown=pressed;triggerHeld=held;repeat=!Pump&&!data.single;
            if(!pressed)return;
            pressBuffer=.136f;inspect=0;
            if(reloading&&Loaded>0&&(Pump||!loadDone)){reloading=false;load=0;cycle=Mathf.Min(cycle,.045f);}
        }
        void Pose(){
            var m=models[data.slot];float mag=reloading?Mathf.Clamp01(load/loadSpan):0;
            float change=swap>0?Mathf.Sin(Mathf.PI*swap/.52f):0;
            float reload=reloading?Ease(mag*5)*Ease((1-mag)*5):0;
            float pump=pumpTime>0?Ease((.599f-pumpTime)/.18f)*Ease((pumpTime-.103f)/.23f):0;
            float peek=Ease(inspect/.46f)*Ease((1.98f-inspect)/.41f);
            SetGripPose(m,reload,change,peek);
            // Seat the visual magazine on the frame the inventory transfer occurs.
            float drop=Ease((mag-.115f)/.238f)*Ease((.644f-mag)/.212f);
            float press=Pump?0:Ease((mag-.585f)/.060f)*Ease((.753f-mag)/.108f);
            float reach=Ease((mag-.03f)*6)*Ease((.98f-mag)*5);
            m.arm.localPosition=V(.005f,-.042f,-.152f)*reach+V(-.061f,-.18f,-.043f)*drop+V(0,0,-.105f*pump);
            m.arm.localRotation=Quaternion.Euler(0,4*reach,9*reach);
            m.slide.localPosition=V(0,0,-.105f*pump);
            m.mag.localPosition=V(-.065f*drop,-.225f*drop+.004f*press,.029f*drop);
            if(!Pump&&reloading){
                float arc=Mathf.Sin(Mathf.PI*Mathf.Clamp01((mag-.121f)/.523f));
                m.mag.localPosition+=V(-.021f*arc,-.014f*arc,arc*.022f*(mag<.36f?1:1-2*Ease((mag-.36f)/.22f)));
            }
            if(!Pump&&detailedRifle){
                m.arm.localPosition=V(.011f,-.084f,-.111f)*reach+m.mag.localPosition;
                m.arm.localRotation=Quaternion.Euler(-7*drop,-2*reach,9*reach);
            }
            if(Pump){
                float feed=Ease(mag/.72f);
                m.mag.gameObject.SetActive(reloading&&mag<.73f);
                m.mag.localPosition=V(-.08f,-.17f,.04f)*(1-feed);
                m.arm.localPosition=V(0,0,-.105f*pump)+reach*(V(.008f,-.031f,-.213f)+m.mag.localPosition);
                m.arm.localRotation=Quaternion.Euler(0,0,9*reach);
            }
            else m.mag.localRotation=Quaternion.Euler(-15*drop,9*drop,-11*drop);
            m.bolt.localPosition=V(0,0,Pump?-.065f*pump:-.043f*(Loaded==0?1:bolt));
            m.flame.gameObject.SetActive(flash>.31f);
            m.flame.localRotation=Quaternion.Euler(0,0,burstCount*137);
            m.flame.localScale=Vector3.one*(Pump?1.27f:.84f)*flash;
        }
        void Combat(){
            bool use=Down(KeyCode.E)||Down(KeyCode.F);
            UseRoom(use);
            if(ending||failed||!data.armed||readingNote||conversation!=null||finishTime>0)return;
            if(use&&prompt.Length>0){pressBuffer=0;return;}
            FireIfReady();
        }
        void FireIfReady(){
            if(data.armed&&!obstructed&&!triggerGuard&&!busy&&cycle<=0&&run<.48f&&skip<=0&&(pressBuffer>0||(repeat&&triggerHeld))){
                pressBuffer=0;
                if(Loaded>0)Fire();
                else if(dry<=0){dry=.42f;Play("click",.59f,.94f);if(Stock>0)BeginLoad();else Say("弹药用完了，换一把，或者去讲台补给。");}
            }
        }
        void Fire(){
            bool pump=Pump;
            if(pump)data.shells--;else data.rounds--;
            data.shots++;burstCount++;loose=0;
            float spread=Cone;
            int grains=pump?10:1;
            Vector3 start=cam.transform.position;
            var basis=cam.transform.rotation;
            bool hitSomething=false;int previousKills=data.kills;
            for(int k=0;k<grains;k++){
                Vector2 scatter=pump?(k==0?Vector2.zero:new Vector2(Mathf.Cos(k*2.4f+burstCount),Mathf.Sin(k*2.4f+burstCount))*Mathf.Sqrt(k/9f)):Random.insideUnitCircle;
                var dir=basis*(Quaternion.Euler(scatter.y*spread,scatter.x*spread,0)*Vector3.forward);
                if(Trace(start,dir,pump?18:33,k==0))hitSomething=true;
            }
            if(hitSomething)data.hits++;
            float control=(1-.39f*ads)*(1-.21f*duck);
            float burst=burstCount<=1?0:Mathf.Clamp01((burstCount-1)*.142857f);
            float rise=(pump?4.76f:Mathf.Lerp(.81f,1.65f,burst))*control;
            float h=(pump?1.04f:Mathf.Lerp(.11f,.42f,burst))*control;
            recover*=.22f;
            float yawKick=pump?Random.Range(-h,h):
                h*(.77f*Mathf.Sin((burstCount-1)*.71f)+Random.Range(-.39f,.39f));
            recoil+=new Vector2(rise,yawKick);
            tilt=Mathf.Max(-82,tilt-rise*(pump?.125f:.065f+.08f*burst));
            shake=pump?1.52f:.54f;kick=(pump?1.28f:.71f)*(1-.57f*ads);
            flash=1;bolt=1;
            bloom=Mathf.Min(2.83f,bloom+(pump?1.62f:.42f+.24f*burst)*(1-.61f*ads));
            cycle=ExamRules.Cycle(cycle,dt,pump,data.single);
            if(pump){pumpTime=.771f;pumped=false;}else Eject(false);
            PlayDischarge(pump);
            if(previousKills!=data.kills)Save();
            if(Loaded>0&&Loaded<=(pump?1:5))Play("click",.13f,1.32f);
            Pose();
        }
    }
}