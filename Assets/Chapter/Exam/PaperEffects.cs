using UnityEngine;
using Random=UnityEngine.Random;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        sealed class Bit{
            public Transform obj;public float time;public Vector3 v;public bool brass,glass;
        }
        readonly Bit[] flecks=new Bit[88],cases=new Bit[22];
        readonly Transform[] holes=new Transform[80];
        Transform tracer;
        Mesh brass,redCase,fragment,slipMesh;
        int holeIx,bitIx,caseIx;
        float lineTimer;
        void MakeFX(){
            build.Tube(V(0,0,-.002f),V(0,0,0),.028f,.021f,0x423932,9);
            build.Tube(V(0,0,-.003f),V(0,0,-.002f),.014f,.014f,0x171a16,8);
            var h=Bake("弹痕");
            for(int i=0;i<holes.Length;i++)holes[i]=Part(transform,"痕",h,white);
            build.Box(0,0,0,.11f,.005f,.076f,Paper,5);build.Box(0,0,.015f,.048f,.008f,.01f,Red);
            var slip=slipMesh=Bake("碎纸");
            build.Fold(V(-.04f,.008f,.022f),V(.048f,-.005f,.016f),V(-.017f,.004f,-.062f),0xb9d6e9,0x718ca3);
            build.Rail(V(-.04f,.008f,.022f),V(-.017f,.004f,-.062f),.003f,.003f,0xd0e8ef,4);
            fragment=Bake("碎裂的表蒙");
            for(int j=0;j<2;j++){
                build.Tube(V(0,-.021f,0),V(0,.021f,0),.0079f,.0079f,j==0?Gold:0xba4424,10);
                build.Tube(V(0,-.023f,0),V(0,-.015f,0),.009f,.009f,Gold,10);
                if(j==0)brass=Bake("弹壳");else redCase=Bake("霰弹壳");
            }
            for(int i=0;i<flecks.Length;i++)flecks[i]=new Bit{obj=Part(transform,"纸屑",slip,white)};
            for(int i=0;i<cases.Length;i++)cases[i]=new Bit{obj=Part(transform,"抛壳",brass,white),brass=true};
            build.Box(0,0,0,.0035f,.0035f,1,0xffbf67,4);
            tracer=Part(transform,"曳光",Bake("曳光"),white);
        }
        void ClearFX(){
            holeIx=bitIx=caseIx=0;
            foreach(var h in holes)h.gameObject.SetActive(false);
            foreach(var b in flecks){b.time=0;b.obj.gameObject.SetActive(false);}
            foreach(var b in cases){b.time=0;b.obj.gameObject.SetActive(false);}
            tracer.gameObject.SetActive(false);lineTimer=0;
        }
        void ShiftFX(Vector3 s){
            foreach(var h in holes)h.position+=s;
            foreach(var b in flecks)b.obj.position+=s;
            foreach(var b in cases)b.obj.position+=s;
            tracer.position+=s;
        }
        void Dent(Vector3 p,Vector3 n){
            var h=holes[holeIx++%holes.Length];
            h.gameObject.SetActive(true);h.SetPositionAndRotation(p+n*.005f,Quaternion.LookRotation(-n)*Quaternion.Euler(0,0,Random.value*360));
            h.localScale=Vector3.one*Random.Range(.81f,1.15f);
        }
        void Streak(Vector3 p){
            var start=models[data.slot].flame.position;
            var q=Vector3.Lerp(start,p,.44f);var d=p-q;
            tracer.SetPositionAndRotation(q+d*.5f,Quaternion.LookRotation(d));
            tracer.localScale=V(1,1,d.magnitude);tracer.gameObject.SetActive(true);lineTimer=.033f;
        }
        void Shatter(Vector3 p,Vector3 normal){
            for(int i=0;i<22;i++){
                var b=flecks[bitIx++%flecks.Length];
                b.time=Random.Range(.6f,1.27f);b.glass=true;
                b.obj.GetComponent<MeshFilter>().sharedMesh=fragment;
                b.v=normal*Random.Range(1.12f,2.77f)+Vector3.up*Random.Range(-.48f,1.89f)
                    +Vector3.forward*Random.Range(-1.86f,1.86f);
                b.obj.SetPositionAndRotation(p+normal*.028f,Random.rotation);
                b.obj.localScale=Vector3.one*Random.Range(.53f,1.41f);
                b.obj.gameObject.SetActive(true);
            }
        }
        void Burst(Vector3 p,Vector3 n,int count){
            for(int i=0;i<count;i++){
                var b=flecks[bitIx++%flecks.Length];b.time=Random.Range(.53f,1.41f);
                if(b.glass){b.glass=false;b.obj.GetComponent<MeshFilter>().sharedMesh=slipMesh;}
                b.v=n*Random.Range(.25f,1.81f)+Random.insideUnitSphere*2.87f+Vector3.up*.8f;
                b.obj.localScale=Vector3.one*(count>4?Random.Range(.65f,1.68f):.28f);
                b.obj.SetPositionAndRotation(p,Random.rotation);b.obj.gameObject.SetActive(true);
            }
        }
        void Eject(bool heavy){
            var b=cases[caseIx++%cases.Length];b.time=2.43f;
            b.v=view.TransformDirection(V(Random.Range(1.3f,2.15f),Random.Range(1.06f,1.84f),Random.Range(-.24f,.5f)));
            b.obj.GetComponent<MeshFilter>().sharedMesh=heavy?redCase:brass;
            b.obj.localScale=Vector3.one*(heavy?1.34f:1);
            b.obj.SetPositionAndRotation(view.TransformPoint(V(.057f,.007f,.148f)),view.rotation*Quaternion.Euler(90,0,0));
            b.obj.gameObject.SetActive(true);
        }
        void Simulate(Bit[] pool){
            foreach(var b in pool){
                if(b.time<=0)continue;
                b.time-=dt;if(b.time<=0){b.obj.gameObject.SetActive(false);continue;}
                Vector3 p=b.obj.position;
                bool hard=b.brass||b.glass;
                b.v+=Vector3.down*((hard?9.81f:4.74f)*dt);
                if(!hard)b.v*=Mathf.Exp(-dt*1.65f);
                var q=p+b.v*dt;
                if(hard&&Physics.Linecast(p,q,out var hit,WorldMask)){
                    q=hit.point+hit.normal*.015f;b.v=Vector3.Reflect(b.v,hit.normal)*.38f;
                    if(b.brass&&b.v.sqrMagnitude>2)Play("case",.082f,Random.Range(.86f,1.22f));
                }
                q.y=Mathf.Max(.014f,q.y);b.obj.position=q;
                b.obj.Rotate(V(254,367,642)*Mathf.Min(1,b.v.magnitude)*dt);
            }
        }
        void Particles(){
            if(lineTimer>0&&(lineTimer-=dt)<=0)tracer.gameObject.SetActive(false);
            Simulate(cases);Simulate(flecks);
        }
    }
}