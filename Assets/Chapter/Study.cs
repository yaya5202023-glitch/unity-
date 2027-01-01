using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        const int ContourLayer=29, StudyLayer=30;
        Camera contourEye,studyEye;
        RenderTexture mask,objectImage;
        Shader contour;
        Light window;
        Transform pivot;
        Quaternion lifted,original;
        Vector3 origin;
        float objectSpan,initialPixels,bearing,tilt,magnification,storyTime,downTime,downStart;
        string departing;
        bool bagOnly,lowering,toBook,stow,turning;
        Vector3 lastPoint;
        readonly System.Collections.Generic.List<Transform> focusParts=new System.Collections.Generic.List<Transform>(24);
        int[] focusLayers=new int[24];
        float Weight {get{return lowering?downStart*(1-Ease(downTime/.35f)):Ease(timer/.51f);}}
        bool CanTake {get{return reading.portable&&!fromBook&&!sim.Carried(reading);}}
        bool CanUse {
            get{
                var key=reading.flag;
                if(key=="took"||key=="pen"||string.IsNullOrEmpty(sim.Verb(reading)))return false;
                return !fromBook||(sim.Carried(reading)&&(key=="diary"||key=="dates"));
            }
        }
        Camera MakeCamera(string name){
            var go=new GameObject(name);
            go.transform.SetParent(transform,false);
            var cam=go.AddComponent<Camera>();
            cam.enabled=false;cam.allowMSAA=false;cam.allowHDR=false;
            
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
            return cam;
        }
        void InitializeStudy(){
            eyes.depthTextureMode|=DepthTextureMode.Depth;
            eyes.cullingMask&=~(1<<StudyLayer);
            contour=Resources.Load<Shader>(Assets+"Contour");
            if(!contour)throw new Exception("Missing chapter contour shader");
            contourEye=MakeCamera("轮廓");studyEye=MakeCamera("手中");
            studyEye.orthographic=true;studyEye.orthographicSize=1;
            studyEye.transform.position=new Vector3(0,-80,-6);
            studyEye.farClipPlane=14;studyEye.cullingMask=1<<StudyLayer;
            var go=new GameObject("窗边反光");go.transform.SetParent(transform,false);
            window=go.AddComponent<Light>();window.enabled=false;
            window.type=LightType.Directional;window.cullingMask=1<<StudyLayer;
            window.transform.rotation=Quaternion.Euler(28,24,0);
            window.color=new Color(1,.945f,.858f);window.intensity=1.45f;
        }
        void ContourOverlay(GameObject item){
            int w=eyes.pixelWidth,h=eyes.pixelHeight;
            if(w<1||h<1)return;
            if(!mask||w!=mask.width||h!=mask.height){
                contourEye.targetTexture=null;
                if(mask){mask.Release();Destroy(mask);}
                mask=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                mask.wrapMode=TextureWrapMode.Clamp;mask.filterMode=FilterMode.Point;
            }
            contourEye.CopyFrom(eyes);
            contourEye.transform.SetPositionAndRotation(eyes.transform.position,eyes.transform.rotation);
            contourEye.enabled=false;contourEye.allowMSAA=false;contourEye.allowHDR=false;
            contourEye.depthTextureMode=DepthTextureMode.None;
            contourEye.clearFlags=CameraClearFlags.SolidColor;contourEye.backgroundColor=Color.clear;
            contourEye.cullingMask=1<<ContourLayer;contourEye.targetTexture=mask;
            
            item.GetComponentsInChildren(true,focusParts);
            if(focusParts.Count>focusLayers.Length)Array.Resize(ref focusLayers,focusParts.Count);
            for(int i=0;i<focusParts.Count;i++){focusLayers[i]=focusParts[i].gameObject.layer;focusParts[i].gameObject.layer=ContourLayer;}
            // This map uses the built-in pipeline while playing. The contour pass
            // encodes eye depth to avoid outlining items behind desks.
#pragma warning disable CS0618
            try{contourEye.RenderWithShader(contour,"");grade.focusMask=mask;}
            finally{for(int i=0;i<focusParts.Count;i++)focusParts[i].gameObject.layer=focusLayers[i];}
#pragma warning restore CS0618
        }
        void BeginStudy(){
            departing=null;lowering=stow=turning=false;toBook=fromBook;
            storyTime=downTime=bearing=tilt=0;magnification=1;hintAge=0;
            pageMotion=0;OpenDetail();
        }
        void LiftModel(Note model){
            var source=stage.Item(model);
            pivot=new GameObject("拿起 · "+reading.id).transform;
            pivot.SetParent(transform,false);
            var clone=Instantiate(source,pivot,false);clone.SetActive(true);
            foreach(var t in clone.GetComponentsInChildren<Transform>(true))t.gameObject.layer=StudyLayer;
            var rs=clone.GetComponentsInChildren<Renderer>(true);
            Bounds bounds=rs[0].bounds;
            foreach(var r in rs){
                bounds.Encapsulate(r.bounds);r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            }
            if(model.id=="P02"){
                leafInk=new Material(Resources.Load<Shader>(Assets+"Folio"));
                leafInk.SetFloat("_Fold",1);
                foreach(var r in rs)r.sharedMaterial=leafInk;
                var fold=clone.transform.Find("fold");
                anchor=fold?fold.TransformPoint(0,.052f,0)-bounds.center:Vector3.zero;
            }
            origin=eyes.WorldToViewportPoint(bounds.center);
            objectSpan=Mathf.Max(.034f,bounds.size.magnitude);
            initialPixels=objectSpan/(Mathf.Max(.30f,origin.z)*2*Mathf.Tan(eyes.fieldOfView*Mathf.Deg2Rad*.5f));
            clone.transform.localPosition-=bounds.center;
            pivot.position=Vector3.down*80;
            pivot.localScale=Vector3.one*((model.id=="P02"?1.92f:1.37f)/objectSpan);
            lifted=stage.Pose(model);
            original=fromBook?lifted:Quaternion.Inverse(eyes.transform.rotation);
            if(fromBook){origin=new Vector3(.28f,-.12f,1);initialPixels=.11f;}
        }
        void TakeInHand(){
            if(lowering||!CanTake)return;
            departing=outcome??sim.Content(reading);
            if(!sim.Take(reading)){departing=null;return;}
            stow=true;Save();Fx("Rustle",.46f,.76f);
            if(reading.flag=="took"||reading.flag=="pen"){outcome=reading.after;storyTime=0;}
            else {departing=null;Lower(false);}
        }
        void Perform(){
            if(lowering||!CanUse)return;
            departing=outcome??sim.Content(reading);
            outcome=sim.Interact(reading);storyTime=0;
            PageChanged();
            bool toggle=reading.flag=="fan1"||reading.flag=="fan5";
            Fx(toggle?"Handle":"Rustle",.36f,toggle?1.38f:.89f);Save();
        }
        void Lower(bool book){
            if(lowering)return;
            if(book&&!fromBook){bagOnly=false;leafIndex=0;}
            toBook=book||fromBook;downStart=Weight;downTime=0;
            lowering=true;turning=false;
            if(!stow)Fx("Rustle",.18f,1.05f);
        }
        void StudyTick(float dt){
            storyTime+=dt;pageMotion=Mathf.Max(0,pageMotion-dt);
            hintAge+=dt;
            if(Input.mousePosition.y<Mathf.Max(43,Screen.height*.128f)&&!turning)hintAge=0;
            if(lowering){
                downTime+=dt;
                if(downTime>=.35f){
                    Unbind();
                    reading=null;lowering=false;
                    if(toBook)Change(ScreenMode.Book);else Walk();
                }
                return;
            }
            if(CompareInput(dt))return;
            if(Press(KeyCode.Tab)){Lower(true);return;}
            if(Press(KeyCode.E)||Press(KeyCode.Escape)||Press(KeyCode.Return)||Input.GetMouseButtonDown(1)){Lower(false);return;}
            if(Press(KeyCode.F)){hintAge=0;if(CanTake)TakeInHand();else Perform();return;}
            if(Press(KeyCode.Space)){hintAge=0;if(CanUse)Perform();else if(Turnable)FlipPaper();else Lower(false);return;}
            HandleItem(dt);
        }
        void RenderStudy(){
            grade.focusMask=null;
            grade.study=mode==ScreenMode.Read?Weight:0;
            grade.fixedStudy=mode==ScreenMode.Read&&!reading.portable;
            if(mode==ScreenMode.Walk&&hud&&rising<.28f&&aim is Note n&&n!=sim.exit){
                var item=stage.Item(n,true);if(item)ContourOverlay(item);
            }
            if(mode!=ScreenMode.Read||!pivot)return;
            StudyTexture();
            float tip=outcome==null||thread?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(storyTime/.62f));
            float move=pageMotion/.43f;
            float glide=Mathf.Sin(timer*.72f);
            var turn=face?Quaternion.Euler(tilt+(board?0:1.4f+glide*.47f),bearing+(board?0:-2.5f+glide*.65f)+move*17,board?0:2.15f+Mathf.Cos(timer*.54f)*.34f+move*3)
                        :Quaternion.Euler(tilt+glide*1.8f,bearing+19*tip+Mathf.Sin(timer*.47f)*5,Mathf.Sin(timer*.82f)*1.1f);
            if(thread){
                float swing=Pendulum();
                turn=Quaternion.Euler(tilt, bearing+180*(1-Ease(storyTime/1.18f))+5*glide,swing);
                lifted=Quaternion.Euler(-6,-47,0);
            }
            pivot.rotation=Quaternion.Slerp(original,turn*lifted,Weight);
            if(photoMate)ArrangePrints();
            if(thread){
                float angle=Pendulum()*Mathf.Deg2Rad;
                var pin=new Vector3(0,-80+1.16f,0);
                var joint=pin+new Vector3(Mathf.Sin(angle),-Mathf.Cos(angle),0)*1.025f;
                pivot.position=joint-pivot.TransformVector(anchor);
                thread.SetPosition(0,joint);thread.SetPosition(1,pin);
                float projected=Mathf.Min(Screen.height*1.12f,Screen.width*.99f)*magnification;
                thread.widthMultiplier=Mathf.Clamp(4.6f/Mathf.Max(1,projected),.0036f,.012f);
            }
            bool fog=RenderSettings.fog;
            try{
                RenderSettings.fog=false;window.enabled=true;studyEye.Render();
            }finally{window.enabled=false;RenderSettings.fog=fog;}
        }
        float Pendulum(){
            return 5.4f*Mathf.Sin(3.1f*storyTime)*Mathf.Exp(-.78f*storyTime)+1.24f*Mathf.Sin(storyTime*1.61f);
        }
        void ReleaseStudy(){
            Unbind();
            if(contourEye)contourEye.targetTexture=null;
            if(studyEye)studyEye.targetTexture=null;
            if(mask){mask.Release();Destroy(mask);}
            if(objectImage){objectImage.Release();Destroy(objectImage);}
        }
    }
}
