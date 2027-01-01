using System;
namespace Weijing.AfterClass
{
    // Gameplay uses the saved run seed and the absolute doorway number. The same
    // doorway gets the same contents after a load, a pool recycle or a world shift.
    internal static class ExamRules
    {
        internal static uint Draw(long bay,int seed,int channel){
            unchecked{
                uint h=(uint)bay ^ ((uint)(bay>>32)*0x632be5abu) ^ ((uint)seed*0x9e3779b9u) ^ ((uint)channel*0x85ebca6bu);
                h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;
                return h^(h>>16);
            }
        }
        internal static int Witness(long bay,int seed){
            // One person per pair of rooms. Every six rooms repeat the opportunity.
            return (Draw(bay/2,seed,6)&1u)==(uint)(bay%2)?(int)(bay/2%3):-1;
        }
        internal static int Keepsake(long bay)=>(bay%2)==0?(int)(bay/2%3):-1;
        internal static bool Ammo(long bay,int seed)=>bay%4==Draw(bay/4,seed,9)%4;
        internal static bool Drink(long bay,int seed)=>bay%2==1||Draw(bay,seed,11)%100<42;
        // The first four doors teach each encounter once. Rotate the next
        // group by a seeded offset and an odd stride (a permutation modulo 4).
        internal static int Enemy(long bay,int seed){
            if(bay<4)return bay==0?0:bay==1?2:bay==2?1:3;
            int draw=(int)(Draw(bay/4,seed,31)&7u);
            return ((draw&3)+(int)(bay%4)*(1+2*(draw>>2)))&3;
        }
        // Mix neighbouring windows over the same distance in both directions.
        // The camera's pan and the cold light on the weapon share this value.
        internal static float WindowSide(int previous,int current,int next,float z,float span){
            const float reach=2.4f;
            bool entering=z<span*.5f;
            int neighbour=entering?previous:next;
            float distance=entering?z:span-z;
            if(neighbour==current||distance>=reach)return current;
            float u=.5f+.5f*Math.Max(0f,distance)/reach;
            return neighbour+(current-neighbour)*(u*u*(3f-2f*u));
        }
        internal static bool Fault(long bay,int seed)=>bay>0&&Draw(bay,seed,17)%100<26;
        // The seed, period and phase belong to a physical room, not a rendered frame.
        internal readonly struct Circuit {
            readonly double period,offset;
            internal Circuit(long bay,int seed){
                bool faulty=Fault(bay,seed);
                period=faulty?8.2+(Draw(bay,seed,18)%580)*.01:0;
                offset=faulty?(Draw(bay,seed,19)%1731)*.01:0;
            }
            internal float Level(float time,bool steady){
                if(steady||period==0)return 1;
                double at=(time+offset)%period;
                if(at>1.48)return 1;
                double a=(at-.30)/.183,b=(at-.99)/.24;
                return (float)(1-.64*Math.Exp(-a*a)-.37*Math.Exp(-b*b));
            }
        }
        internal static int Count(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
        internal static bool Return(int index,int bag,ref int freed){
            if(index<0||index>=3)return false;
            int bit=1<<index;
            if((bag&bit)==0||(freed&bit)!=0)return false;
            freed|=bit;return true;
        }
        internal static int Carry(string[] flags,string[] read){
            int bag=0;
            if(flags!=null)foreach(string f in flags){
                if(f=="bagP02"||f=="took")bag|=1;
                if(f=="bagP24"||f=="pen"||f=="bagP42")bag|=2;
                if(f=="bagP13"||f=="bagP40")bag|=4;
            }
            if(read!=null)foreach(string id in read){
                if(id=="P02")bag|=1;
                if(id=="P24"||id=="P42")bag|=2;
                if(id=="P13"||id=="P40")bag|=4;
            }
            return bag;
        }
        internal static int Seat(ref int loaded,ref int stock,int capacity,bool one){
            int amount=Math.Max(0,Math.Min(stock,one?Math.Min(1,capacity-loaded):capacity-loaded));
            loaded+=amount;stock-=amount;return amount;
        }
        internal static float Interval(bool pump,bool single)=>pump?.816f:single?.143f:.096f;
        internal static float Cycle(float residual,float dt,bool pump,bool single) =>
            Math.Max(-dt,Math.Min(residual,0))+Interval(pump,single);
    }
}
