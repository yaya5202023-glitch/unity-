using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Weijing.Room307;

namespace Weijing.AfterClass
{
    public sealed partial class ChapterWorld
    {
        // Slot in the layout, model, local millimetres (right, forward), yaw.
        // Editing a classroom only requires moving its own entries.
        readonly struct Spot
        {
            public readonly int index,model;
            public readonly Vector3 offset;
            public readonly Quaternion turn;
            public Spot(int slot,int part,int x,int z,int degrees){
                index=slot;model=part;
                offset=new Vector3(x*.001f,.76016f,z*.001f);
                turn=Quaternion.Euler(0,degrees,0);
            }
        }
        static readonly Spot[][] places={
            new[]{new Spot(30,0,-135,-50,-9), new Spot(31,1,151,155,3), new Spot(32,2,-173,63,-4), new Spot(29,1,-173,63,-4), new Spot(0,0,32,109,-6), new Spot(2,1,137,-71,7), new Spot(13,0,-196,-91,10)},
            new[]{new Spot(52,1,-135,-50,-9), new Spot(0,0,-173,63,-4), new Spot(68,0,-173,63,-4), new Spot(42,1,-135,-50,-9), new Spot(10,0,32,109,-6)},
            new[]{new Spot(22,1,-135,-50,-9), new Spot(54,0,-196,-91,10), new Spot(40,0,-173,63,-4), new Spot(46,1,-178,155,-3), new Spot(32,0,-196,-91,10)},
            new[]{new Spot(20,2,-196,-91,10), new Spot(26,2,-39,-75,14), new Spot(54,0,-173,63,-4), new Spot(0,1,-46,19,-7), new Spot(48,2,137,-71,7), new Spot(58,0,-173,63,-4), new Spot(40,2,-135,-50,-9), new Spot(22,1,-135,-50,-9), new Spot(12,2,137,-71,7)},
            new[]{new Spot(66,2,-46,19,-7), new Spot(56,2,-173,63,-4), new Spot(10,0,192,-56,-12), new Spot(54,1,32,109,-6), new Spot(30,2,192,-56,-12), new Spot(28,0,192,-56,-12), new Spot(34,2,137,-71,7), new Spot(32,1,-196,-91,10), new Spot(46,2,137,-71,7)},
            new[]{new Spot(26,2,-46,19,-7), new Spot(34,2,-173,63,-4), new Spot(38,0,192,-56,-12), new Spot(36,1,175,-165,5), new Spot(40,2,-39,-75,14), new Spot(32,0,192,-56,-12), new Spot(54,2,-196,-91,10), new Spot(10,1,-135,-50,-9), new Spot(70,2,192,-56,-12)},
            new[]{new Spot(10,2,-135,-50,-9), new Spot(58,1,-178,155,-3), new Spot(60,2,32,109,-6)},
            new[]{new Spot(2,2,-196,-91,10), new Spot(42,1,32,109,-6), new Spot(0,2,32,109,-6)},
            new[]{new Spot(28,2,-46,19,-7), new Spot(40,1,-39,-75,14), new Spot(52,2,32,109,-6)},
        };
        readonly Mesh[] propsKit=new Mesh[4];
        Material deskStock;
        const int TexW=224,TexH=280;
        Color32[] occlusion;
        Texture2D seating;
        public int Decorated {get;private set;}

#if UNITY_EDITOR
        internal bool VerifyDeskAssets(){
            return deskStock&&deskStock.shader.isSupported&&deskStock.mainTexture&&places.Length==9
                &&propsKit.All(m=>m&&m.vertexCount>0)
                &&propsKit.Take(3).All(m=>m.bounds.min.y>=-.00016f)
                &&places.All(row=>row.Length>0&&row.Select(s=>s.index).Distinct().Count()==row.Length);
        }
#endif
        void PrepareDesks(RoomMap map){
            string[] names={"九月手记","布笔袋","错题摘记","蓝漆钢笔"};
            var blob=Resources.Load<TextAsset>(Root+"DeskKit");
            var shader=Resources.Load<Shader>(Root+"Stationery");
            var labels=Resources.Load<Texture2D>(Root+"September");
            if(!blob||!shader||!labels)throw new InvalidDataException("Missing first chapter desk assets.");
            using(var s=new BinaryReader(new MemoryStream(blob.bytes,false))){
                if(s.ReadUInt32()!=0x314b5344||s.ReadInt32()!=names.Length)throw new InvalidDataException("DeskKit header");
                for(int i=0;i<names.Length;i++){
                    int count=s.ReadInt32(),indices=s.ReadInt32();
                    if(count<3||count>65535||indices<3||indices>400000||indices%3!=0)throw new InvalidDataException(names[i]);
                    var v=new Vector3[count];var n=new Vector3[count];
                    var uv=new Vector2[count];var color=new Color32[count];
                    var triangles=new int[indices];
                    for(int k=0;k<count;k++){
                        v[k]=new Vector3(s.ReadSingle(),s.ReadSingle(),s.ReadSingle());
                        n[k]=new Vector3(s.ReadSByte(),s.ReadSByte(),s.ReadSByte()).normalized;
                        byte surface=s.ReadByte();
                        uv[k]=new Vector2(s.ReadUInt16()/65535f,s.ReadUInt16()/65535f);
                        color[k]=new Color32(s.ReadByte(),s.ReadByte(),s.ReadByte(),(byte)(surface*51));
                        s.ReadByte();
                    }
                    for(int k=0;k<indices;k++)triangles[k]=s.ReadUInt16();
                    var part=Keep(new Mesh{name=names[i],vertices=v,normals=n,uv=uv,colors32=color,triangles=triangles});
                    part.RecalculateBounds();propsKit[i]=part;
                }
                if(s.BaseStream.Position!=s.BaseStream.Length)throw new InvalidDataException("DeskKit trailing bytes");
            }
            Resources.UnloadAsset(blob);
            deskStock=Keep(new Material(shader){name="九月 · 文具",mainTexture=labels});
            deskStock.SetTexture("_Weave",map.maps.FirstOrDefault(t=>t.name=="Twill")??Texture2D.grayTexture);
            occlusion=new Color32[TexW*TexH*9];
        }
        // Bake once from the transformed desks and chairs. Red is floor contact and
        // green is the soft shadow on the desktop. Never stamp floating furniture.
        void Stamp(int room,Vector3 position,float width,float depth,float weight,bool top=false){
            float cx=(position.x/8.6f+.5f)*TexW,cy=(position.z/11.2f+.5f)*TexH;
            float rx=width*TexW/8.6f,ry=depth*TexH/11.2f;
            int x0=Mathf.Max(1,Mathf.FloorToInt(cx-rx)),x1=Mathf.Min(TexW-2,Mathf.CeilToInt(cx+rx));
            int y0=Mathf.Max(1,Mathf.FloorToInt(cy-ry)),y1=Mathf.Min(TexH-2,Mathf.CeilToInt(cy+ry));
            for(int y=y0;y<=y1;y++){
                float dz=(y+.5f-cy)/ry;
                int row=(room/3*TexH+y)*3*TexW+room%3*TexW;
                for(int x=x0;x<=x1;x++){
                    float dx=(x+.5f-cx)/rx;
                    float u=Mathf.Max(0,1-dx*dx-dz*dz);
                    if(u<=0)continue;
                    int k=row+x;
                    byte f=(byte)(255*weight*u*u);
                    if(top)occlusion[k].g=(byte)Mathf.Max((int)occlusion[k].g,f);
                    else occlusion[k].r=(byte)Mathf.Min(182,occlusion[k].r+f);
                }
            }
        }
        void AddDesk(string layout,int index,string node,Matrix4x4 frame,Dictionary<Material,List<CombineInstance>> batch){
            int room=layout=="desks"||layout=="rearPair"?0:
                layout.Length==7&&layout.StartsWith("Layout",StringComparison.Ordinal)?layout[6]-'1':-1;
            if(room<0||room>=places.Length)return;
            bool desk=node.StartsWith("Desk_",StringComparison.Ordinal);
            if(!desk&&!node.StartsWith("Chair_",StringComparison.Ordinal))return;
            Vector3 center=frame.MultiplyPoint3x4(Vector3.zero);
            if(Mathf.Abs(center.y)>.035f)return;
            Stamp(room,center,desk?.59f:.39f,desk?.45f:.38f,desk?.32f:.25f);
            for(int i=0;i<4;i++){
                float x=(i%2==0?1:-1)*(desk?.286f:.174f);
                float z=(i<2?1:-1)*(desk?.191f:.189f);
                Stamp(room,frame.MultiplyPoint3x4(new Vector3(x,0,z)),.098f,.094f,.45f);
            }
            if(!desk||layout=="rearPair")return;
            foreach(var spot in places[room]){
                if(spot.index!=index)continue;
                if(!batch.TryGetValue(deskStock,out var entries)){
                    entries=new List<CombineInstance>();batch.Add(deskStock,entries);
                }
                var matrix=frame*Matrix4x4.TRS(spot.offset,spot.turn,Vector3.one);
                var model=propsKit[spot.model];
                entries.Add(new CombineInstance{mesh=model,transform=matrix});
                Vector3 p=matrix.MultiplyPoint3x4(model.bounds.center);
                Stamp(room,p,model.bounds.extents.x+.061f,model.bounds.extents.z+.066f,.41f,true);
                Decorated++;
            }
        }
        void FinishDesks(){
            seating=Keep(new Texture2D(TexW*3,TexH*3,TextureFormat.RGBA32,false,true){
                name="九间教室 · 接触阴影",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            });
            seating.SetPixels32(occlusion);seating.Apply(false,true);
            occlusion=null;
            Shader.SetGlobalTexture("_SchoolSeats",seating);
            Shader.SetGlobalFloat("_SchoolSeatsReady",1);
        }
        void ReleaseDesks(){
            if(seating&&Shader.GetGlobalTexture("_SchoolSeats")==seating){
                Shader.SetGlobalFloat("_SchoolSeatsReady",0);
                Shader.SetGlobalTexture("_SchoolSeats",Texture2D.blackTexture);
            }
        }
    }
}
