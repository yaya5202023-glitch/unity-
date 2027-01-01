using System;

namespace Weijing.AfterClass
{
    // In flight, follow world height independently of the foot of the stairs.
    public sealed class Stride
    {
        public bool air,footfall;
        public float offset,velocity,sink,phase,forward,side,pace,run;
        float impact=1,feet;
        public float Bob {get{return air?0:.009f*(float)Math.Cos(phase*2)*Math.Min(1,pace);}}
        public float Lift {get{return offset-sink;}}
        public void Reset(){
            footfall=air=false;offset=velocity=sink=phase=forward=side=pace=run=0;impact=1;
        }
        public bool Jump(float ground){
            if(air)return false;
            air=true;feet=ground;velocity=3.17f;impact=1;sink=0;
            return true;
        }
        public bool Step(float dt,float ground,float dx,float dy,float yaw){
            float d=(float)Math.Sqrt(dx*dx+dy*dy),speed=d/Math.Max(.001f,dt);
            float s=(float)Math.Sin(yaw),c=(float)Math.Cos(yaw),q=1-(float)Math.Exp(-dt*15);
            // Keep gait and sound tied to actual travel, including when pushing into a wall.
            float fast=Math.Min(1,Math.Max(0,(speed-2.17f)/1.5f));
            run+=(fast-run)*(1-(float)Math.Exp(-dt*10));
            pace+=(Math.Min(speed/2.17f,1.34f)-pace)*q;
            if(d>.00001f){
                forward+=((dx*s+dy*c)/d-forward)*q;
                side+=((dx*c-dy*s)/d-side)*q;
            }
            const float pi=(float)Math.PI;
            int prev=(int)(phase/pi+.5f);
            if(!air)phase+=d*(pi/.786f)*(1-.235f*fast);
            footfall=(int)(phase/pi+.5f)!=prev;
            if(phase>=pi*2)phase%=pi*2;
            impact+=dt;
            bool landed=false;
            if(air){
                feet+=dt*(velocity-6.15f*dt);velocity-=12.3f*dt;
                offset=Math.Max(0,feet-ground);
                if(feet<=ground+.00001f&&velocity<=0){
                    air=false;impact=0;velocity=offset=0;landed=true;
                }
            }
            sink=impact<.24f?.032f*(float)(Math.Sin(impact*Math.PI/.24)*Math.Exp(-3*impact)):0;
            return landed;
        }
    }
}
