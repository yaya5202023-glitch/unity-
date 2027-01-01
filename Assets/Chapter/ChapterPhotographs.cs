using UnityEngine;
using UnityEngine.Rendering;

namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        Transform photoMate;
        Material mateInk;
        Texture2D matePrint;
        bool comparing,holdingPrints;
        float pairT,stackT,registerAt,hintAge;
        bool HasPair => reading!=null&&(reading.id=="P13"||reading.id=="P40")&&read.Contains("P13")&&read.Contains("P40");

        void ReleasePair(){
            if(photoMate){photoMate.gameObject.SetActive(false);Destroy(photoMate.gameObject);}
            if(mateInk)Destroy(mateInk);
            if(matePrint)Destroy(matePrint);
            photoMate=null;mateInk=null;matePrint=null;
            comparing=holdingPrints=false;
            pairT=stackT=0;registerAt=.54f;
        }
        void ComparePhotos(){
            if(!HasPair||lowering||timer<.28f)return;
            if(!photoMate){
                bool early=reading.id=="P13";
                matePrint=ChapterArtifacts.Load(early?"P40":"P13");
                mateInk=new Material(leafInk){mainTexture=matePrint};
                mateInk.SetTexture("_Other",matePrint);
                mateInk.SetFloat("_Weather",early?.86f:0);
                photoMate=new GameObject("并排的相纸").transform;
                photoMate.SetParent(transform,false);
                photoMate.gameObject.layer=StudyLayer;
                photoMate.gameObject.AddComponent<MeshFilter>().sharedMesh=sheet;
                var mr=photoMate.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial=mateInk;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            }
            comparing=!comparing;
            turning=holdingPrints=false;hintAge=0;
            turnAim=Mathf.Round(bearing/360)*360;
            tilt=0;zoomAim=1;pan=Vector2.zero;
            Fx("Rustle",.35f,comparing?.94f:1.07f);
        }
        bool CompareInput(float dt){
            bool toggle=Press(KeyCode.R)&&HasPair&&timer>=.28f;
            if(toggle)ComparePhotos();
            else if(comparing&&(Press(KeyCode.Escape)||Press(KeyCode.E)||Press(KeyCode.Return)||Input.GetMouseButtonDown(1)))ComparePhotos();
            if(!photoMate)return false;
            if(Press(KeyCode.H)){hud=!hud;hintAge=0;}
            if(Press(KeyCode.Tab)){Lower(true);return true;}
            pairT=Mathf.MoveTowards(pairT,comparing?1:0,dt/.46f);
            bool space=Held(KeyCode.Space)>0;
            if(!Input.GetMouseButton(0))holdingPrints=false;
            else if(Input.GetMouseButtonDown(0)&&Input.mousePosition.y>Screen.height*.145f)holdingPrints=true;
            bool stack=comparing&&pairT>.9f&&(holdingPrints||space);
            stackT=Mathf.MoveTowards(stackT,stack?1:0,dt/.34f);
            if(stack){
                float span=SinglePrintSize(Screen.width,Screen.height)*.86f;
                float f=space?.54f:.5f+(Input.mousePosition.x-Screen.width*.5f)/Mathf.Max(span,1);
                registerAt=Mathf.Lerp(registerAt,Mathf.Clamp01(f),1-Mathf.Exp(-dt*22));
            }
            if(!comparing&&pairT<=0){
                pivot.localPosition=Vector3.down*80;pivot.localScale=Vector3.one;
                leafInk.SetFloat("_Reveal",-1);ReleasePair();return true;
            }
            float smooth=1-Mathf.Exp(-dt*13);
            magnification=Mathf.Lerp(magnification,1,smooth);bearing=Mathf.Lerp(bearing,turnAim,smooth);
            return true;
        }
        float SinglePrintSize(float w,float h){
            return Mathf.Min(h*.723f*Mathf.Max(1,leafAspect),Mathf.Min(w*.78f,h*1.21f))/.86f;
        }
        float Spread=>Ease(pairT)*(1-Ease(stackT));
        void ArrangePrints(){
            // The prints share a curved mesh. Bring their corners into register in
            // camera space, keeping the graduation print nearest to the lens.
            bool early=reading.id=="P13";
            float t=Ease(pairT),separation=Spread;
            var lateInk=early?mateInk:leafInk;
            lateInk.SetFloat("_Reveal",stackT<.001f?-1:Mathf.Lerp(-.012f,registerAt,Ease(stackT)));
            var center=Vector3.down*80;
            var scale=Vector3.one*(1-.494f*separation);
            for(int i=0;i<2;i++){
                bool first=i==0,main=first==early;float side=first?-1:1;
                Transform card=main?pivot:photoMate;
                card.localScale=scale;
                card.localPosition=center+new Vector3(side*.474f*separation,side*.011f*separation-(main?0:(1-t)*1.69f),-side*.075f*t);
                Quaternion faceOn=Quaternion.Euler(.65f*separation,-side*3*separation,-side*2.4f*separation);
                card.localRotation=main?Quaternion.Slerp(card.localRotation,faceOn,t):faceOn;
            }
        }
        void CompareFooter(float w,float h,float a){
            if(stackT<.2f)Whisper(w,h*.85f,"说好了，谁也不许踮脚。",a*Ease((pairT-.45f)*2)*(1-stackT*5),Screen.height<525?29:25);
            float y=h-37;
            Fade(a*(1-Ease((hintAge-3.2f)/.65f))*(1-Ease(stackT*5)));
            bool enabled=GUI.enabled;
            GUI.enabled=enabled&&comparing&&hintAge<3.8f&&stackT<.1f;
            if(KeyHint(w-38,y,"R","单独看",out float next))ComparePhotos();
            Label(new Rect(40,y-22,next-54,44),"按住左键叠照，左右移动",Screen.height<525?23:19,cream,TextAnchor.MiddleLeft,false,keyFont);
            GUI.enabled=enabled;Fade(1);
        }
    }
}
