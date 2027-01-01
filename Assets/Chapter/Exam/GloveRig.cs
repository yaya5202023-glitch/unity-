using System;
using System.IO;
using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        // Each glove is one indexed, closed surface, in weapon space. The cuffs
        // and sleeves move with the wrist, including during a pump or a reload.
        readonly Mesh[] gloves = new Mesh[5];
        void LoadGloves(){
            var baked=Resources.Load<TextAsset>("Exam/Gloves");
            if(!baked)throw new InvalidDataException("Missing first-person glove meshes");
            using(var r=new BinaryReader(new MemoryStream(baked.bytes))){
                if(r.ReadUInt32()!=0x31305647)throw new InvalidDataException("Glove version");
                for(int i=0;i<gloves.Length;i++){
                    int count=r.ReadInt32(),indices=r.ReadInt32();
                    if(count<3||count>65535||indices<3||indices>400000||indices%3!=0)
                        throw new InvalidDataException("Glove geometry");
                    var v=new Vector3[count];var n=new Vector3[count];
                    var uv=new Vector2[count];var tint=new Color32[count];var ix=new int[indices];
                    for(int j=0;j<count;j++){
                        v[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        n[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        float k=Mathf.Clamp01(r.ReadSingle());
                        tint[j]=new Color32((byte)(226*k),(byte)(221*k),(byte)(232*k),255);
                        uv[j]=Vector2.right;
                    }
                    for(int j=0;j<indices;j++)ix[j]=r.ReadUInt16();
                    var mesh=gloves[i]=Keep(new Mesh{name="星 · 缎面手套 "+i});
                    mesh.vertices=v;mesh.normals=n;mesh.colors32=tint;mesh.uv=uv;mesh.triangles=ix;
                }
            }
        }
        void Cuff(Transform hand,bool left,Vector3 wrist,Vector3 elbow){
            Sleeve(hand,left,wrist,elbow);
            var axis=(wrist-elbow).normalized;
            var b=build;
            Vector3 At(float d)=>wrist+axis*d;
            b.Tube(At(-.022f),At(.001f),.0335f,.029f,Glove,40,.92f,1);
            b.Tube(At(-.014f),At(-.009f),.033f,.0322f,0x99265b,40,.92f,1);
            b.Tube(At(-.0085f),At(-.0073f),.0319f,.0317f,0xd4b597,40,.92f);
            b.Tube(At(-.0226f),At(-.0206f),.034f,.0339f,0xb9acbd,40,.92f,1);
            Part(hand,"袖口 · 细缎",Bake("缎边"),weaponPaint,default,30);
        }
        void FitGloves(Model m,bool pump,bool imported){
            int id=imported?0:pump?1:2;
            var wrist=V(-.072f,(imported?-.027f:pump?-.073f:-.041f)-.033f,.291f);
            m.arm=Part(m.root,"左手",gloves[id],weaponPaint,default,30);
            Cuff(m.arm,true,wrist,V(-.316f,-.284f,-.073f));
            var right=Part(m.root,"右手",gloves[imported?3:4],weaponPaint,default,30);
            Cuff(right,false,V(.068f,-.117f,imported?-.016f:-.009f),V(.242f,-.282f,-.224f));
        }
    }
}
