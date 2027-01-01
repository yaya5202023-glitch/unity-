using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        Material floorFinish,wallFinish,woodFinish,fixtures,interior,pageInk;
        Light lampBeam,muzzleGlow,gunKey,gunEdge;
        static readonly Color TubeColor=new Color(.794f,.895f,1f);
        float localLight,windowSide;

        Material Ink(string name,float gloss,float emissive=0){
            var m=Keep(new Material(paintShader){name=name});
            m.SetFloat("_Light",emissive);
            m.SetFloat("_Gloss",gloss);
            return m;
        }
        Light Source(Transform parent,string title,LightType type,Vector3 at,Color tint,float intensity,float range,int mask){
            var node=Child(title,parent,at);
            var l=node.gameObject.AddComponent<Light>();
            l.type=type;l.range=range;l.color=tint;l.intensity=intensity;
            l.cullingMask=mask;
            l.renderMode=LightRenderMode.ForcePixel;
            l.shadows=LightShadows.None;
            return l;
        }
        void SetupNight(){
            roomShader=Shader.Find("Room307/Daylit surface");
            if(roomShader&&!roomShader.isSupported)roomShader=null;
            paintShader=Resources.Load<Shader>("AfterClass/Printed");
            if(QualitySettings.antiAliasing<2)QualitySettings.antiAliasing=2;
            QualitySettings.pixelLightCount=Mathf.Max(5,QualitySettings.pixelLightCount);
            Shader.SetGlobalFloat("_RoomLights",0);
            floorFinish=Surface("旧水磨石 / 低光","Floor",V(.84f,.97f,1.12f),.03f,.39f,.62f);
            wallFinish=Surface("粉刷墙面 / 返潮","Wall",V(1.12f,1.18f,1.21f),.01f,.82f,.36f);
            woodFinish=Surface("旧课桌 / 木纹","Stock",V(.98f,.95f,.89f),0,.47f,0);
            RainMaterials();
            interior=Keep(new Material(Resources.Load<Shader>("Exam/Enamel")){name="考场 / 烤漆、试卷与粉笔"});
            pageInk=Ink("试卷 / 纸面",.17f,-.044f);
            fixtures=Ink("灯管 / 起辉",.25f,2.1f);
            lampBeam=Source(cam.transform,"手电",LightType.Spot,V(.063f,-.048f,.018f),new Color(.92f,.955f,1),4.3f,16,WorldMask);
            lampBeam.spotAngle=46;lampBeam.innerSpotAngle=20;
            lampBeam.shadows=LightShadows.Soft;lampBeam.shadowStrength=.81f;
            lampBeam.shadowBias=.018f;lampBeam.shadowNormalBias=.22f;
            lampBeam.shadowResolution=LightShadowResolution.Medium;
            muzzleGlow=Source(transform,"枪口 / 瞬态",LightType.Point,default,new Color(1,.54f,.24f),0,4.7f,WorldMask|(1<<30));
            gunKey=Source(sight.transform,"窗光 / 枪身",LightType.Point,V(-.32f,.43f,.24f),TubeColor,1,1.74f,1<<30);
            gunEdge=Source(sight.transform,"枪身 / 边光",LightType.Point,V(.41f,.25f,.85f),new Color(.57f,.78f,1),1,1.37f,1<<30);
        }
        // Separate the combined geometry into seven batches only once per layout.
        // Reuse materials and meshes, except for the single light level per bay.
        Mesh PrepareInterior(Mesh m){
            var verts=m.vertices;var normals=m.normals;var raw=m.colors32;var uv=m.uv;var ix=m.triangles;
            var slots=new List<int>[7];
            for(int j=0;j<slots.Length;j++)slots[j]=new List<int>();
            var channels=new int[verts.Length];
            for(int j=0;j<verts.Length;j++){
                var p=verts[j];var n=normals[j];
                int f=Mathf.RoundToInt(uv[j].x);
                int group=f==7?6:f==1&&p.y<.002f?1:f==3?2:f==2?3:f==4?4:f==6?5:0;
                channels[j]=group;
                float tile=group==1?2.4f:group==2?2f:group==5?1.32f:1.9f;
                uv[j]=(Mathf.Abs(n.y)>.62f?new Vector2(p.x,p.z):Mathf.Abs(n.z)>.62f?new Vector2(p.x,p.y):new Vector2(p.z,p.y))/tile;
                var c=raw[j];
                if(f==8){
                    // Per-face rectangular coordinates for printed answer sheets.
                    int corner=j%4;
                    uv[j]=new Vector2(corner>=2?1:0,corner==1||corner==2?1:0);
                    raw[j]=new Color32(203,201,186,0);
                }else if(group==4)raw[j]=new Color32(168,218,255,255);
                else if(group==0||group==3){
                    float v=group==3?.59f:.92f;
                    raw[j]=new Color32((byte)(v*c.r*c.r/255f),(byte)(v*c.g*c.g/255f),(byte)(v*c.b*c.b/255f),(byte)(group==3?128:255));
                }else raw[j]=new Color32(255,255,255,255);
            }
            for(int j=0;j<ix.Length;j+=3){
                var dest=slots[channels[ix[j]]];
                dest.Add(ix[j]);dest.Add(ix[j+1]);dest.Add(ix[j+2]);
            }
            m.uv=uv;m.colors32=raw;m.subMeshCount=slots.Length;
            for(int j=0;j<slots.Length;j++)m.SetTriangles(slots[j],j,false);
            m.RecalculateBounds();m.RecalculateTangents();
            return m;
        }
        void FitLights(Bay b){
            b.window=Source(b.root,"雨幕 / 漫射与闪电",LightType.Spot,default,new Color(.52f,.72f,1),0,7.35f,WorldMask);
            b.window.spotAngle=131;b.window.innerSpotAngle=82;
            b.backup=Source(b.root,"走廊 / 应急灯",LightType.Spot,V(0,3.175f,6),new Color(.72f,.82f,.94f),1.23f,5.6f,WorldMask);
            b.backup.transform.localRotation=Quaternion.Euler(90,0,0);b.backup.spotAngle=91;b.backup.innerSpotAngle=51;
            b.boardLamp=Source(b.root,"黑板灯 / 夹页",LightType.Spot,default,new Color(.98f,.934f,.841f),0,4.81f,WorldMask);
            b.boardLamp.spotAngle=128;b.boardLamp.innerSpotAngle=70;
            b.lightBlock=new MaterialPropertyBlock();
            b.lastLevel=-1;
            b.spots=new Light[3];
            for(int i=0;i<3;i++){
                var l=Source(b.root,"日光灯 / "+(i+1),LightType.Spot,V(0,3.32f,2+4*i),TubeColor,0,6.9f,WorldMask);
                l.transform.localRotation=Quaternion.Euler(90,0,0);
                l.spotAngle=117;l.innerSpotAngle=77;
                l.shadowStrength=.71f;l.shadowBias=.022f;l.shadowNormalBias=.24f;
                l.shadowResolution=LightShadowResolution.Medium;
                b.spots[i]=l;
            }
        }
        void FitShell(Bay b,Transform scene){
            var r=scene.GetComponent<MeshRenderer>();
            r.sharedMaterials=new[]{interior,floorFinish,wallFinish,interior,fixtures,woodFinish,rainGlass};
            r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
        }
        // The same bay boundaries drive the glass mesh and its projected light.
        static Vector4 Pane(int side,int variant){
            float left=variant==2?3.52f:2.27f,right=variant==3?9.08f:11.62f;
            return new Vector4(side,left,right,7-variant);
        }
        void BindShell(Bay b){
            b.activeShell=b.shells[b.kind].GetComponent<MeshRenderer>();
            b.lightBlock.SetVector("_Pane",Pane(b.side,b.kind/2));
            // Recycled shells may have the same layout but a different room number.
            b.circuit=new ExamRules.Circuit(b.id,data.seed);
            b.lightBand=-1;b.lastLevel=-1;b.lastStorm=-1;
        }
        // Every shell still receives its emissive material level. Native Light properties
        // only need writes on a band transition, a brownout or a lightning pulse.
        static void UpdateRoomLights(Bay b,long distance,float level,float storm){
            int band=distance>2?3:(int)distance;
            bool moved=b.lightBand!=band;
            bool changed=!Mathf.Approximately(b.lastLevel,level);
            bool stormChanged=band<=1&&!Mathf.Approximately(b.lastStorm,storm);
            if(!moved&&!changed&&!stormChanged)return;
            bool near=band<=1,backup=near&&(b.kind/2)%2==0;
            if(moved){
                b.lightBand=band;
                b.boardLamp.enabled=near;
                b.backup.enabled=backup;
                b.window.enabled=near;
                for(int i=0;i<3;i++){
                    var tube=b.spots[i];
                    tube.enabled=band<=2;
                    tube.shadows=band==0&&i!=1?LightShadows.Soft:LightShadows.None;
                }
            }
            if(near&&(moved||stormChanged)){
                b.lastStorm=storm;
                b.window.intensity=1.24f+storm*3.7f;
            }
            if(changed){
                b.lastLevel=level;
                b.lightBlock.SetFloat("_Circuit",level);
                b.lightBlock.SetFloat("_Light",-.052f+level*1.78f);
                b.activeShell.SetPropertyBlock(b.lightBlock);
            }
            if(band>2||(!moved&&!changed))return;
            if(near)b.boardLamp.intensity=1.64f*level;
            if(backup)b.backup.intensity=1.64f*level;
            for(int i=0;i<3;i++)b.spots[i].intensity=(i==1?3.82f:i==0?4.12f:3.22f)*level;
        }
        void UpdateNight(){
            float storm=Weather();
            var room=Find(here);
            float k=room.circuit.Level(t,data.steady);
            float side=Position.x*room.side;
            float byDoor=Ease((side-1.74f)/2.32f)*k;
            float along=1-Ease((Mathf.Abs(localZ-6.6f)-2.9f)/2.44f);
            float byGlass=Ease((2.74f-side)/5.17f)*along;
            float overhead=room.kind/2%2==0?Ease(1-Mathf.Abs(localZ-6)/3.62f)*k:0;
            localLight=Mathf.Clamp01(byDoor+.66f*byGlass+.5f*overhead);
            lampBeam.enabled=torch;
            muzzleGlow.enabled=flash>.075f&&data.armed;
            muzzleGlow.transform.position=cam.transform.position+cam.transform.forward*.64f;
            muzzleGlow.intensity=2.52f*flash;
            gunKey.intensity=.92f+localLight*1.86f+storm*1.12f+(torch?.35f:0);
            gunEdge.intensity=.93f+localLight*1.53f+storm*1.64f;
            int previousSide=here==0?room.side:Find(here-1).side;
            float across=ExamRules.WindowSide(previousSide,room.side,Find(here+1).side,localZ,Span);
            windowSide=Mathf.Lerp(across,room.side,Ease((Mathf.Abs(Position.x)-2.74f)/1.2f));
            float paneSide=-windowSide*cam.transform.right.x;
            gunKey.transform.localPosition=V(.33f*paneSide,.27f,.27f);
            gunEdge.transform.localPosition=V(-.38f*paneSide,.13f,.66f);
            Shader.SetGlobalFloat("_ExamStorm",storm);
            foreach(var b in bays){
                if(b.id<0)continue;
                float level=b==room?k:b.circuit.Level(t,data.steady);
                UpdateRoomLights(b,System.Math.Abs(here-b.id),level,storm);
            }
        }
    }
}
