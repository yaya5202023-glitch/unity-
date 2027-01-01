using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        static Vector3 Ground(Vector3 p)=>V(p.x,.018f,p.z);

        Vector3 RestingPoint(Echo e,float phase){
            if(e.type==Encounter.Patrol)
                return V(.95f*Mathf.Sin(phase*.81f),1.56f+.219f*Mathf.Sin(phase*1.61f),
                         Z(e.id)+9.4f+.72f*Mathf.Sin(phase*.56f));
            if(e.keeper)
                return V(Find(e.id).side*(6.47f+1.36f*Mathf.Sin(phase*.72f)),
                         1.69f+.17f*Mathf.Cos(phase),Z(e.id)+7.16f+.37f*Mathf.Cos(phase*.71f));
            float up=1-Ease(e.rising/.54f);
            // The book must return along exactly the path it travelled.
            if(e.type==Encounter.Book)return e.disguise.position+Vector3.up*(.14f+1.26f*up);
            return e.disguise.position+V(.18f*Mathf.Sin(phase)*up,
                        .13f+up*(1.53f+.11f*Mathf.Sin(phase*2)),.12f*Mathf.Cos(phase)*up);
        }

        bool SpotDisguise(Echo e,Vector3 eye){
            Vector3 from=e.disguise.position+Vector3.up*.075f;
            var delta=eye-from;
            float flat=delta.x*delta.x+delta.z*delta.z;
            if(!data.armed||flat>9f||Physics.Linecast(from,eye,WorldMask))return false;
            if(!e.whispered){
                e.whispered=true;
                Play("paper",.22f,.87f,Mathf.Clamp(Vector3.Dot(-delta.normalized,cam.transform.right),-.8f,.8f));
            }
            if(!Encounter.WakeByDistance(e.type,flat,delta.y))return false;
            Wake(e);
            Save();
            return true;
        }

        void BreakAttack(Echo e,float seconds){
            e.charge=0;e.locked=false;e.stun=Mathf.Max(e.stun,seconds);
            if(e.flight<=0)return;
            e.touched=true;
            // Reverse the outward interpolation at the current position.
            if(e.flight<Encounter.ReturnAt)
                e.flight=Encounter.Home-(Encounter.Home-Encounter.ReturnAt)*Mathf.Clamp01(e.flight/Encounter.Outward);
        }

        void BeginRush(Echo e,Vector3 pos){
            Vector3 delta=e.aim;
            // Keep the front edge out of the floor when the player crouches
            // directly above the disguised book.
            delta.y=Mathf.Clamp(delta.y,-.42f,.37f);
            float reach=Mathf.Min(delta.magnitude+.38f,4.48f);
            var dir=delta.sqrMagnitude<.0001f?Vector3.forward:delta.normalized;
            if(Physics.SphereCast(pos,.54f,dir,out var contact,reach,WorldMask,QueryTriggerInteraction.Ignore))
                reach=Mathf.Max(0,contact.distance-.044f);
            e.touched=false;e.flight=.0001f;e.launch=pos;e.travel=dir*reach;
            Play("paper",.61f,1.64f);
        }

        Vector3 RushPoint(Echo e,Vector3 home){
            float age=e.flight;
            e.flight+=dt;
            var point=e.launch+e.travel*Encounter.Flight(e.flight);
            if(!e.touched&&age<Encounter.Outward){
                var old=e.pivot.position;
                var path=point-old;
                var core=Position+Vector3.up*Mathf.Clamp(point.y,.28f,body.height-.07f);
                float u=Mathf.Clamp01(Vector3.Dot(core-old,path)/Mathf.Max(.00001f,path.sqrMagnitude));
                var closest=old+path*u;
                if((core-closest).sqrMagnitude<.36f&&!Physics.Linecast(closest,core,WorldMask)){
                    e.touched=true;
                    Damage(e.launch);
                }
            }
            if(e.flight<Encounter.Home)return point;
            e.flight=0;e.stun=Mathf.Max(e.stun,.58f);
            return home;
        }

        void UpdateEcho(Echo e){
            var eye=cam.transform.position;
            if(e.asleep&&!SpotDisguise(e,eye))return;
            float phase=t+(e.id%100)*1.71f;
            e.stun=Mathf.Max(0,e.stun-dt);
            e.rising=Mathf.Max(0,e.rising-dt);
            e.flinch=Mathf.Max(0,e.flinch-dt*6.4f);
            var pos=RestingPoint(e,phase);
            if(e.flight>0)pos=RushPoint(e,pos);
            var gap=eye-pos;
            e.pivot.position=pos;
            float reveal=1-Ease(e.rising/.54f);
            e.pivot.localScale=Vector3.one*Mathf.Lerp(.13f,e.keeper?1.24f:1,reveal);
            if(gap.sqrMagnitude>.001f)e.pivot.rotation=Quaternion.LookRotation(-gap);
            e.shadow.position=Ground(pos);
            e.shadow.localScale=Vector3.one*reveal;
            e.ring.localRotation=Quaternion.Euler(0,0,-t*38);

            float range=Encounter.Range(e.type);
            bool clear=data.armed&&grace<=0&&e.stun<=0&&e.flight<=0&&gap.sqrMagnitude<range*range
                        &&gap.sqrMagnitude>.0001f&&!Physics.Linecast(pos,eye,WorldMask);
            bool watched=e.type==Encounter.Page&&Vector3.Dot(cam.transform.forward,-gap.normalized)>.918f;
            int action=Encounter.Tick(e.type,ref e.charge,ref e.locked,dt,clear,watched,
                                      clear&&data.broken.Contains(e.id));
            if(action==Encounter.Signal){
                e.aim=gap;
                float pitch=e.keeper?.81f:e.type==Encounter.Book?1.43f:e.type==Encounter.Page?.69f:1.12f;
                Play("warn",.37f,pitch,Mathf.Clamp(Vector3.Dot(-gap.normalized,cam.transform.right),-.86f,.86f));
            }
            float swell=Ease((e.charge-(e.type==Encounter.Book?.48f:.67f))*3.12f);
            float turn=e.type==Encounter.Patrol?phase*23+swell*72:
                       e.keeper?7*Mathf.Sin(phase*2):e.type==Encounter.Book?13*Mathf.Sin(phase*3)+swell*38:
                       watched?0:5*Mathf.Sin(phase*7);
            e.eye.localScale=Vector3.one*(1+swell*.68f+e.flinch*.58f);
            e.eye.localRotation=Quaternion.Euler(0,0,45+Mathf.Sin(t*3)*8);
            e.pages.localRotation=Quaternion.Euler(0,0,turn+18*e.flinch);
            e.pages.localScale=Vector3.one*(1+swell*.33f-.28f*e.flinch);
            if(action!=Encounter.Strike)return;
            if(e.type==Encounter.Book){BeginRush(e,pos);return;}
            // The warning fixes the direction. A sidestep beats the centre dart.
            var dir=e.aim.normalized;
            LaunchPaper(pos,dir);
            if(e.keeper){
                LaunchPaper(pos,Quaternion.Euler(0,-12,0)*dir);
                LaunchPaper(pos,Quaternion.Euler(0,12,0)*dir);
            }
            Play("paper",.4f,e.keeper?.92f:1.21f);
        }
    }
}
