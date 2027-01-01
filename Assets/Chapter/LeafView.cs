using UnityEngine;
using UnityEngine.Rendering;

namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        Material leafInk;
        Vector3 anchor;
        LineRenderer thread;
        Mesh sheet;
        Texture2D face,verso;
        string faceId;
        bool board,macro;
        float leafAspect,turnAim,zoomAim,pageMotion;
        Vector2 pan;
        bool Turnable {get{return reading.id=="P13"||reading.id=="P30"||reading.id=="P57";}}
        bool Bound {get{return reading.flag=="diary"||reading.flag=="dates";}}
        bool ShowingReverse {get{return Mathf.Cos(bearing*Mathf.Deg2Rad)<0;}}
        bool Hanging {get{return reading.id=="P50"&&sim.flags.Contains("hung");}}
        string PrintId(){
            switch(reading.id){
                case "P03":case "P38":return reading.id;
                case "P22":return sim.flags.Contains("lift")?"P22b":sim.flags.Contains("sea")?"P22s":"P22";
                case "P28":case "P35":return reading.id+(sim.flags.Contains("water")?"b":"");
                case "P39":return sim.flags.Contains("sea")?"P39s":"P39";
                case "P59":return sim.flags.Contains("hung")?"P59s":"P59";
                default:return reading.id+(sim.flags.Contains(reading.flag)?"b":"");
            }
        }
        void Unbind(){
            ReleasePair();thread=null;
            if(sheet)Destroy(sheet);if(leafInk)Destroy(leafInk);
            if(face)Destroy(face);if(verso&&verso!=face)Destroy(verso);
            face=verso=null;faceId=null;sheet=null;leafInk=null;
            if(pivot){pivot.gameObject.SetActive(false);Destroy(pivot.gameObject);pivot=null;}
        }
        void StudyTexture(){
            int pixels=Screen.height<=560?1024:Screen.height<=850?1536:2048;
            if(objectImage&&objectImage.width==pixels)return;
            if(objectImage){
                studyEye.targetTexture=null;
                objectImage.Release();Destroy(objectImage);
            }
            objectImage=new RenderTexture(pixels,pixels,24,RenderTextureFormat.ARGB32);
            objectImage.useMipMap=true;
            objectImage.autoGenerateMips=true;
            objectImage.mipMapBias=-.27f;
            objectImage.filterMode=FilterMode.Trilinear;
            studyEye.targetTexture=objectImage;studyEye.aspect=1;
        }
        void PrepareLeaf(){
            faceId=PrintId();
            face=ChapterArtifacts.Load(faceId);
            leafAspect=(float)face.width/face.height;
            if(macro)return;
            board=reading.id=="P07"||reading.id=="P44"||reading.id=="P52"||reading.id=="P17"||reading.id=="P04";
            verso=board?face:ChapterArtifacts.Load(Turnable||Bound?reading.id+"b":"Verso");
            if(Bound)bearing=turnAim=sim.flags.Contains(reading.flag)?180:0;
            leafInk=new Material(Resources.Load<Shader>(Assets+"Folio")){mainTexture=face};
            leafInk.SetTexture("_Other",verso);leafInk.SetFloat("_Board",board?1:0);
            leafInk.SetFloat("_Weather",(reading.f-1)*.43f);
            if(reading.id=="P13"||reading.id=="P40")leafInk.SetFloat("_Satin",1);
            float width=1.72f*Mathf.Min(1,leafAspect),height=1.72f/Mathf.Max(1,leafAspect);
            bool bound=Bound||reading.pose=="book";
            sheet=ChapterArtifacts.Patch("纸面",40,38,(x,y)=>{
                float dx=x-.5f,dy=y-.5f;
                float corner=Mathf.Max(.17f-x-y,0);
                float curl=.071f*dx*dx+.012f*Mathf.Sin(5*y+x*3)+.013f*dx*dy+.008f*Mathf.Abs(y-.48f);
                if(bound)curl+=.026f*Mathf.Exp(-x*16);
                return new Vector3(width*dx,height*dy,board?0:curl-corner*corner*.96f);
            });
            pivot=new GameObject("细看 · "+reading.id).transform;
            pivot.SetParent(transform,false);pivot.position=Vector3.down*80;
            pivot.gameObject.layer=StudyLayer;
            pivot.gameObject.AddComponent<MeshFilter>().sharedMesh=sheet;
            var mr=pivot.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=leafInk;
            mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            original=lifted=Quaternion.identity;
        }
        void OpenDetail(){
            Unbind();board=macro=false;
            pan=Vector2.zero;turning=false;
            zoomAim=magnification=1;tilt=bearing=turnAim=0;
            bool crane=Hanging;
            macro=ChapterArtifacts.Macro(reading.id);
            if(!macro)StudyTexture();
            origin=eyes.WorldToViewportPoint(new Vector3(reading.x,reading.z,reading.y));
            origin.x=Mathf.Clamp01(origin.x);origin.y=Mathf.Clamp01(origin.y);initialPixels=.126f;
            if(ChapterArtifacts.Solid(reading.id)||crane){
                Note model=crane?System.Array.Find(data.notes,n=>n.id=="P02"):reading;
                LiftModel(model);
                if(crane){
                    thread=new GameObject("细线").AddComponent<LineRenderer>();
                    thread.gameObject.layer=StudyLayer;thread.transform.SetParent(pivot,false);
                    anchor=stage.FitPeg(pivot,anchor,StudyLayer);
                    thread.useWorldSpace=true;thread.positionCount=2;
                    thread.generateLightingData=true;thread.shadowCastingMode=ShadowCastingMode.Off;
                    thread.receiveShadows=false;thread.widthMultiplier=.004f;
                    thread.sharedMaterial=stage.Cord;
                    thread.SetPosition(0,pivot.TransformPoint(anchor));thread.SetPosition(1,pivot.position+Vector3.up*1.16f);
                    origin=new Vector3(.5f,.5f,1);
                }
            }else{
                PrepareLeaf();
                if(!fromBook&&!macro&&reading.portable&&stage.PrintPose(reading,out var center,out var facing,out var span)){
                    var v=eyes.WorldToViewportPoint(center);
                    if(v.z>.05f){
                        origin=v;
                        original=Quaternion.Inverse(eyes.transform.rotation)*facing;
                        initialPixels=Mathf.Clamp(span/(2*v.z*Mathf.Tan(eyes.fieldOfView*Mathf.Deg2Rad*.5f)),.025f,.86f);
                    }
                }
            }
            if(fromBook){origin=new Vector3(.5f,.21f,1);initialPixels=.06f;}
        }
        void FlipPaper(){
            turnAim=180*Mathf.Round((turnAim+180)/180);
            tilt=0;zoomAim=1;pan=Vector2.zero;
            Fx("Rustle",.29f,1.04f);
        }
        void PageChanged(){
            if(Bound){
                turnAim=sim.flags.Contains(reading.flag)?180:0;
                tilt=0;zoomAim=1;pan=Vector2.zero;
            }else if(!ChapterArtifacts.Solid(reading.id)&&!macro&&(Hanging||PrintId()!=faceId)){
                OpenDetail();pageMotion=.43f;
            }
        }
        void HandleItem(float dt){
            var point=Input.mousePosition;
            float h=Mathf.Max(1,Screen.height),w=Mathf.Max(1,Screen.width);
            if(!macro&&Input.GetMouseButtonDown(0)&&point.y>h*.129f){turning=true;lastPoint=point;}
            if(!Input.GetMouseButton(0))turning=false;
            if(turning){
                float dx=(point.x-lastPoint.x)/h,dy=(point.y-lastPoint.y)/h;
                if(magnification>1.14f&&face){
                    pan+=new Vector2(dx,-dy);
                }else{
                    turnAim-=dx*215;
                    if(board)turnAim=Mathf.Clamp(turnAim,-26,26);
                    if(Bound)turnAim=Mathf.Clamp(turnAim,sim.flags.Contains(reading.flag)?118:-62,sim.flags.Contains(reading.flag)?242:62);
                    float stop=thread?21:face?36:107;
                    tilt=Mathf.Clamp(tilt+dy*180,-stop,stop);
                }
                lastPoint=point;
            }
            if(!turning&&(face||thread)){
                tilt=Mathf.Lerp(tilt,0,1-Mathf.Exp(-7*dt));
                if(board)turnAim=Mathf.Lerp(turnAim,0,1-Mathf.Exp(-7*dt));
                if(Bound)turnAim=sim.flags.Contains(reading.flag)?180:0;
            }
            if(Press(KeyCode.H)){hud=!hud;}
            zoomAim=Mathf.Clamp(zoomAim+Input.mouseScrollDelta.y*.125f,macro?1:.8f,macro?1.65f:face?2.05f:1.49f);
            magnification=Mathf.Lerp(magnification,zoomAim,1-Mathf.Exp(-13*dt));
            float max=Mathf.Max(0,magnification-1)*.46f;
            pan.x=Mathf.Clamp(pan.x,-max*w/h,max*w/h);pan.y=Mathf.Clamp(pan.y,-max,max);
            bearing=Mathf.Lerp(bearing,turnAim,1-Mathf.Exp(-dt*(turning?22:10)));
        }
        void InHand(float w,float h){
            float k=Weight;
            if(macro&&face){
                float scale=Mathf.Min(w*.81f/face.width,h*.66f/face.height)*magnification;
                float mx=face.width*scale,my=face.height*scale;
                float px=Mathf.Clamp01(Input.mousePosition.x/Mathf.Max(1,Screen.width));
                float py=1-Mathf.Clamp01(Input.mousePosition.y/Mathf.Max(1,Screen.height));
                float reach=Mathf.Clamp01((magnification-1)*1.8f);
                float macroX=Mathf.Lerp(origin.x*w,w*.5f+(.5f-px)*Mathf.Max(0,mx-w*.87f)*reach,k);
                float macroY=Mathf.Lerp((1-origin.y)*h,h*.43f+(.5f-py)*Mathf.Max(0,my-h*.74f)*reach,k);
                float localScale=Mathf.Lerp(.18f,1,k);
                Fade(Ease(k*2));GUI.DrawTexture(new Rect(macroX-mx*localScale*.5f,macroY-my*localScale*.5f,mx*localScale,my*localScale),face);
                Fade(1);return;
            }
            if(!pivot||!objectImage)return;
            bool pack=lowering&&stow&&!fromBook;
            float x=w*Mathf.Lerp(pack?.13f:origin.x,.5f,k)+pan.x*h*k;
            float y=h*(Mathf.Lerp(pack?1.18f:1-origin.y,.421f,k)-.044f*Mathf.Sin(k*Mathf.PI)+pan.y*k);
            float maxSpan=face?SinglePrintSize(w,h):Mathf.Min(h*1.12f,w*.99f);
            if(photoMate){
                maxSpan=Mathf.Lerp(maxSpan,Mathf.Min(w*.955f,h*1.94f),Spread);
                y+=h*.018f*Spread;
            }
            if(reading.id=="P44"||reading.id=="P52")maxSpan*=.86f;
            if(reading.id=="P04")maxSpan=Mathf.Min(w*.95f,h*2.13f);
            float size=Mathf.Lerp(h*(pack?.07f:initialPixels)/(face?.86f:.685f),maxSpan*magnification,k);
            var rect=new Rect(x-.5f*size,y-.5f*size,size,size);
            float visibility=reading.portable&&!fromBook&&!pack?1:Ease(k*2.3f);
            Fade(visibility*(.78f+.22f*(1-pageMotion/.43f)));
            var old=GUI.color;
            if(face){
                GUI.color=new Color(.037f,.046f,.06f,k*.115f);
                GUI.DrawTexture(new Rect(rect.x+size*.005f,rect.y+size*.008f,size,size),objectImage);
            }
            GUI.color=old;GUI.DrawTexture(rect,objectImage,ScaleMode.StretchToFill,true);Fade(1);
        }
    }
}
