using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        // ADS is the only pose that puts the optic on the sight line.
        // Hip shots lift the muzzle briefly without zooming or shouldering.
        void SetGripPose(Model m,float reload,float change,float peek){
            float free=1-ads;
            float shoot=1-Ease((loose-.105f)/.255f);
            float low=free*(1-Mathf.Max(shoot,Mathf.Max(reload,peek)));
            float sprint=run*free;
            float motion=data.motion==0?0:data.motion==1?.43f:1;
            float swing=pace*Mathf.Cos(stride)*motion,bounce=Mathf.Sin(stride*2)*pace*motion;
            float smooth=1-Mathf.Exp(-dt*13);
            sway=Vector2.Lerp(sway,Vector2.ClampMagnitude(mouseDelta,3.25f),smooth);
            var pos=Vector3.Lerp(V(.143f,Pump?-.157f:-.162f,.252f),V(0,-m.optic,.215f),ads);
            pos+=V(.063f,Pump?.026f:.012f,.019f)*low;
            pos+=V((swing*.011f-sway.x*.0022f+Mathf.Sin(breath)*.0023f)*free,
                (bounce*.006f+Mathf.Cos(breath*1.2f)*.0028f-sway.y*.0016f-land*.46f*motion)*free,
                -kick*.047f-.023f*sprint);
            pos+=V(-.061f*reload-.024f*sprint-.081f*peek,
                -.052f*reload-.063f*sprint-.244f*change-.036f*wall+.062f*peek,-.084f*wall+.117f*peek);
            float lower=Mathf.Max(25.55f*low+11.4f*sprint,53*wall);
            var rot=V(lower-1.5f*free-6.3f*kick-10*reload+29*change+peek*4+sway.y*.42f*free,
                (-5.7f-sway.x*.61f)*free-24.6f*low-.75f*kick-12*sprint-39*peek+13*reload,
                (-3.1f+swing*.95f+lean*1.2f*motion)*free-10.5f*low+kick*1.45f+
                    reload*(Pump?55:-31)+peek*(32+13*Mathf.Sin(inspect*5))-sprint*11-wall*16);
            view.localPosition=pos;view.localRotation=Quaternion.Euler(rot);
            if(m.charm){
                float turn=-rot.z*.79f+Mathf.Sin(breath*3)*2+6*sway.x+11*swing+11*kick;
                float pull=-rot.x*.72f-Mathf.Clamp(tilt,-35,35)*.52f-sway.y*4+29*kick+6*bounce;
                m.charm.localRotation=Quaternion.Slerp(m.charm.localRotation,
                    Quaternion.Euler(pull,22+12*swing,turn-12),1-Mathf.Exp(-dt*9));
            }
        }
    }
}
