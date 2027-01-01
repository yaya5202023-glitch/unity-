using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Weijing.AfterClass
{
    // The dressed model and the original joint centres are exported together.
    // R/U/F axes here are identical to the binary layout (the Web player mirrors Z).
    public sealed partial class XingBody : IDisposable
    {
        readonly Transform root;
        readonly Transform[] joints;
        readonly Matrix4x4[] bind;
        readonly Material material;
        readonly Mesh body,head;
        public XingBody(Transform player,bool exam=false)
        {
            examRig=exam;
            var bytes=Resources.Load<TextAsset>("AfterClass/Xing");
            var shader=Resources.Load<Shader>("AfterClass/Printed");
            if(!bytes||!shader)throw new InvalidDataException("Missing Xing player resources");
            material=new Material(shader){name="Xing · Silk"};
            material.SetFloat("_Light",.07f);
            root=new GameObject("星 · V5.4").transform;
            root.SetParent(player,false);
            using(var r=new BinaryReader(new MemoryStream(bytes.bytes,false))){
                if(r.ReadUInt32()!=0x35474e58||r.ReadInt32()!=18)throw new InvalidDataException("Xing rig version");
                string[] labels={"Root","Arm.R","Forearm.R","Hand.R","Thigh.R","Shin.R","Foot.R",
                    "Arm.L","Forearm.L","Hand.L","Thigh.L","Shin.L","Foot.L","Skirt","Hem","Head","Tail.R","Tail.L"};
                joints=new Transform[labels.Length];bind=new Matrix4x4[labels.Length];
                for(int k=0;k<joints.Length;k++){
                    int parent=r.ReadInt32();
                    var j=joints[k]=new GameObject(labels[k]).transform;
                    j.SetParent(parent<0?root:joints[parent],false);
                    j.position=root.TransformPoint(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
                    bind[k]=j.worldToLocalMatrix*root.localToWorldMatrix;
                }
                body=Read(r,false);head=Read(r,true);
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Xing mesh size");
            }
            root.gameObject.SetActive(false);
        }
        Mesh Read(BinaryReader r,bool shadow)
        {
            int count=r.ReadInt32(),length=r.ReadInt32();
            var p=new Vector3[count];var normal=new Vector3[count];var col=new Color32[count];
            if(examRig&&!shadow)sourceGroup=new int[count];
            var w=new BoneWeight[count];var tri=new int[length];
            for(int k=0;k<count;k++){
                p[k]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/15000f;
                normal[k]=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte()).normalized;
                var tint=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                col[k]=!examRig&&QualitySettings.activeColorSpace==ColorSpace.Linear?(Color32)((Color)tint).linear:tint;
                int a=r.ReadByte(),b=r.ReadByte();float t=r.ReadByte()/255f;r.ReadByte();
                if(examRig&&!shadow)sourceGroup[k]=a;
                w[k]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t};
            }
            for(int k=0;k<length;k++)tri[k]=r.ReadInt32();
            string label=shadow?"Crown · shadow":"Xing · dress";
            var mesh=new Mesh{name=label,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=p;mesh.normals=normal;mesh.colors32=col;mesh.boneWeights=w;
            mesh.bindposes=bind;mesh.triangles=tri;mesh.RecalculateBounds();
            var item=new GameObject(label);item.transform.SetParent(root,false);
            var renderer=item.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=mesh;renderer.bones=joints;renderer.rootBone=joints[0];renderer.sharedMaterial=material;
            renderer.quality=SkinQuality.Bone2;renderer.updateWhenOffscreen=true;
            renderer.localBounds=new Bounds(Vector3.up*.92f,new Vector3(2,2.8f,2));
            renderer.shadowCastingMode=shadow?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.TwoSided;
            renderer.receiveShadows=true;
            return mesh;
        }
        void Pose(int j,float x,float z=0,float y=0)
        {
            // Mirror rotations around X and Y when converting from the Web view coordinates.
            joints[j].localRotation=Quaternion.AngleAxis(z*Mathf.Rad2Deg,Vector3.forward)
                *Quaternion.AngleAxis(-x*Mathf.Rad2Deg,Vector3.right)
                *Quaternion.AngleAxis(-y*Mathf.Rad2Deg,Vector3.up);
        }
        public void Show(Walker p,float t,float ground,Stride m,bool show,float fieldOfView)
        {
            if(root.gameObject.activeSelf!=show)root.gameObject.SetActive(show);
            if(!show)return;
            float phase=m.phase,pace=m.pace;
            float air=Mathf.Clamp01(m.offset/.37f),bend=m.sink/.032f;
            float sway=Mathf.Sin(phase)*pace,breath=Mathf.Sin(t*1.84f);
            // Only offset the rendered rig. Keep the camera, interactions and collisions aligned.
            float wide=Mathf.Clamp01((fieldOfView-59)/17);
            float down=Mathf.SmoothStep(0,1,(-p.pitch-.53f)/.79f);
            float back=.116f+(.304f+.16f*wide)*down;
            float run=m.run;
            float travel=Mathf.Min(1,pace/(1+.34f*run))*(m.forward+.28f*m.side)*(1-.5f*air);
            root.SetPositionAndRotation(new Vector3(p.x-back*Mathf.Sin(p.yaw),ground+m.offset-.52f*m.sink,
                p.y-back*Mathf.Cos(p.yaw)),Quaternion.Euler(0,p.yaw*Mathf.Rad2Deg,0));
            Pose(0,-.013f*pace-.014f*bend,.008f*sway);
            for(int s=1;s>=-1;s-=2){
                int j=s>0?1:7;
                float walk=s*sway*m.forward,step=Mathf.Clamp01(Mathf.Cos(phase)*s)*pace;
                // Swing opposite the lead foot, with the elbow relaxed at rest.
                float swing=-s*Mathf.Sin(phase)*travel,lead=Mathf.Max(0,swing),drive=run*lead*lead*(1-.55f*down);
                Pose(j,-.15f+.345f*swing+.315f*drive+.009f*breath-.065f*bend-.08f*air,-s*(.064f+.12f*drive-.064f*air));
                Pose(j+1,.125f+.165f*lead+.37f*run*(1-.5f*air)+.68f*drive+.006f*Mathf.Cos(t*1.82f+s),-s*(.037f+.102f*lead+.02f*drive));
                Pose(j+2,-.035f+.03f*lead-.162f*drive,-s*(.04f+.05f*lead),s*(.06f+.65f*drive));
                Pose(j+3,.327f*walk+.17f*step+air*(s>0?.57f:.285f)+.17f*bend,.21f*m.side*pace*Mathf.Sin(phase)*s+.022f*s);
                Pose(j+4,-.39f*step-.064f*pace-air*(s>0?.81f:.56f)-.335f*bend);
                Pose(j+5,-.21f*walk+.15f*step+.093f*pace-.079f*air+.19f*bend);
            }
            Pose(13,.013f*breath+.038f*pace+.074f*air,.015f*sway);
            Pose(14,.068f*pace+.09f*air-.06f*bend,.034f*sway,.035f*sway);
            Pose(15,-Mathf.Clamp(-p.pitch*.155f,-.14f,.19f));
            Pose(16,-.05f*pace+.044f*Mathf.Sin(phase)-.11f*air,.045f*sway+.014f*breath);
            Pose(17,-.05f*pace-.044f*Mathf.Sin(phase)-.11f*air,.045f*sway-.014f*breath);
        }
        public void Dispose(){
            if(root)Object.Destroy(root.gameObject);
            if(body)Object.Destroy(body);
            if(head)Object.Destroy(head);
            if(material)Object.Destroy(material);
        }
    }
}
