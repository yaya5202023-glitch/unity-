using System;
using System.IO;
using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        // This data is also copied by Unity on a new build. Loading it directly
        // avoids platform-specific FBX import settings in existing projects.
        static string ArtPath(string file) => Path.Combine(Application.streamingAssetsPath,"AfterClass071",file);
        Shader paintShader,roomShader;
        Material iron,walnut;
        Mesh rifleBody,rifleTrim,rifleMag;
        bool detailedRifle;
        Texture2D ReadMap(string file,bool linear=false){
            string path=ArtPath(file+".jpg");
            if(!File.Exists(path))return null;
            var tex=Keep(new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name=file});
            if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(path),true))return null;
            tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=8;
            return tex;
        }
        Material Surface(string name,string maps,Vector3 tint,float metal,float rough,float bump){
            var mat=Keep(new Material(roomShader?roomShader:paintShader){name=name});
            var main=ReadMap(maps=="Stock"?"Stock":maps+"Color");
            if(main)mat.mainTexture=main;
            if(roomShader){
                mat.SetVector("_Tint",new Vector4(tint.x,tint.y,tint.z,1));
                mat.SetFloat("_Rough",rough);mat.SetFloat("_Metal",metal);
                mat.SetFloat("_Contact",0);mat.SetFloat("_Tile",0);
                if(maps!="Stock"){
                    var normal=ReadMap(maps+"Normal",true);
                    var orm=ReadMap(maps+"ARM",true);
                    if(normal){mat.SetTexture("_NormalTex",normal);mat.SetFloat("_Bump",bump);}
                    // The metal source is oxidised. Its metal channel alone would
                    // make the parts matte. Blend the sample with the steel base.
                    if(orm){mat.SetTexture("_ORM",orm);mat.SetFloat("_HasORM",maps=="Steel"?.18f:.65f);}
                }
            }else{
                mat.SetColor("_Pigment",new Color(tint.x,tint.y,tint.z,1));
                mat.SetFloat("_Gloss",1-rough);mat.SetFloat("_Metallic",metal);
            }
            return mat;
        }
        Mesh ReadRiflePart(BinaryReader r,string label){
            int count=r.ReadInt32();
            if(count<=0||count>60000||count%3!=0)throw new InvalidDataException(label);
            var vertices=new Vector3[count];var normals=new Vector3[count];
            var uv=new Vector2[count];var ix=new int[count];var colors=new Color32[count];
            for(int j=0;j<count;j++){
                vertices[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                normals[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
                ix[j]=j;colors[j]=new Color32(255,255,255,255);
            }
            var mesh=Keep(new Mesh{name=label});
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.colors32=colors;
            mesh.triangles=ix;mesh.RecalculateTangents();
            return mesh;
        }
        void LoadRifle(){
            string file=ArtPath("K28.acmesh");
            try{
                using(var r=new BinaryReader(File.OpenRead(file))){
                    if(r.ReadUInt32()!=0x38324341u)throw new InvalidDataException("K28 header");
                    rifleBody=ReadRiflePart(r,"留白 · 机匣");
                    rifleTrim=ReadRiflePart(r,"留白 · 木制护具");
                    rifleMag=ReadRiflePart(r,"留白 · 弧形弹匣");
                }
                iron=Surface("发蓝钢 / 旧漆","Steel",V(1.03f,2.15f,3.28f),.74f,.34f,.38f);
                walnut=Surface("深色胡桃木","Stock",V(.38f,.31f,.25f),.01f,.49f,0);
                detailedRifle=true;
            }catch(Exception e){
                Debug.LogWarning("K28 / "+e.Message+" / using reserve model");
            }
        }
        void MountRifle(Model m){
            m.length=.696f;m.optic=.092f;
            m.stock=Part(m.root,"留白 · 钢",rifleBody,iron,default,30);
            Part(m.stock,"木托",rifleTrim,walnut,default,30);
            m.mag=Part(m.root,"可拆弹匣",rifleMag,iron,default,30);
            var b=build;
            // Hollow tube and low-rise mount. Everything stays below the inner
            // lower tangent, including the original front sight (y = .0571).
            b.Block(0,.042f,.164f,.043f,.012f,.181f,.003f,Dark);
            for(int j=0;j<16;j++)b.Block(0,.050f,.085f+.0105f*j,.052f,.007f,.0067f,.002f,Gun);
            b.Block(0,.057f,.162f,.056f,.013f,.084f,.003f,Gun);
            b.Ring(0,m.optic,.163f,.035f,.029f,.064f,Dark,48);
            b.Ring(0,m.optic,.131f,.0366f,.028f,.009f,Gun,48);
            b.Ring(0,m.optic,.126f,.0341f,.0329f,.002f,0xb68a56,48);
            b.Ring(0,m.optic,.124f,.0308f,.0289f,.003f,Grip,48);
            b.Ring(0,m.optic,.197f,.0356f,.030f,.009f,Edge,48);
            for(int side=-1;side<=1;side+=2){
                b.Tube(V(side*.032f,.09f,.163f),V(side*.043f,.09f,.163f),.012f,.012f,Grip,22);
                b.Tube(V(side*.043f,.09f,.163f),V(side*.044f,.09f,.163f),.008f,.008f,Edge,22);
                b.Box(side*.044f,.09f,.163f,.0013f,.002f,.013f,Dark);
                b.Box(side*.026f,.01f,.131f,.002f,.012f,.077f,Grip);
                for(int i=0;i<7;i++){
                    float z=i<3?.052f+i*.018f:.201f+(i-3)*.014f;
                    b.Tube(V(side*.024f,-.013f,z),V(side*.0284f,-.013f,z),.0038f,.00335f,Edge,12);
                    b.Tube(V(side*.0284f,-.013f,z),V(side*.0287f,-.013f,z),.0015f,.0015f,Dark,6);
                }
            }
            for(int i=0;i<18;i++){
                float a=i*.349066f;
                b.Box(.0364f*Mathf.Cos(a),m.optic+.0364f*Mathf.Sin(a),.134f,.0018f,.0024f,.009f,Grip,0,0,0,i*20);
            }
            b.Tube(V(0,.124f,.158f),V(0,.131f,.158f),.011f,.010f,Grip,24);
            b.Box(0,.128f,.147f,.003f,.002f,.001f,WhiteGold);
            b.Rail(V(-.025f,.006f,.237f),V(-.039f,.009f,.233f),.003f,.003f,Edge);
            b.Ring(-.040f,.007f,.233f,.006f,.004f,.002f,Gold,16);
            Part(m.root,"反射瞄具与挂环",Bake("留白 · 光学组件"),weaponPaint,default,30);
            b.Block(.027f,.009f,.188f,.004f,.015f,.069f,.0015f,Edge);
            b.Tube(V(.025f,.008f,.171f),V(.05f,.008f,.171f),.004f,.005f,Gun,14);
            b.Block(.051f,.008f,.17f,.011f,.012f,.021f,.002f,Grip);
            m.bolt=Part(m.root,"复进",Bake("机柄"),weaponPaint,default,30);
        }
    }
}
