using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Weijing.AfterClass
{
    // One combined mesh per static bay. UV.x marks floor, ceiling, wall, light or decal.
    internal sealed class ExamMesh
    {
        readonly List<Vector3> v=new List<Vector3>(8192),n=new List<Vector3>(8192);
        readonly List<Color32> col=new List<Color32>(8192);
        readonly List<Vector2> uv=new List<Vector2>(8192);
        readonly List<int> ix=new List<int>(12288);
        public Vector3 origin;
        public Quaternion basis=Quaternion.identity;
        public void At(Vector3 point,Quaternion q){origin=point;basis=q;}
        public void Reset(){origin=Vector3.zero;basis=Quaternion.identity;}
        public static Color32 Paint(int h)=>new Color32((byte)(h>>16),(byte)(h>>8),(byte)h,255);
        void Point(Vector3 p,Vector3 normal,Color32 tint,float flag,float blend){
            v.Add(p);n.Add(normal);col.Add(tint);uv.Add(new Vector2(flag,blend));
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 norm,Color32 tint,float flag,float blend=0){
            int i=v.Count;
            Point(a,norm,tint,flag,blend);Point(b,norm,tint,flag,blend);
            Point(c,norm,tint,flag,blend);Point(d,norm,tint,flag,blend);
            ix.Add(i);ix.Add(i+1);ix.Add(i+2);ix.Add(i);ix.Add(i+2);ix.Add(i+3);
        }
        public void Fold(Vector3 a,Vector3 b,Vector3 c,int front,int rear){
            var norm=Vector3.Cross(b-a,c-a).normalized;
            Face(a,b,c,a,norm,Paint(front),1);
            Face(c,b,a,c,-norm,Paint(rear),1);
        }
        public void Box(float x,float y,float z,float w,float h,float d,int shade,float flag=0,float rx=0,float ry=0,float rz=0){
            Vector3 p=origin+basis*new Vector3(x,y,z);
            var r=basis;
            if(rx!=0||ry!=0||rz!=0)r*=Quaternion.Euler(rx,ry,rz);
            var X=r*Vector3.right;var Y=r*Vector3.up;var Z=r*Vector3.forward;
            var a=X*(w*.5f);var b=Y*(h*.5f);var c=Z*(d*.5f);
            var k=Paint(shade);
            Face(p-a-b-c,p-a+b-c,p+a+b-c,p+a-b-c,-Z,k,flag);
            Face(p+a-b+c,p+a+b+c,p-a+b+c,p-a-b+c,Z,k,flag);
            Face(p-a+b-c,p-a+b+c,p+a+b+c,p+a+b-c,Y,k,flag);
            Face(p-a-b+c,p-a-b-c,p+a-b-c,p+a-b+c,-Y,k,flag);
            Face(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c,X,k,flag);
            Face(p-a-b+c,p-a+b+c,p-a+b-c,p-a-b-c,-X,k,flag);
        }
        public void Rail(Vector3 a,Vector3 b,float width,float height,int k,float flag=0,float roll=0){
            Vector3 p=(a+b)*.5f,e=(Quaternion.LookRotation(b-a,Mathf.Abs(Vector3.Dot((b-a).normalized,Vector3.up))>.999f?Vector3.forward:Vector3.up)*Quaternion.Euler(0,0,roll)).eulerAngles;
            Box(p.x,p.y,p.z,width,height,(b-a).magnitude,k,flag,e.x,e.y,e.z);
        }
        // Extrude a polygon in an arbitrary local frame. Used for bevels, rings and tapered sleeves.
        public void Tube(Vector3 a,Vector3 b,float r,float end,int k,int sides=16,float ratio=1,float flag=0,bool cap=true,float turn=0){
            Vector3 axis=(b-a).normalized;
            var rot=basis*Quaternion.LookRotation(axis,Mathf.Abs(axis.y)>.999f?Vector3.forward:Vector3.up);
            var A=origin+basis*a;var B=origin+basis*b;var N=rot*Vector3.forward;
            var tint=Paint(k);
            Vector3 prev=rot*new Vector3(Mathf.Cos(turn),ratio*Mathf.Sin(turn),0);
            for(int j=1;j<=sides;j++){
                float t=turn+Mathf.PI*2*j/sides;
                Vector3 next=rot*new Vector3(Mathf.Cos(t),ratio*Mathf.Sin(t),0);
                var a0=A+prev*r;var a1=A+next*r;var b0=B+prev*end;var b1=B+next*end;
                Face(a0,a1,b1,b0,Vector3.Cross(a1-a0,b0-a0).normalized,tint,flag);
                if(cap){Face(A,a1,a0,A,-N,tint,flag);Face(B,b0,b1,B,N,tint,flag);}
                prev=next;
            }
        }
        public void Ring(float x,float y,float z,float r,float inner,float d,int k,int count=32,float flag=0){
            Vector3 C=origin+basis*new Vector3(x,y,z),Z=basis*Vector3.forward;
            Vector3 A=C-Z*(.5f*d),B=C+Z*(.5f*d),p=basis*Vector3.right;
            var tint=Paint(k);
            for(int i=1;i<=count;i++){
                float a=2*Mathf.PI*i/count;var q=basis*new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                Face(A+p*r,A+q*r,B+q*r,B+p*r,(p+q).normalized,tint,flag);
                Face(A+q*inner,A+p*inner,B+p*inner,B+q*inner,-(p+q).normalized,tint,flag);
                Face(A+q*r,A+p*r,A+p*inner,A+q*inner,-Z,tint,flag);
                Face(B+p*r,B+q*r,B+q*inner,B+p*inner,Z,tint,flag);
                p=q;
            }
        }
        // Chamfered rectangular cross-section along +Z.
        public void Block(float x,float y,float z,float w,float h,float d,float bevel,int k,float flag=0){
            var m=origin+basis*new Vector3(x,y,z);
            var X=basis*Vector3.right;var Y=basis*Vector3.up;var Z=basis*Vector3.forward;
            Vector3 a=X*(w*.5f);var b=Y*(h*.5f);var c=Z*(d*.5f);
            var u=X*bevel;var t=Y*bevel;
            var ring=new[]{a+b-t,a-u+b,-a+u+b,-a+b-t,-a-b+t,-a+u-b,a-u-b,a-b+t};
            var tint=Paint(k);
            for(int i=0;i<8;i++){
                var p=ring[i];var q=ring[(i+1)%8];
                Face(m+p-c,m+q-c,m+q+c,m+p+c,Vector3.Cross(q-p,Z).normalized,tint,flag);
                Face(m-c,m+q-c,m+p-c,m-c,-Z,tint,flag);
                Face(m+c,m+p+c,m+q+c,m+c,Z,tint,flag);
            }
        }
        public Mesh Flush(string title,Mesh mesh=null){
            if(!mesh)mesh=new Mesh{name=title};else mesh.Clear();
            mesh.indexFormat=v.Count>65530?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetColors(col);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0,true);
            v.Clear();n.Clear();col.Clear();uv.Clear();ix.Clear();Reset();
            return mesh;
        }
    }
}