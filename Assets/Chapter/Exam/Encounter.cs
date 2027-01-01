using System;

namespace Weijing.AfterClass
{
    // Pure encounter rules. No frame count, transform, random state, or input dependencies.
    internal static class Encounter
    {
        internal const int Patrol=0, Watch=1, Book=2, Page=3;
        internal const int Quiet=0, Signal=1, Strike=2;
        internal const float Outward=.34f, ReturnAt=.53f, Home=1.21f;

        internal static bool WakeByDistance(int kind,float horizontal2,float eyeHeight){
            float radius=kind==Book?1.62f:1.32f;
            return horizontal2<=radius*radius && eyeHeight<2.55f;
        }
        internal static float Range(int kind){
            return kind==Book?4.35f:kind==Page?8.5f:kind==Watch?13f:14.5f;
        }
        internal static float ChargeTime(int kind){
            return kind==Book?1.32f:kind==Watch?2.70f:kind==Page?1.80f:3.16f;
        }
        // Losing sight invalidates a telegraphed strike. Watching a loose exam
        // sheet freezes it and winds down the charge without despawning it.
        internal static int Tick(int kind,ref float charge,ref bool locked,
                                 float dt,bool clear,bool watched,bool slowed){
            if(!clear||(kind==Page&&watched)){
                charge=Math.Max(0,Math.Min(charge,.46f)-dt*(watched?1.25f:.78f));
                locked=false;
                return Quiet;
            }
            charge=Math.Min(1,charge+dt*(slowed?.52f:1f)/ChargeTime(kind));
            if(!locked&&charge>=(kind==Book?.49f:.68f)){
                locked=true;
                return Signal;
            }
            if(charge>=1){
                charge=0;
                locked=false;
                return Strike;
            }
            return Quiet;
        }
        internal static float Flight(float age){
            float k=age<Outward?age/Outward:1-(age-ReturnAt)/(Home-ReturnAt);
            k=Math.Max(0,Math.Min(1,k));
            return k*k*(3-2*k);
        }
        internal static float Recovery(int kind,bool critical){
            return critical?(kind==Watch?.55f:.46f):.105f;
        }
        // Coordinates shared by floor geometry and footstep selection.
        internal const float WoodLeft=3.14f,WoodRight=9.56f,WoodFront=.40f,WoodBack=2.08f;
        internal static bool Wood(int side,float x,float z){
            float across=side*x;
            return across>=WoodLeft&&across<=WoodRight&&z>=WoodFront&&z<=WoodBack;
        }
    }
}
