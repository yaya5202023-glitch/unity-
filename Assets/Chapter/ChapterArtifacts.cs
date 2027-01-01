using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Weijing.AfterClass
{
    // World and inspection view share geometry, materials and the same set of print proofs.
    internal static class ChapterArtifacts
    {
        public static Texture2D Load(string key, bool mip=true)
        {
            var source=Resources.Load<TextAsset>("AfterClass/Folios/"+key);
            if(!source) throw new InvalidOperationException("Missing print "+key);
            var tex=new Texture2D(2,2,TextureFormat.RGB24,mip,false){
                name=key,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,
                anisoLevel=mip?4:1,mipMapBias=-.35f
            };
            bool ok=tex.LoadImage(source.bytes,true);
            Resources.UnloadAsset(source);
            if(!ok){Object.Destroy(tex);throw new InvalidOperationException("Damaged print "+key);}
            return tex;
        }
        public static bool Solid(string id){
            switch(id){
                case "P01":case "P19":case "P32":case "P02":case "P10":case "P24":case "P42":case "P48":return true;
                default:return false;
            }
        }
        public static bool Macro(string id){return id=="P12"||id=="P18"||id=="P26"||id=="P31";}
        public static int Proof(Zone z,string type){
            if(z.id=="Added wish")return 1;
            if(z.id=="Wet soil")return 2;
            if(z.id=="Still growing")return 64;
            if(string.IsNullOrEmpty(z.focus))return 0;
            switch(type){
                case "$class4":case "$class5":case "$class6":case "$head4":
                case "$spine0":case "$spine1":case "$spine2":case "$spine3":return 0;
            }
            if(z.focus=="P59"&&z.when=="hung")return 62;
            if(z.focus=="P28"&&z.when=="water")return 63;
            if(z.focus=="P35"&&z.when=="water")return 64;
            if(z.focus=="P44"&&z.when=="fan1")return 10;
            if(z.focus=="P52"&&z.when=="fan5")return 12;
            if(z.focus=="P22"&&type=="$memo0")return 17;
            if(z.focus=="P53"){
                if(type=="$poster1")return 19;
                if(type=="$poster3")return 24;
                if(type=="$poster4")return 26;
            }
            if(z.focus=="P39"&&z.when=="sea")return 61;
            return int.TryParse(z.focus.Substring(1),out var id)?id:0;
        }

        // Grid whose winding faces the viewer (local -Z). A closed, crimped wrapper
        // uses mirrored coordinates on its back so the ingredient slip stays legible.
        public static Mesh Patch(string name,int nx,int ny,Func<float,float,Vector3> point){
            int n=(nx+1)*(ny+1);
            var v=new Vector3[n];var uv=new Vector2[n];var c=new Color32[n];
            var ix=new int[nx*ny*6];int k=0;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                int p=j*(nx+1)+i;float x=(float)i/nx,y=(float)j/ny;
                v[p]=point(x,y);uv[p]=new Vector2(x,y);c[p]=new Color32(255,255,255,255);
                if(i==nx||j==ny)continue;
                ix[k++]=p;ix[k++]=p+nx+1;ix[k++]=p+1;
                ix[k++]=p+1;ix[k++]=p+nx+1;ix[k++]=p+nx+2;
            }
            var mesh=new Mesh{name=name,vertices=v,uv=uv,colors32=c,triangles=ix};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        public static Mesh Wrapper(bool back){
            return Patch("牛奶面包",90,52,(u,v)=>{
                float x=(u-.5f)*(back?-2:2),y=v*2-1;
                float end=Mathf.Abs(x);
                float edge=Mathf.Clamp01((end-.825f)/.083f);
                float cross=Mathf.Pow(Mathf.Max(0,1-y*y*y*y),.52f);
                float puff=Mathf.Pow(Mathf.Max(0,1-Mathf.Pow(end/.93f,4)),.56f);
                float crease=.00082f*Mathf.Sin(55*x+17*y)*Mathf.Cos(11*x-15*y)+.0009f*Mathf.Sin(26*y-33*x);
                float z=(.041f*puff*(1-edge*.83f)+.0014f*edge+crease*.68f)*cross;
                float seal=.00135f*Mathf.Sin(82*y)*edge;
                return new Vector3(x*(.154f+seal),y*(.073f+.004f*edge+.002f*Mathf.Cos(x*16)),
                    (back?1:-1)*z+edge*.004f*Mathf.Sin(8*y+x*4));
            });
        }
        // A turned profile with bevelled ends. The chalk's broken end and paired
        // indentations in the pen cap catch the light when the player rotates them.
        public static Mesh Barrel(bool chalk){
            int rings=chalk?39:115;
            return Patch(chalk?"白粉笔":"钢笔",rings,40,(u,v)=>{
                float a=v*Mathf.PI*2,c=Mathf.Cos(a),s=Mathf.Sin(a);
                float t=u*(rings-2f)/(rings-4f)-1f/(rings-4f);
                float x=Mathf.Clamp01(t)-.5f;
                float r=chalk?.0068f+.0007f*x:(x>.069f?.00745f:.00625f);
                if(chalk)r+=.00028f*Mathf.Sin(a*7+2*u)*Mathf.Cos(a*4+9*u);
                else if(x>.23f){
                    float cut=Mathf.Max(0,Mathf.Cos(145*x)) * Mathf.Pow(Mathf.Abs(s),11);
                    r-=.00088f*cut;
                }
                if(t<0||t>1)r*=.73f;
                if(u==0||u==1)r=0;
                float l=x*(chalk?.085f:.139f);
                if(chalk&&x>.46f)l+=.0028f*(s+Mathf.Cos(5*a)*.53f)*r/.007f;
                return new Vector3(l,r*c,r*s);
            });
        }
    }
    public sealed partial class ChapterWorld
    {
        readonly Dictionary<string,Material> closeMats=new Dictionary<string,Material>();
        readonly Dictionary<string,Mesh> closeMeshes=new Dictionary<string,Mesh>();
        Material proof;
        bool rankingsChanged;
        readonly List<Renderer> rankings=new List<Renderer>();
        public Material Cord {get{return Stock("棉线","a57e54",.13f);}}
        // A pair of wooden jaws grips the ridge where the two wings meet.
        // Return the eyelet in model space, so the cord follows every rotation.
        public Vector3 FitPeg(Transform pivot,Vector3 ridge,int layer){
            var peg=Group("木夹",pivot).transform;
            peg.localPosition=ridge;
            var wood=Stock("榉木","ba814c",.15f);
            var brass=Stock("黄铜夹簧","c09153",.55f,.7f);
            var walnut=Stock("木纹","784c2e",.14f);
            foreach(int side in new[]{-1,1}){
                var jaw=Group("夹片",peg).transform;
                jaw.localPosition=new Vector3(side*.00225f,-.0048f,0);
                jaw.localRotation=Quaternion.Euler(0,0,-side*6.5f);
                Detail(jaw,cube,wood,new Vector3(0,.014f,0),new Vector3(.0045f,.028f,.008f));
                Detail(jaw,cube,walnut,new Vector3(side*.00217f,.019f,-.0008f),new Vector3(.00032f,.013f,.00042f));
                Detail(jaw,cube,brass,new Vector3(side*.0023f,.012f,0),new Vector3(.00065f,.00091f,.0087f));
            }
            Detail(peg,sphere,brass,new Vector3(0,.008f,0),new Vector3(.0062f,.0062f,.0107f));
            Detail(peg,cube,brass,new Vector3(0,.016f,0),new Vector3(.009f,.0018f,.0018f));
            Detail(peg,sphere,Cord,new Vector3(0,.017f,0),new Vector3(.0038f,.0046f,.0038f));
            foreach(var t in peg.GetComponentsInChildren<Transform>())t.gameObject.layer=layer;
            foreach(var rend in peg.GetComponentsInChildren<Renderer>()){
                rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;
            }
            return ridge+Vector3.up*.017f;
        }
        Material Stock(string name,string tint="ffffff",float gloss=.23f,float metal=.012f,bool textured=false){
            if(closeMats.TryGetValue(name,out var existing))return existing;
            var m=Keep(new Material(paint.shader){name=name});
            if(textured)m.mainTexture=Keep(ChapterArtifacts.Load(name));
            if(ColorUtility.TryParseHtmlString("#"+tint,out var c))m.SetColor("_Pigment",c);
            m.SetFloat("_Gloss",gloss);m.SetFloat("_Metallic",metal);
            closeMats[name]=m;return m;
        }
        Mesh Part(string name,Func<Mesh> make){
            if(!closeMeshes.TryGetValue(name,out var m))closeMeshes[name]=m=Keep(make());
            return m;
        }
        void Detail(Transform parent,Mesh mesh,Material mat,Vector3 pos,Vector3 scale){
            var g=Group(mat.name,parent);g.transform.localPosition=pos;g.transform.localScale=scale;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
        }
        bool MakeArtifact(Zone zone,Transform parent){
            string id=zone.focus;
            bool returned=zone.id=="Returned ball";
            if(!returned&&(!ChapterArtifacts.Solid(id)||id=="P02"))return false;
            var p=zone.props[0].p;
            var holder=Group("实物",parent).transform;
            holder.localPosition=XYZ(p);
            if(id=="P48"||returned){
                Detail(holder,sphere,Stock("Leather","ffffff",.26f,.01f,true),Vector3.zero,Vector3.one*.251f);
                return true;
            }
            if(id=="P01"||id=="P19"||id=="P32"){
                holder.localRotation=Quaternion.Euler(90,0,0);
                foreach(bool back in new[]{false,true}){
                    string name=back?"BreadBack":"Bread";
                    Detail(holder,Part(name,()=>ChapterArtifacts.Wrapper(back)),Stock(name,"ffffff",.48f,.03f,true),Vector3.zero,Vector3.one);
                }
                return true;
            }
            if(id=="P10"){
                holder.localRotation=Quaternion.Euler(0,19,0);
                Detail(holder,Part("chalk",()=>ChapterArtifacts.Barrel(true)),Stock("白垩","e8e5db",.04f),Vector3.zero,Vector3.one);
                return true;
            }
            holder.localRotation=Quaternion.Euler(0,-119,0);
            Detail(holder,Part("pen",()=>ChapterArtifacts.Barrel(false)),Stock("蓝漆","153971",.63f,.25f),Vector3.zero,Vector3.one);
            var chrome=Stock("笔夹","c3c5be",.86f,.78f);
            var ring=Part("ring",()=>ChapterArtifacts.Patch("镍环",4,36,(x,y)=>{
                float phi=y*2*Mathf.PI;
                float r=(x==0||x==1)?.0063f:.0077f;
                return new Vector3((x-.5f)*.003f,Mathf.Cos(phi)*r,Mathf.Sin(phi)*r);
            }));
            foreach(float d in new[]{.011f,.015f,.065f,-.064f})Detail(holder,ring,chrome,new Vector3(d,0,0),Vector3.one*(d<0?.84f:1));
            Detail(holder,cube,chrome,new Vector3(.041f,.0083f,0),new Vector3(.047f,.0012f,.0038f));
            Detail(holder,sphere,chrome,new Vector3(.0202f,.0075f,0),new Vector3(.0041f,.0036f,.0039f));
            Detail(holder,cube,chrome,new Vector3(.062f,.0071f,0),new Vector3(.003f,.0024f,.0037f));
            return true;
        }
    }
}
