using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System;
using UObject = UnityEngine.Object;

namespace Weijing.Room307
{
    [DefaultExecutionOrder(-900)]
    public sealed class RoomMap : MonoBehaviour
    {
        [Tooltip("运行三层教学楼。取消勾选可查看原始教室样板。")] public bool playChapter = true;
        public TextAsset payload;
        public Shader surfaceShader, glassShader;
        public Texture2D[] maps;
        [HideInInspector] public bool assembled;
        public const int MaterialCount=72;
        public const int MeshCount=233;
        void Awake()
        {
            if(!assembled || GetComponentInChildren<MeshRenderer>(true)==null) Assemble(null);
            if(playChapter && Application.isPlaying) Weijing.AfterClass.SchoolChapter.Launch(this);
        }
        public void Assemble(Func<string,UObject,UObject> store)
        {
            if(!payload||maps==null||maps.Length!=18||!surfaceShader||!glassShader)
                throw new InvalidOperationException("Missing map references. Open the complete Room307 project, including .meta files.");
            foreach(var t in maps)if(!t)throw new InvalidOperationException("Missing Room307 texture");
            var input=new RoomGeometry(payload.bytes);
            if(input.parts.Length!=MeshCount||input.surfaces.Length!=MaterialCount)throw new InvalidOperationException("Room307 data version mismatch");
            var nodes=new Dictionary<string,Transform>(StringComparer.Ordinal);
            foreach(var t in GetComponentsInChildren<Transform>(true))nodes[t.name]=t;
            foreach(var pair in input.bindings)if(!nodes.ContainsKey(pair.Key))throw new InvalidOperationException("Missing scene node "+pair.Key);
            var mats=new Material[input.surfaces.Length];
            for(int i=0;i<mats.Length;i++)
            {
                var src=input.surfaces[i];
                bool transparent=src.name=="Float glass";
                var m=new Material(transparent?glassShader:surfaceShader){name=src.name};
                var f=src.data;
                m.SetVector("_Tint",new Vector4(f[0],f[1],f[2],f[3]));
                if(src.color>=0)m.SetTexture("_MainTex",maps[src.color]);
                if(src.name=="Blackboard"){
                    m.mainTexture=Texture2D.whiteTexture;
                    m.SetVector("_Tint",new Vector4(.016f,.05951f,.04817f,1f));
                }
                if(!transparent)
                {
                    m.SetVector("_Glow",new Vector4(f[4],f[5],f[6],0));
                    m.SetFloat("_Metal",f[7]); m.SetFloat("_Rough",src.name=="Blackboard"?.76f:f[8]);
                    if(src.normal>=0){m.SetTexture("_NormalTex",maps[src.normal]);m.SetFloat("_Bump",f[9]);}
                    if(src.orm>=0){m.SetTexture("_ORM",maps[src.orm]);m.SetFloat("_HasORM",1);}
                    m.SetFloat("_Tile",src.name=="Terrazzo"?1:0);
                    m.SetFloat("_Tube",src.name=="Tubes"?1:0);
                    m.SetFloat("_Outside",src.name.StartsWith("Tree")||src.name.StartsWith("Sky ")?1:0);
                    m.enableInstancing=true;
                }
                mats[i]=(store==null)?m:(Material)store("M"+i.ToString("D3")+"_"+
                    src.name.Replace(' ','_')+".mat",m);
            }
            var meshes=new Mesh[input.parts.Length];
            var shared=new Material[input.parts.Length][];
            for(int i=0;i<meshes.Length;i++)
            {
                var p=input.parts[i]; var a=p.attributes; int n=a.Length/8;
                var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];
                for(int k=0,j=0;k<n;k++,j+=8){
                    v[k]=new Vector3(a[j],a[j+1],a[j+2]);
                    normals[k]=new Vector3(a[j+3],a[j+4],a[j+5]);
                    uv[k]=new Vector2(a[j+6],a[j+7]);
                }
                var mesh=new Mesh{name=p.name};
                if(n>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;
                mesh.subMeshCount=p.indices.Length;
                var slots=shared[i]=new Material[p.finishes.Length];
                for(int j=0;j<p.indices.Length;j++){
                    mesh.SetTriangles(p.indices[j],j,false);
                    slots[j]=mats[p.finishes[j]];
                }
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                meshes[i]=(store==null)?mesh:(Mesh)store("Shape_"+i.ToString("D3")+".asset",mesh);
            }
            foreach(var pair in input.bindings)
            {
                var t=nodes[pair.Key];var filter=t.GetComponent<MeshFilter>();
                if(!filter)filter=t.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh=meshes[pair.Value];
                var r=t.GetComponent<MeshRenderer>();
                if(!r)r=t.gameObject.AddComponent<MeshRenderer>();
                var set=shared[pair.Value];r.sharedMaterials=set;
                bool exterior=pair.Key.StartsWith("Campus_");
                bool glass=set.Length==1&&set[0].shader==glassShader;
                r.shadowCastingMode=(glass||exterior)?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
                r.receiveShadows=!glass;
            }
            assembled=true;
        }
    }
}
