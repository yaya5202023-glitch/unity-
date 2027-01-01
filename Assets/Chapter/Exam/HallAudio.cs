using System;
using System.Collections.Generic;
using UnityEngine;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        readonly Dictionary<string,AudioClip> library=new Dictionary<string,AudioClip>();
        readonly AudioSource[] voices=new AudioSource[32];
        readonly string[] stoneSteps={"Stone0","Stone1","Stone2","Stone3"};
        readonly string[] woodSteps={"Wood0","Wood1","Wood2","Wood3"};
        readonly string[] rifles={"K28_A","K28_B","K28_C"};
        int footIndex;
        float lastStep;
        bool foleyReady=true;
        int voice;
        AudioSource hum,wind,rain;
        AudioSource Speaker(){
            var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;
            return a;
        }
        // Short, original Foley. Render once, then reuse clips so fast shots can overlap.
        void MakeSounds(){
            const int hz=32000;var random=new System.Random(416);
            float S(float f,float s)=>Mathf.Sin(6.2831853f*f*s);
            float E(float a,float rate)=>Mathf.Exp(-a*rate);
            void Sound(string name,float length,Func<float,float,float,float,float> f,bool reflect=false){
                float[] samples=new float[(int)(hz*length)];float lo=0,mid=0,envelope=0;
                for(int i=0;i<samples.Length;i++){
                    float time=(float)i/hz,w=(float)random.NextDouble()*2-1;
                    lo+=.048f*(w-lo);mid+=.35f*(w-mid);
                    float y=f(time,w,mid,lo);
                    if(reflect){
                        if(i>1517)y+=samples[i-1517]*.223f;
                        if(i>2831)y+=samples[i-2831]*.166f;
                        if(i>4709)y+=samples[i-4709]*.116f;
                    }
                    y*=Mathf.Min(1,time*4100)*Mathf.Min(1,(length-time)*62);
                    samples[i]=y;envelope=Mathf.Max(Mathf.Abs(y),envelope);
                }
                for(int i=0;i<samples.Length;i++)samples[i]=.83f*samples[i]/Mathf.Max(.35f,envelope);
                var clip=Keep(AudioClip.Create("Exam / "+name,samples.Length,1,hz,false));
                clip.SetData(samples,0);library.Add(name,clip);
            }
            for(int j=0;j<2;j++){
                float depth=j==0?1:.686f;
                Sound(j==0?"shot":"heavy",.92f,(a,x,m,l)=>{
                    float t0=a*depth;
                    float snap=(x*.74f+m*1.33f)*E(t0,97);
                    float body=(S(77+173*E(t0,41),t0)*.83f+3.4f*l+.62f*m)*E(t0,17);
                    float tail=(l*1.34f+m*.21f)*E(t0,5.2f);
                    float metal=a>.074f?(x*.32f+S(1591,a)*.17f)*E(a-.074f,73):0;
                    return (float)Math.Tanh(snap+body+tail+metal);
                },true);
            }
            Sound("tail",.82f,(a,x,m,l)=>{
                float delay=a-.061f;
                return delay<=0?0:(l*1.55f+m*.19f)*E(delay,5.6f)*(1-E(delay,75f));
            },true);
            Sound("out",.305f,(a,x,m,l)=>(m+S(627,a)*.25f)*E(a,73)+(a>.055f?(x*.49f+l)*E(a-.055f,13):0),true);
            Sound("in",.279f,(a,x,m,l)=>(m+S(228,a)*.76f)*E(a,36)+(a>.042f?(.68f*x+S(1374,a)*.41f)*E(a-.042f,72):0),true);
            Sound("click",.118f,(a,x,m,l)=>(x*.93f+S(1429,a)*.56f+S(2797,a)*.33f)*E(a,89));
            Sound("case",.329f,(a,x,m,l)=>(S(4281,a)+S(3147,a)*.76f+S(7128,a)*.51f)*E(a,28));
            Sound("hit",.163f,(a,x,m,l)=>(m*.33f+S(847+630*a,a)+S(1753,a)*.46f)*E(a,45));
            Sound("tick",.238f,(a,x,m,l)=>(m+x*.29f+S(496,a)*.29f)*E(a,31),true);
            Sound("warn",.57f,(a,x,m,l)=>(S(382+188*a,a)+S(797+256*a,a)*.47f)*Mathf.Sin(5.51f*a)*.47f);
            Sound("bell",2.46f,(a,x,m,l)=>(S(725,a)+S(729,a)*.6f+S(1538,a)*.41f+S(2300,a)*.17f)*E(a,2.62f),true);
            Sound("hurt",.58f,(a,x,m,l)=>(S(121-147*a,a)+m*.42f+3*l)*E(a,7));
            Sound("buzz",3,(a,x,m,l)=>(S(100,a)*.34f+S(200,a)*.135f+S(300,a)*.064f+l*.31f)*(.73f+.16f*S(2,a)));
            library["step"]=Resources.Load<AudioClip>("AfterClass/Step");
            library["paper"]=Resources.Load<AudioClip>("AfterClass/Rustle");
            // The old clips remain available as fallbacks for a partial import.
            void Install(string key,string asset,string fallback){
                var clip=Resources.Load<AudioClip>("AfterClass/ExamFoley/"+asset);
                if(!clip){
                    foleyReady=false;
                    Debug.LogWarning("Exam / missing sound "+asset);
                    clip=library[fallback];
                }
                library[key]=clip;
            }
            foreach(string name in rifles)Install(name,name,"shot");
            foreach(string name in stoneSteps)Install(name,name,"step");
            foreach(string name in woodSteps)Install(name,name,"step");
            Install("S06","S06","heavy");
            Install("Corridor","Corridor","tail");
            Install("Classroom","Classroom","tail");
            Install("glass","ClockGlass","tick");
            var thunder=Resources.Load<AudioClip>("Exam/Storm");
            library["Storm"]=thunder?thunder:library["Corridor"];
            var downfall=Resources.Load<AudioClip>("Exam/Rain");
            if(downfall){rain=Speaker();rain.clip=downfall;rain.loop=true;rain.volume=0;rain.Play();}
            for(int i=0;i<voices.Length;i++)voices[i]=Speaker();
            hum=Speaker();hum.clip=library["buzz"];hum.loop=true;hum.volume=0;hum.Play();
            wind=Speaker();wind.clip=Resources.Load<AudioClip>("AfterClass/Pages");wind.loop=true;wind.pitch=.52f;wind.volume=0;wind.Play();
        }
        void PlayDischarge(bool pump){
            string key=pump?"S06":rifles[(data.shots-1)%rifles.Length];
            bool hall=Mathf.Abs(Position.x)<2.9f;
            float variation=UnityEngine.Random.Range(.972f,1.024f);
            // Restore the earlier transient. The Foley carries the low end, with a shorter
            // secondary attack on automatic fire to leave room for the reflections.
            Play(key,pump?.64f:.59f,variation);
            Play(pump?"heavy":"shot",burstCount<=1?.57f:.44f,variation*(pump?.92f:1.04f));
            float tail=(hall?.43f:.24f)*(burstCount<=1?1f:.54f);
            Play(hall?"Corridor":"Classroom",tail,pump?.88f:variation,-.18f*Find(here).side);
        }
        void Footfall(bool landing){
            if(!landing&&t-lastStep<.115f)return;
            lastStep=t;
            long sector=Math.Max(0L,origin+(long)Mathf.Floor(Position.z/Span));
            bool wood=Encounter.Wood(Find(sector).side,Position.x,Position.z-Z(sector));
            string[] set=wood?woodSteps:stoneSteps;
            int n=footIndex++&3;
            float gain=(landing?.56f:(wood?.38f:.36f)+.115f*run)*(1-.38f*duck);
            Play(set[n],gain,landing?.82f:UnityEngine.Random.Range(.949f,1.057f),(n&1)==0?-.105f:.105f);
        }
        void Play(string key,float gain,float freq=1,float pan=0){
#if UNITY_EDITOR
            if(mono!=null)BeginSound(key,gain,freq);
#endif
            if(test||vol<.001f)return;
            var src=voices[voice++%voices.Length];src.Stop();src.pitch=freq;src.clip=library[key];
            src.volume=gain*vol*.79f;src.panStereo=pan;src.Play();
        }
        void Listen(){
            if(rain){
                float near=Ease((3.05f-Position.x*Find(here).side)/5.57f);
                rain.volume=(test||paused)?0:vol*(.11f+.20f*near);
                rain.panStereo=-.34f*Find(here).side*cam.transform.right.x;
            }
            hum.volume=(test||paused)?0:vol*(.016f+.056f*Ease((Mathf.Abs(Position.x)-1.7f)/3))*ExamRules.Lamp(here,data.seed,t,data.steady);
            wind.volume=(test||paused)?0:vol*(.07f+.13f*Ease((Mathf.Abs(Position.x)-2)/4));
        }
    }
}