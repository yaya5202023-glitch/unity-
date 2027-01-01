using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Weijing.AfterClass
{
    // The exam uses the same Xing.bytes, skeleton, bind poses and walk cycle as September.
    // Separate the camera arms before posing the lower body so the player only has two hands.
    public sealed partial class XingBody
    {
        readonly bool examRig;
        int[] sourceGroup;
        static bool ArmGroup(int group)=>group>=1&&group<=3||group>=7&&group<=9;
        internal void ExamDress(Material cloth){
            var triangles=body.triangles;var keep=new List<int>(triangles.Length);
            for(int i=0;i<triangles.Length;i+=3){
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                if(ArmGroup(sourceGroup[a])||ArmGroup(sourceGroup[b])||ArmGroup(sourceGroup[c]))continue;
                keep.Add(a);keep.Add(b);keep.Add(c);
            }
            body.SetTriangles(keep,0);
            foreach(var part in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))part.sharedMaterial=cloth;
        }
        internal Mesh Sleeve(bool left){
            int first=left?7:1;var triangles=body.triangles;
            var positions=body.vertices;var colors=body.colors32;var normals=body.normals;
            var v=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color32>();
            var uv=new List<Vector2>();var ids=new List<int>();
            var cache=new Dictionary<int,int>();
            Vector3 elbow=joints[first+1].position,wrist=joints[first+2].position;
            Vector3 original=(wrist-elbow).normalized;
            Quaternion align=Quaternion.Inverse(Quaternion.LookRotation(original,Vector3.forward));
            int Vertex(int index){
                if(cache.TryGetValue(index,out int found))return found;
                Vector3 d=align*(positions[index]-wrist);
                // Keep the loose trim on the fabric when the arm rotates up to the sight.
                float r=Mathf.Sqrt(d.x*d.x+d.y*d.y);
                if(r>.028f){
                    float u=(.028f+(r-.028f)*.27f)/r;
                    d.x*=u;d.y*=u;
                }
                int j=v.Count;cache.Add(index,j);
                v.Add(d);n.Add(align*normals[index]);c.Add(colors[index]);uv.Add(Vector2.right);
                return j;
            }
            bool Arm(int index)=>sourceGroup[index]==first||sourceGroup[index]==first+1;
            for(int i=0;i<triangles.Length;i+=3){
                int a=triangles[i],b=triangles[i+1],d=triangles[i+2];
                if(!Arm(a)||!Arm(b)||!Arm(d))continue;
                float y=(positions[a].y+positions[b].y+positions[d].y)/3;
                if(y>1.235f)continue;
                // The long split ribbon below the cuff hangs separately in the relaxed pose.
                if(y<1.09f&&colors[a].g<94&&colors[b].g<94&&colors[d].g<94)continue;
                int x=Vertex(a),z=Vertex(b),w=Vertex(d);
                if(Vector3.Dot(Vector3.Cross(v[z]-v[x],v[w]-v[x]),n[x]+n[z]+n[w])>=0){
                    ids.Add(x);ids.Add(z);ids.Add(w);
                }else{ids.Add(x);ids.Add(w);ids.Add(z);}
            }
            var result=new Mesh{name=left?"星 · 左袖 / V5.4":"星 · 右袖 / V5.4"};
            result.SetVertices(v);result.SetNormals(n);result.SetColors(c);result.SetUVs(0,uv);result.SetTriangles(ids,0);
            return result;
        }
        internal void Lower(Walker p,Stride m,float time,float height,float fov,float crouch){
            Show(p,time,height,m,true,fov);
            if(crouch<.001f)return;
            var drop=.49f*crouch;root.position-=Vector3.up*drop;
            float hip=Mathf.Acos(Mathf.Clamp01(1-drop/.804f));
            for(int side=0;side<2;side++){
                int thigh=side==0?4:10;
                float step=Mathf.Sin(m.phase+side*Mathf.PI)*m.pace*.22f;
                float knee=hip*1.98f;
                joints[thigh].localRotation=Quaternion.Euler(-(hip+step)*Mathf.Rad2Deg,0,side==0?5:-5);
                joints[thigh+1].localRotation=Quaternion.Euler(knee*Mathf.Rad2Deg,0,0);
                joints[thigh+2].localRotation=Quaternion.Euler((hip+step-knee)*Mathf.Rad2Deg,0,0);
            }
            joints[13].localRotation*=Quaternion.Euler(-crouch*12f,0,0);
        }
        internal void Portrait(Transform stage,Material cloth){
            root.gameObject.SetActive(true);root.SetParent(stage,false);root.localPosition=Vector3.zero;
            root.localRotation=Quaternion.Euler(0,185,0);
            foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>()){
                renderer.gameObject.layer=29;renderer.sharedMaterial=cloth;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
    public sealed partial class ExamHall
    {
        XingBody actor;
        Mesh leftSleeve,rightSleeve;
        readonly Stride gait=new Stride();
        readonly Walker playerPose=new Walker();
        void Dress(){
            actor=new XingBody(transform,true);
            leftSleeve=Keep(actor.Sleeve(true));rightSleeve=Keep(actor.Sleeve(false));
            var cloth=Keep(new Material(white));cloth.SetFloat("_Avatar",1);cloth.SetFloat("_Faces",0);
            actor.ExamDress(cloth);
        }
        void Sleeve(Transform parent,bool left,Vector3 wrist,Vector3 elbow){
            Transform m=Part(parent,left?"左袖 · 星":"右袖 · 星",left?leftSleeve:rightSleeve,weaponPaint,wrist,30);
            m.localRotation=Quaternion.LookRotation(wrist-elbow,Vector3.up)*Quaternion.Euler(0,0,left?102:-102);
            float length=Vector3.Distance(elbow,wrist);
            m.localScale=V(1.15f,1.15f,length/.283f);
        }
        void BodyFrame(){
            playerPose.x=Position.x;playerPose.y=Position.z;playerPose.yaw=yaw*Mathf.Deg2Rad;
            playerPose.pitch=-tilt*Mathf.Deg2Rad;
            gait.phase=stride;gait.pace=pace;gait.forward=moveY;gait.side=moveX;gait.run=run;
            gait.air=!body.isGrounded;gait.offset=Mathf.Clamp(Position.y-.047f,0,.75f);
            gait.sink=land*.4f;
            actor.Lower(playerPose,gait,t,Position.y-gait.offset,cam.fieldOfView,duck);
        }
    }
}