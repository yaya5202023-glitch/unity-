using System;
using System.Collections.Generic;
using System.Linq;

namespace Weijing.AfterClass
{
    [Serializable] public class SourceDef { public string id; public string[] nodes; public bool local; public Prop[] placements; }
    [Serializable] public class Prop { public string t,c,spin; public bool paper; public float[] p; public float m; }
    [Serializable] public class Zone { public string id,when,focus; public int f,r; public Prop[] props; }
    [Serializable] public class Mark { public string id; public bool extra; public float[] uv; }
    [Serializable] public class Obstacle { public int f; public float[] p; [NonSerialized] public float cos,sin; }
    [Serializable] public class Note { public string id,title,text,flag,verb,after,reverse,needs,missing,echo,alt,pose; public bool portable; public float x,y,z; public int f,r; }
    [Serializable] public class Door { public string t; public int r,f; public float x,y; public bool opened; [NonSerialized] public float k,goal; }
    [Serializable] public class SchoolData
    {
        public SourceDef[] sources; public Zone[] chunks; public Obstacle[] solids; public Note[] notes;
        public Mark[] art; public Door[] doors; public string intro;
        public void Check(IEnumerable<string> nodeNames)
        {
            var names=new HashSet<string>(nodeNames);
            if(doors.Length!=18||notes.Length<1||notes.Select(n=>n.id).Distinct().Count()!=notes.Length)
                throw new Exception("School: invalid door or note list.");
            var symbols=new HashSet<string>{"#","tile","lit","sphere"};
            foreach(var a in art)symbols.Add("$"+a.id);
            foreach(var s in sources){
                if(!symbols.Add(s.id))throw new Exception("Duplicate "+s.id);
                if(s.placements!=null&&s.placements.Length>0&&s.nodes.Length!=s.placements.Length)throw new Exception("Layout "+s.id);
                foreach(var n in s.nodes)if(!names.Contains(n))throw new Exception("Missing Room307 part "+n);
            }
            foreach(var z in chunks)foreach(var p in z.props)
                if(!symbols.Contains(p.t)||p.p.Length!=9) throw new Exception("Bad prop "+p.t+" in "+z.id);
            for(int i=1;i<=9;i++){
                if(!notes.Any(n=>n.r==i)||doors.Count(d=>d.r==i)!=2)throw new Exception("Incomplete class "+(2600+i));
            }
            foreach(var n in notes)if(!chunks.Any(z=>z.focus==n.id&&z.props.Length>0))throw new Exception("Missing outline "+n.id);
            if(!chunks.Any(z=>z.id=="Exit"))throw new Exception("Missing roof door");
        }
    }
    [Serializable] public class Walker
    {
        public float x=-1.179f,y=-15.307f,yaw=-.891f,pitch=-.724f;
        public int f=1;
    }
    [Serializable] public class Bookmark
    {
        public Walker pos;
        public string[] visited,flags;
        public bool[] opened;
        public float[] leaves;
        public float volume=.67f,mouse=1;
        public bool done;
    }

    // Game-space y points down the gallery. Height is derived from the walker's exact position
    // on each flight so there is no teleport, collider seam or accumulating gravity error.
    public sealed class WalkMap
    {
        public const float Pitch=11.23f,End=16.845f,E=8.25f,L=3.6f,U=11.85f;
        public Walker p=new Walker();
        public readonly SchoolData data;
        public readonly Note exit=new Note{title="打开天台门",x=6.42f,y=0,z=13.42f,f=4};
        readonly List<Obstacle>[] cols={null,new List<Obstacle>(),new List<Obstacle>(),new List<Obstacle>()};
        public WalkMap(SchoolData d){
            data=d;
            foreach(var a in d.solids){
                double t=a.p[4]*Math.PI/180;
                a.cos=(float)Math.Cos(t);a.sin=(float)Math.Sin(t);cols[a.f].Add(a);
            }
            ResetDoors(null);
        }
        public void ResetDoors(bool[] states,float[] leaves=null){
            for(int i=0;i<data.doors.Length;i++){
                var d=data.doors[i];d.goal=d.k=(states!=null&&i<states.Length?states[i]:d.opened)?1:0;
                if(leaves!=null&&i<leaves.Length&&!float.IsNaN(leaves[i]))d.k=Clamp(leaves[i]);
                if(states!=null&&d.f==p.f&&Hits(p.x,p.y,d,d.k)){
                    foreach(float rest in new[]{0f,1f,.25f,.5f,.75f}){
                        if(Hits(p.x,p.y,d,rest))continue;
                        d.k=rest;d.goal=rest<.5f?0:1;break;
                    }
                }
            }
        }
        static float Clamp(float a,float lo=0,float hi=1){return Math.Min(hi,Math.Max(lo,a));}
        public readonly HashSet<string> flags=new HashSet<string>();
        public bool Matches(string condition){
            return string.IsNullOrEmpty(condition)||(condition[0]=='!'?!flags.Contains(condition.Substring(1)):flags.Contains(condition));
        }
        public string Content(Note n){
            if(flags.Contains(n.flag))return n.after;
            return flags.Contains(n.echo)?n.alt:n.text;
        }
        public bool Carried(Note n){return flags.Contains("bag"+n.id);}
        public bool Take(Note n){
            if(!n.portable||Carried(n)||(n.id=="P02"&&flags.Contains("took"))||(n.id=="P48"&&flags.Contains("ball")))return false;
            flags.Add("bag"+n.id);
            if(n.flag=="took"||n.flag=="pen")flags.Add(n.flag);
            return true;
        }
        public string Verb(Note n){return flags.Contains(n.flag)?n.reverse:n.verb;}
        public string Interact(Note n){
            if(string.IsNullOrEmpty(Verb(n)))return Content(n);
            if(!Matches(n.needs))return n.missing;
            if(n.flag=="hung")flags.Remove("bagP02");
            if(n.flag=="ball")flags.Remove("bagP48");
            if(!flags.Add(n.flag))flags.Remove(n.flag);
            return Content(n);
        }
        public float Height{get{return 4*(p.f-1)+Clamp((p.x-E)/L)*(p.y<0?2:-2);}}
        public int Room { get {return (p.f-1)*3+(int)Clamp((int)Math.Floor(p.y/Pitch+.5)+2,1,3);} }
        static bool Box(float x,float y,float cx,float cy,float w,float d,float c,float s)
        {
            float ax=x-cx,ay=y-cy;
            if(Math.Abs(ax)+Math.Abs(ay)>w+d+.49f)return false;
            float u=Math.Max(0,Math.Abs(ax*c+ay*s)-w*.5f),v=Math.Max(0,Math.Abs(-ax*s+ay*c)-d*.5f);
            return u*u+v*v<.228f*.228f;
        }
        public static float Swing(float k){return 1.56f*k*k*(3-2*k);}
        bool Hits(float x,float y,Door d,float k){
            float a=Swing(k),c=-(float)Math.Sin(a),s=-(float)Math.Cos(a);
            return Box(x,y,d.x+c*.534f,d.y+s*.534f,1.067f,.087f,c,s);
        }
        public bool Valid(float x,float y){return ValidAt(x,y,p.f);}
        bool ValidAt(float x,float y,int f)
        {
            float v=Math.Abs(y);
            if(float.IsNaN(x+y)||f<1||f>4||x< -4.12f||x>13.45f||v>End-.34f)return false;
            if(x>7.25f||f==4){
                if(v>2.02f||(f==4&&x<6.70f))return false;
                if(x>7.96f&&((x<12.18f&&v<.386f)||(f==1&&y>=0)||(f==4&&y<0)))return false;
                if(f==4||x>=7.65f)return true;
            }
            foreach(var b in cols[f]){
                var a=b.p;if(Box(x,y,a[0],a[1],a[2],a[3],b.cos,b.sin))return false;
            }
            if(x>2.79f&&x<4.69f)foreach(var d in data.doors)if(d.f==f&&Hits(x,y,d,d.k))return false;
            return true;
        }
        bool ClearOfPull(float next){
            if(next<2.78f||next>4.18f)return true;
            foreach(var d in data.doors)if(d.goal==1&&d.k<1&&d.f==p.f){
                float x=d.x-next,y=d.y-p.y,a=Swing(d.k);
                if(x>0&&y>-.24f&&x*x+y*y<1.34f*1.34f&&x*Math.Cos(a)>y*Math.Sin(a))return false;
            }
            return true;
        }
        public void Move(float dx,float dy)
        {
            int n=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy)/.045));
            for(int i=0;i<n;i++){
                if((dx<=0||ClearOfPull(p.x+dx/n))&&Valid(p.x+dx/n,p.y))p.x+=dx/n;
                float next=p.y+dy/n;
                bool turn=p.x>=12.18f&&((next<0)!=(p.y<0));
                int f=turn?p.f+(next<0?-1:1):p.f;
                if(ValidAt(p.x,next,f)){p.y=next;p.f=f;}
            }
        }
        public bool TurnDoors(float dt){
            bool bump=false;
            foreach(var d in data.doors)if(d.k!=d.goal){
                float k=d.k+Clamp(d.goal-d.k,-1.38f*dt,1.38f*dt);
                if(d.f==p.f){
                    float dx=d.x-p.x,dy=d.y-p.y,a=Swing(d.k);
                    if(d.goal==1&&dx>0&&dy>-.24f&&dy<1.34f&&dx*Math.Cos(a)>dy*Math.Sin(a)&&dx*dx+dy*dy<1.34f*1.34f){
                        float stop=d.x-(float)Math.Sqrt(1.34f*1.34f-dy*dy);
                        Move(Math.Max(-1.76f*dt,stop-p.x),0);
                    }
                    int count=Math.Max(1,(int)Math.Ceiling(Math.Abs(k-d.k)*64));
                    bool blocked=false;
                    for(int i=1;i<=count;i++)if(Hits(p.x,p.y,d,d.k+(k-d.k)*i/count)){blocked=true;break;}
                    if(blocked){
                        if(d.goal==0){d.goal=1;bump=true;}
                        continue;
                    }
                }
                d.k=k;
            }
            return bump;
        }
        public bool Visible(Note a){
            if(Carried(a)||(a.id=="P48"&&flags.Contains("ball"))||((a.flag=="pen"||a.flag=="took")&&flags.Contains(a.flag)))return false;
            if(a.x>12)return p.x>10.86f&&a.f==(p.y<0?p.f:p.f-1);
            if(a.f!=p.f||p.x>8.1f||(p.x>4.32f)!=(a.x>4.32f))return false;
            return p.x>4.32f||p.f==3||Room==a.r;
        }
        public bool Visible(Door d){return d.f==p.f&&(p.x>4.15f||Room==d.r||p.f==3);}
    }
}
