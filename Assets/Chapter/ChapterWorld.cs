using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Weijing.Room307;
using Object = UnityEngine.Object;

namespace Weijing.AfterClass
{
    // Each source template is merged once, per material. All nine bays share these buffers.
    public sealed partial class ChapterWorld
    {
        const string Root="AfterClass/";
        readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
        readonly Dictionary<string,GameObject> templates=new Dictionary<string,GameObject>();
        readonly Dictionary<string,Mark> regions=new Dictionary<string,Mark>();
        readonly List<(Zone zone,GameObject obj)> chunks=new List<(Zone,GameObject)>();
        readonly List<(Transform obj,float y,float amp,float phase,Quaternion rot)> drifters=new List<(Transform,float,float,float,Quaternion)>();
        readonly List<(Transform obj,Vector3 home,Quaternion rest)> curtains=new List<(Transform,Vector3,Quaternion)>();
        readonly List<Transform> doors=new List<Transform>();
        readonly List<Object> owned=new List<Object>();
        readonly SchoolData data;
        readonly Transform root;
        readonly Material paint,print,print2,lit,tile;
        readonly List<(Transform t,string flag,float angle)> rotors=new List<(Transform,string,float)>();
        readonly Mesh cube,sphere;
        readonly Dictionary<string,Mesh> cards=new Dictionary<string,Mesh>();
        Transform gate;
        static Vector3 XYZ(float[] p){return new Vector3(p[0],p[2],p[1]);}
        static Quaternion Rotation(float[] p){return Quaternion.Euler(p[7],p[6],p[8]);}
        static Vector3 Scale(float[] p){return new Vector3(p[3],p[5],p[4]);}
        static GameObject Group(string id,Transform parent){
            var obj=new GameObject(id);obj.transform.SetParent(parent,false);return obj;
        }
        T Keep<T>(T item) where T:Object {owned.Add(item);return item;}
        public void Dispose(){
            ReleaseDesks();
            for(int n=owned.Count-1;n>=0;n--)if(owned[n])Object.Destroy(owned[n]);
            owned.Clear();
        }
        static void Mount(Transform parent,string name,Mesh mesh,Material material,bool cast=true)
        {
            var obj=Group(name,parent);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=cast?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        }
        GameObject Model(string key,Transform parent)
        {
            if(templates.TryGetValue(key,out var existing)){
                var instance=Object.Instantiate(existing,parent,false);instance.name=key;return instance;
            }
            var s=data.sources.First(t=>t.id==key);
            var batch=new Dictionary<Material,List<CombineInstance>>();
            for(int index=0;index<s.nodes.Length;index++){
                var name=s.nodes[index];
                var target=nodes[name];
                var basis=s.local?target.worldToLocalMatrix:Matrix4x4.identity;
                if(s.placements!=null&&index<s.placements.Length){
                    var p=s.placements[index].p;
                    basis=Matrix4x4.TRS(XYZ(p),Rotation(p),Scale(p))*basis;
                }
                AddDesk(key,index,name,basis*target.localToWorldMatrix,batch);
                foreach(var mf in target.GetComponentsInChildren<MeshFilter>(true)){
                    if(key!="fold"&&mf.transform.IsChildOf(nodes["Folded_Crane"]))continue;
                    var mats=mf.GetComponent<MeshRenderer>().sharedMaterials;
                    for(int k=0;k<mats.Length;k++){
                        var m=mats[k];
                        if(!batch.ContainsKey(m))batch[m]=new List<CombineInstance>();
                        batch[m].Add(new CombineInstance{mesh=mf.sharedMesh,subMeshIndex=k,transform=basis*mf.transform.localToWorldMatrix});
                    }
                }
            }
            var obj=Group(key,parent);
            foreach(var pair in batch){
                var mesh=Keep(new Mesh{name=key+" • "+pair.Key.name,indexFormat=IndexFormat.UInt32});
                mesh.CombineMeshes(pair.Value.ToArray(),true,true,false);
                mesh.RecalculateBounds();
                Mount(obj.transform,pair.Key.name,mesh,pair.Key,key!="out"&&pair.Key.renderQueue<3000);
            }
            templates[key]=obj;return obj;
        }
        // Flat labels face local -Z. They are printed on both sides, including in mid-air.
        Mesh Card(string id){
            if(cards.TryGetValue(id,out var cached))return cached;
            float[] r;
            if(id.StartsWith("@")){
                int n=int.Parse(id.Substring(1))-1;
                r=new float[]{(n%8)*512+4,(n/8)*512+4,504,504};
            }else r=regions[id].uv;
            float x=r[0]/4096f,y=1-(r[1]+r[3])/4096f,u=x+r[2]/4096f,v=y+r[3]/4096f;
            var g=Keep(new Mesh{name=id});
            g.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)};
            g.uv=new[]{new Vector2(x,y),new Vector2(x,v),new Vector2(u,v),new Vector2(u,y)};
            g.colors=new[]{Color.white,Color.white,Color.white,Color.white};g.triangles=new[]{0,1,2,0,2,3};g.RecalculateNormals();g.RecalculateBounds();
            cards[id]=g;return g;
        }
        // Compact batches for painted wood, printed surfaces and lit fixtures.
        sealed class Builder
        {
            readonly List<Vector3> verts=new List<Vector3>(),norms=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> ix=new List<int>();
            readonly List<Color32> colors=new List<Color32>();
            readonly Dictionary<Mesh,(Vector3[] v,Vector3[] n,Vector2[] u,int[] t)> cache=new Dictionary<Mesh,(Vector3[],Vector3[],Vector2[],int[])>();
            public void Add(Prop prop,Mesh mesh){
                if(!cache.TryGetValue(mesh,out var src))cache.Add(mesh,src=(mesh.vertices,mesh.normals,mesh.uv,mesh.triangles));
                var p=prop.p;int at=verts.Count;
                var q=Rotation(p);var mat=Matrix4x4.TRS(XYZ(p),q,Scale(p));
                ColorUtility.TryParseHtmlString("#"+prop.c,out var tint);
                Color32 col=QualitySettings.activeColorSpace==ColorSpace.Linear?tint.linear:tint;
                bool stone=prop.t=="tile";
                for(int i=0;i<src.v.Length;i++){
                    verts.Add(mat.MultiplyPoint3x4(src.v[i]));norms.Add(q*src.n[i]);colors.Add(col);
                    var st=src.u[i];if(stone)st=Vector2.Scale(st,new Vector2(p[3]*.5f,p[4]*.5f));uv.Add(st);
                }
                foreach(int i in src.t)ix.Add(at+i);
            }
            public Mesh Finish(string name){
                var g=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
                g.SetVertices(verts);g.SetNormals(norms);g.SetUVs(0,uv);g.SetColors(colors);g.SetTriangles(ix,0);g.RecalculateBounds();return g;
            }
        }
        public ChapterWorld(RoomMap map,SchoolData d,Transform parent)
        {
            root=parent;data=d;
            foreach(var t in map.GetComponentsInChildren<Transform>(true))nodes[t.name]=t;
            d.Check(nodes.Keys);
            foreach(var region in data.art)regions[region.id]=region;
            var shader=Resources.Load<Shader>(Root+"Printed");
            if(!shader)throw new Exception("Printed shader missing.");
            paint=Keep(new Material(shader){name="Enamel"});
            print=Keep(new Material(shader){name="Notices",mainTexture=Resources.Load<Texture2D>(Root+"PrintMaster")});
            print2=Keep(new Material(shader){name="Campus print",mainTexture=Resources.Load<Texture2D>(Root+"CampusPrint")});
            lit=Keep(new Material(shader){name="Glazing"});lit.SetFloat("_Light",.86f);
            tile=Keep(new Material(shader){name="Landing",mainTexture=map.maps.FirstOrDefault(t=>t.name=="Aggregate")});
            var tmp=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube=tmp.GetComponent<MeshFilter>().sharedMesh;tmp.SetActive(false);Object.Destroy(tmp);
            tmp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere=tmp.GetComponent<MeshFilter>().sharedMesh;tmp.SetActive(false);Object.Destroy(tmp);
            proof=Stock("Proofs","ffffff",.17f,.01f,true);
            PrepareDesks(map);
            foreach(var zone in data.chunks){
                var chunk=Group(zone.id,root);
                chunks.Add((zone,chunk));var batch=new Dictionary<Material,Builder>();
                if(MakeArtifact(zone,chunk.transform))continue;
                foreach(var prop in zone.props){
                    string t=prop.t;var p=prop.p;GameObject obj;
                    if(t.StartsWith("$")||t=="#"||t=="tile"||t=="lit"||t=="sphere"){
                        var m=(t=="#"||t=="sphere")?paint:t=="lit"?lit:t=="tile"?tile:regions[t.Substring(1)].extra?print2:print;
                        int slot=t.StartsWith("$")?ChapterArtifacts.Proof(zone,t):0;
                        if(slot>0)m=proof;
                        var mesh=slot>0?Card("@"+slot):t.StartsWith("$")?Card(t.Substring(1)):t=="sphere"?sphere:cube;
                        if(prop.m==0){
                            if(!batch.ContainsKey(m))batch[m]=new Builder();
                            batch[m].Add(prop,mesh);
                            if(prop.paper){
                                var b=(float[])p.Clone();Vector3 off=Rotation(p)*new Vector3(0,0,.00055f);
                                b[0]+=off.x;b[1]+=off.z;b[2]+=off.y;b[4]=.00085f;
                                if(!batch.ContainsKey(paint))batch[paint]=new Builder();
                                batch[paint].Add(new Prop{t="#",c="ede3c8",p=b},cube);
                            }
                            continue;
                        }
                        obj=Group(t,chunk.transform);Mount(obj.transform,t,mesh,m,false);
                    }else obj=Model(t,chunk.transform);
                    var tr=obj.transform;tr.localPosition=XYZ(p);tr.localRotation=Rotation(p);tr.localScale=Scale(p);
                    if(zone.id=="Class 2601"&&t.StartsWith("curtain"))curtains.Add((tr,tr.localPosition,tr.localRotation));
                    if(!string.IsNullOrEmpty(prop.spin))rotors.Add((tr,prop.spin,p[6]));
                    if(prop.m!=0)drifters.Add((tr,p[2],prop.m,drifters.Count*2.39f,tr.localRotation));
                }
                foreach(var p in batch)Mount(chunk.transform,p.Key.name,Keep(p.Value.Finish(zone.id)),p.Key,p.Key!=print&&p.Key!=print2&&p.Key!=lit);
                if(zone.id=="Exit"){
                    gate=chunk.transform;gate.position=new Vector3(6.436f,12,-.584f);
                }
            }
            FinishDesks();
            foreach(var c in chunks)if(c.zone.focus=="P22"){
                var r=c.obj.transform.Find(proof.name);
                if(r)rankings.Add(r.GetComponent<Renderer>());
            }
            foreach(var door in d.doors){
                var leaf=Model(door.t,root).transform;
                leaf.position=new Vector3(door.x,(door.f-1)*4,door.y);doors.Add(leaf);
            }
        }
        public GameObject Item(Note note,bool activeOnly=false){
            foreach(var el in chunks)if(el.zone.focus==note.id&&(!activeOnly||el.obj.activeInHierarchy))return el.obj;
            return null;
        }
        // Use the dimensions and local orientation of the actual print in the room.
        public bool PrintPose(Note note,out Vector3 point,out Quaternion rotation,out float span){
            point=Vector3.zero;rotation=Quaternion.identity;span=0;
            foreach(var pair in chunks){
                if(pair.zone.focus!=note.id||!pair.obj.activeInHierarchy)continue;
                foreach(var prop in pair.zone.props){
                    if(!prop.t.StartsWith("$",StringComparison.Ordinal))continue;
                    var p=prop.p;
                    point=pair.obj.transform.TransformPoint(XYZ(p));
                    rotation=pair.obj.transform.rotation*Rotation(p);
                    span=Mathf.Max(p[3],p[5]);
                    return true;
                }
            }
            return false;
        }
        public Quaternion Pose(Note note){
            switch(note.pose){
                case "bread":return Quaternion.Euler(-78,8,-7);
                case "fold":return Quaternion.Euler(-28,-34,-6);
                case "pen":return Quaternion.Euler(-64,119,0);
                case "chalk":return Quaternion.Euler(-13,1,16);
                case "ball":return Quaternion.Euler(-23,16,-12);
            }
            var art=chunks.First(x=>x.zone.focus==note.id).zone.props.FirstOrDefault(v=>v.t.StartsWith("$"));
            return Quaternion.Euler(-7,10,-5)*(art==null?Quaternion.identity:Quaternion.Inverse(Rotation(art.p)));
        }
        public void Draw(WalkMap map,float time,float opening,string hidden=null,bool title=false)
        {
            bool orange=map.flags.Contains("sea");
            if(orange!=rankingsChanged){
                var block=new MaterialPropertyBlock();
                block.SetFloat("_UnderNote",orange?1:0);
                foreach(var item in rankings)item.SetPropertyBlock(block);
                rankingsChanged=orange;
            }
            var p=map.p;float stage=Mathf.Clamp(map.Height*.25f,0,2);
            foreach(var el in chunks){
                var z=el.zone;bool visible=z.id=="Campus"||z.f==p.f;
                if(z.id.StartsWith("Stair",StringComparison.Ordinal))visible=true;
                if(hidden=="P50"&&z.id=="Stair Origami")visible=false;
                if(p.x>7.65f&&z.f==p.f+(p.y<0?1:-1)&&(z.r==0||z.r%3==2))visible=true;
                if(z.r>0&&p.x<4&&p.f!=3&&Mathf.Abs(p.y)<16.52f)visible=z.r==map.Room;
                if(z.id=="Campus")el.obj.transform.position=Vector3.up*(stage*3.35f);
                visible=visible&&map.Matches(z.when)&&(string.IsNullOrEmpty(z.focus)||(z.focus!=hidden&&!map.flags.Contains("bag"+z.focus)));
                if(el.obj.activeSelf!=visible)el.obj.SetActive(visible);
            }
            for(int j=0;j<doors.Count;j++){
                var d=data.doors[j];bool show=d.f==p.f||(p.x>7.65f&&d.f==p.f+(p.y<0?1:-1)&&d.r%3==2);
                if(doors[j].gameObject.activeSelf!=show)doors[j].gameObject.SetActive(show);
                if(show)doors[j].localRotation=Quaternion.Euler(0,90+WalkMap.Swing(d.k)*Mathf.Rad2Deg,0);
            }
            if(p.f==3)foreach(var el in drifters){
                Vector3 v=el.obj.localPosition;v.y=el.y+Mathf.Sin(time*.61f+el.phase)*el.amp;el.obj.localPosition=v;
                el.obj.localRotation=el.rot*Quaternion.Euler(0,0,5.3f*Mathf.Sin(time*.52f+el.phase));
            }
            for(int i=0;i<curtains.Count;i++){
                var c=curtains[i];float wind=title?.01f+.014f*Mathf.Sin(.94f*time+i*1.7f)+.006f*Mathf.Sin(time*1.48f+i):0;
                c.obj.localRotation=c.rest*Quaternion.Euler(0,0,wind*Mathf.Rad2Deg);
                c.obj.localPosition=c.home+Vector3.right*(wind*3.11f);
            }
            foreach(var fan in rotors)fan.t.localRotation=Quaternion.Euler(0,fan.angle+(title&&fan.flag=="fan1"?52.14f*time:map.flags.Contains(fan.flag)?194.8f*time:0),0);
            gate.localRotation=Quaternion.Euler(0,-90+84*opening,0);
        }
    }
}
