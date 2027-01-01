using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Weijing.Room307;
using Random=UnityEngine.Random;
namespace Weijing.AfterClass
{
    [DefaultExecutionOrder(-200)]
    public sealed partial class ExamHall : MonoBehaviour
    {
        const string SaveKey="Weijing.AfterClass.ExamHall.073";
        const string CombatKey="Weijing.AfterClass.ExamHall.072";
        const string PreviousKey="Weijing.AfterClass.ExamHall.071";
        const string EarlierKey="Weijing.AfterClass.ExamHall.07";
        int inherited;
        const float Span=12, Width=2.8f;
        [Serializable] internal class Sheet{
            public long bay,furthest,stamps;
            public int seed,keepsakes,clues,freed,lastReturned;
            public bool armed,reply,steady;
            public float sanity=100;
            public List<long> drinks=new List<long>(),roused=new List<long>();
            public int motion=2,asked;
            public bool pinkClue,secondVisit,seatTag;
            public List<long> returnedAt=new List<long>();
            // Store absolute bay + 1. Zero also works for saves predating the notebook.
            public long[] metAt=new long[3];
            public List<long> spoken=new List<long>(),settled=new List<long>();
            public List<long> unmasked=new List<long>(),defeated=new List<long>();
            public int rounds=28,reserve=42,shells=6,box=6,slot;
            public int kills,shots,hits;
            public bool single,finished,configured;
            public float vol,sens;
            public List<long> broken=new List<long>(),taken=new List<long>(),absent=new List<long>();
        }
        Sheet data;
        long origin,here;
        Vector3 Position=>body.transform.position;
        float Z(long number)=>(number-origin)*Span;
        float localZ=>Position.z-Z(here);
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        readonly ExamMesh build=new ExamMesh();
        Material white,weaponPaint,letters,optics;
        Font font,serif;
        Camera cam,sight;
        Transform view;
        CharacterController body;
        Action<float,float> close;
        bool torch;
        bool test,ready,exiting,quiet,paused,failed,ending,confirm,starting;
        float vol,sensitivity,t,dt,intro,saveTick,grace,still,health=100,bruise,blink,talk;
        float yaw,tilt,duck,vertical,stride,pace,run,lean,land,moveX,moveY,skip,warningAngle;
        string whisper="";
        Vector2 mouseDelta;
        Vector3 previous;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static bool Down(KeyCode k)=>Input.GetKeyDown(k);
        static bool Held(KeyCode k)=>Input.GetKey(k);
        static float Ease(float a)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(a));
        float Follow(float a,float b,float rate)=>Mathf.Lerp(a,b,1-Mathf.Exp(-dt*rate));
        T Keep<T>(T asset) where T:UnityEngine.Object {owned.Add(asset);return asset;}
        static Transform Child(string title,Transform parent,Vector3 position=default){
            var g=new GameObject(title).transform;g.SetParent(parent,false);g.localPosition=position;return g;
        }
        static void MeshOn(Transform node,Mesh mesh,Material paint,int layer=0){
            node.gameObject.layer=layer;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=node.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=paint;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;
        }
        Transform Part(Transform parent,string name,Mesh mesh,Material m,Vector3 at=default,int layer=0){
            var child=Child(name,parent,at);MeshOn(child,mesh,m,layer);return child;
        }
        Mesh Bake(string label)=>Keep(build.Flush(label));
        internal void Open(float volume,float sensitivity,Shader post,Font key,Font song,Action<float,float> leave,bool testing,int carried){
            font=key;serif=song;close=leave;test=testing;vol=volume;this.sensitivity=sensitivity;
            inherited=carried;data=new Sheet();
            string keyName=PlayerPrefs.HasKey(SaveKey)?SaveKey:PlayerPrefs.HasKey(CombatKey)?CombatKey:PlayerPrefs.HasKey(PreviousKey)?PreviousKey:EarlierKey;
            if(!test&&!Application.isBatchMode&&PlayerPrefs.HasKey(keyName)){
                try{var old=JsonUtility.FromJson<Sheet>(PlayerPrefs.GetString(keyName));
                    if(old!=null&&old.bay>=0&&old.bay<1000000000000L&&old.slot>=0&&old.slot<2&&old.absent!=null&&old.broken!=null&&old.taken!=null){
                        data=old;
                        if(keyName==PreviousKey||keyName==EarlierKey)data.motion=2;
                        if(keyName==EarlierKey){
                            data.armed=true;data.finished=false;data.sanity=100;
                            data.freed=data.keepsakes=data.clues=0;
                        }
                    }
                }catch(Exception e){Debug.LogWarning("Exam bookmark / "+e.Message);}
            }
            if(data.configured){vol=Mathf.Clamp01(data.vol);this.sensitivity=Mathf.Clamp(data.sens,.3f,2);}
            RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=Color.black;RenderSettings.reflectionIntensity=0;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.076f,.104f,.143f);RenderSettings.fogDensity=.048f;
            Shader.SetGlobalFloat("_ChapterStage",0);Shader.SetGlobalFloat("_WakeBlur",0);
            var surface=Resources.Load<Shader>("Exam/Fluorescent");
            if(!surface)throw new Exception("Missing fluorescent shader");
            white=Keep(new Material(surface));weaponPaint=Keep(new Material(surface));weaponPaint.SetFloat("_View",1);
            letters=Keep(new Material(Resources.Load<Shader>("Exam/Type")));
            letters.mainTexture=font.material.mainTexture;
            Font.textureRebuilt+=Rebuilt;
            body=Child("脚步",transform).gameObject.AddComponent<CharacterController>();
            body.height=1.74f;body.center=V(0,.87f,0);body.radius=.267f;
            body.stepOffset=.22f;body.skinWidth=.025f;body.minMoveDistance=0;
            cam=Child("走廊",transform).gameObject.AddComponent<Camera>();cam.tag="MainCamera";
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
            cam.nearClipPlane=.029f;cam.farClipPlane=64;cam.cullingMask=~((1<<30)|(1<<29));cam.depth=1;
            cam.gameObject.AddComponent<AudioListener>();
            var filter=cam.gameObject.AddComponent<RoomGrade>();filter.filterShader=post;filter.exposure=1.04f;filter.cool=.36f;
            optics=Keep(new Material(Resources.Load<Shader>("Exam/SilverAir")));
            cam.gameObject.AddComponent<ExamAir>().optics=optics;
            sight=Child("持枪视角",cam.transform).gameObject.AddComponent<Camera>();
            sight.nearClipPlane=.016f;sight.farClipPlane=2.5f;sight.depth=2;sight.clearFlags=CameraClearFlags.Depth;
            sight.cullingMask=1<<30;sight.fieldOfView=56;
            view=Child("握持",sight.transform);
            SetupNight();LoadWave(filter);Dress();MakeSounds();MakeArmory();MakeRooms();MakeMemories();MakeThreats();MakeFX();
            starting=true;Spawn(false);ready=true;
            Debug.Log("EXAM / entered room "+(2701+here)+" / slots "+bays.Length+" / "+Application.version+" / FBX="+detailedRifle);
        }
        void Rebuilt(Font f){if(f==font&&letters)letters.mainTexture=font.material.mainTexture;}
        void Save(){
            if(!ready||test||exiting||Application.isBatchMode)return;
            data.bay=here;data.sanity=health;data.vol=vol;data.sens=sensitivity;data.configured=true;
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(data));PlayerPrefs.Save();saveTick=0;
        }
        void Spawn(bool retry){
            if(data.seed==0)data.seed=test?9173:Random.Range(1,int.MaxValue);
            ReadyVisitors();
            if(data.drinks==null)data.drinks=new List<long>();
            if(data.roused==null)data.roused=new List<long>();
            data.motion=Mathf.Clamp(data.motion,0,2);
            data.keepsakes|=inherited;lastReturned=Mathf.Clamp(data.lastReturned,0,2);
            if(data.bay>0)data.armed=true;
            data.rounds=Mathf.Clamp(data.rounds,0,Magazine);
            data.shells=Mathf.Clamp(data.shells,0,Tube);
            data.reserve=Mathf.Max(0,data.reserve);data.box=Mathf.Max(0,data.box);
            if(retry){
                if(data.reserve+data.rounds<12)data.rounds=12-data.reserve;
                if(data.box+data.shells<2)data.shells=2-data.box;
            }
            here=origin=data.bay;prompt="";
            body.enabled=false;body.transform.position=V(0,.06f,1.05f);body.enabled=true;
            yaw=0;tilt=2;stride=pace=run=duck=lean=land=vertical=0;
            footIndex=0;lastStep=-1;
            t=0;ResetWeather();health=retry||data.sanity<=0?100:Mathf.Clamp(data.sanity,1,100);
            showID=readingNote=puttingAway=false;finishTime=0;sight.farClipPlane=2.5f;
            waitingInHall=false;apparition.gameObject.SetActive(false);bruise=blink=0;still=0;grace=3.3f;
            intro=retry?.35f:1;skip=.35f;
            paused=confirm=ending=failed=settings=controls=false;bagPage=noteIndex=0;
            ClearFX();ClearThreats();foreach(var b in bays)b.id=-1;
            Stream();Physics.SyncTransforms();
            ResetHands();SetArmed(data.armed);dt=.016f;Frame();Pose();LightField();
            if(data.freed==7&&!data.finished)BeginFinale();
            Lock(true);Listen();
            if(!retry)Say(!data.armed?"值班桌上放着什么。":data.bay==0?"明明是天台，怎么还有一层。":"铃声停过一次。我记得这扇门。",3.8f);
            else Say("从刚才的门牌重新开始。",2);
        }
        void Lock(bool playing){
            if(test)return;
            Cursor.lockState=playing?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!playing;
        }
        void Pause(bool on){
            if(ending||failed||exiting)return;
            paused=on;controls=settings=confirm=false;showID=false;pressBuffer=0;triggerGuard=true;Lock(!on);skip=.18f;
            Listen();if(on)Save();
        }
        void Exit(){
            if(exiting)return;
            Save();exiting=true;ready=false;
            gameObject.SetActive(false);close(vol,sensitivity);Destroy(gameObject);
        }
        void OnDestroy(){
            menuMist.Dispose();actor?.Dispose();Font.textureRebuilt-=Rebuilt;
            foreach(var item in owned)if(item)Destroy(item);
        }
        void OnApplicationQuit(){Save();}
        void OnApplicationFocus(bool focus){
            if(ready&&!test&&!focus&&!readingNote&&conversation==null)Pause(true);
        }
        void Say(string s,float time=2.2f){whisper=s;talk=time;}
        void Update(){
            if(!ready||test||exiting)return;
            if(starting){starting=false;return;}
            if(conversation!=null){
                if(Down(KeyCode.Escape))AnswerVisitor(false,true);
                else if(Down(KeyCode.E)||Down(KeyCode.Return))AnswerVisitor(false);
                else if(Down(KeyCode.F)&&conversation.visitor!=Margin)AnswerVisitor(true);
                return;
            }
            if(readingNote){
                if(puttingAway){
                    if(Time.unscaledTime-pocketAt>=.28f)CloseNote();
                }else if(Down(KeyCode.E)||Down(KeyCode.F)||Down(KeyCode.Return)||Down(KeyCode.Escape)||Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)){
                    pocketStart=LetterWeight;puttingAway=true;pocketAt=Time.unscaledTime;
                }
                return;
            }
            if(failed||ending){
                if(Down(KeyCode.E)||Down(KeyCode.Return)){
                    if(failed)Spawn(true);else ContinueHall();
                }else if(Down(KeyCode.Escape))Exit();
                return;
            }
            if(finishTime>0&&!paused){Finale(Mathf.Min(Time.unscaledDeltaTime,.055f));return;}
            if(Down(KeyCode.Escape)||Down(KeyCode.P)){
                if(controls){controls=false;return;}
                if(settings){Save();settings=false;return;}
                if(confirm){confirm=false;return;}
                Pause(!paused);return;
            }
            if(paused)return;
            if(Cursor.lockState!=CursorLockMode.Locked){
                if(Input.GetMouseButtonDown(0)){Lock(true);skip=.2f;}return;
            }
            showID=Held(KeyCode.Tab);
            if(showID){
                if(Down(KeyCode.D)||Down(KeyCode.RightArrow)||Input.mouseScrollDelta.y<0)TurnIndex(1);
                if(Down(KeyCode.A)||Down(KeyCode.LeftArrow)||Input.mouseScrollDelta.y>0)TurnIndex(-1);
                if(bagPage==1&&data.clues!=0){
                    if(Down(KeyCode.W)||Down(KeyCode.UpArrow))BrowseNote(-1);
                    if(Down(KeyCode.S)||Down(KeyCode.DownArrow))BrowseNote(1);
                }
                pressBuffer=0;triggerGuard=true;return;
            }
            if(Down(KeyCode.H))quiet=!quiet;
            if(Down(KeyCode.T)){torch=!torch;Play("click",.36f,1.42f);}
            Tick(Mathf.Min(Time.unscaledDeltaTime,.055f));
        }
        void Tick(float delta){
            dt=delta;t+=dt;intro=Mathf.Max(0,intro-dt*.79f);skip-=dt;grace-=dt;talk-=dt;lossFade-=dt;
            bruise=Mathf.Max(0,bruise-1.49f*dt);blink=Mathf.Max(0,blink-dt*6);
            still+=dt;if(still>7&&health<42)health=Mathf.Min(42,health+dt*2.5f);
            MovePlayer();
            Advance();RefreshInput();Frame();Pose();Combat();
            if(conversation!=null||readingNote||finishTime>0||ending||failed)return;
            AnimateRooms();AnimateMemories();
            if(waitingInHall)FollowVisitor();else Threats();
            Particles();LightField();Listen();
            if((saveTick+=dt)>12)Save();
        }
        void MovePlayer(){
            mouseDelta=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*1.19f*sensitivity*Mathf.Lerp(1,.56f,ads);
            if(skip>0)mouseDelta=Vector2.zero;
            yaw+=mouseDelta.x;tilt=Mathf.Clamp(tilt-mouseDelta.y,-82,83);
            yaw=Mathf.Repeat(yaw+180,360)-180;
            moveX=(Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0);
            moveY=(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0);
            bool low=Held(KeyCode.LeftControl)||Held(KeyCode.C);
            if(duck>.04f&&!low)low=Physics.CheckSphere(Position+Vector3.up*1.48f,.254f,WorldMask,QueryTriggerInteraction.Ignore);
            duck=Follow(duck,low?1:0,14);body.height=1.74f-.58f*duck;body.center=Vector3.up*(body.height*.5f);
            bool dash=moveY>0&&(Held(KeyCode.LeftShift)||Held(KeyCode.RightShift))&&!low&&!Input.GetMouseButton(1)&&!Input.GetMouseButton(0)&&!busy;
            run=Follow(run,dash?1:0,12);
            Vector3 direction=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(V(moveX,0,moveY),1);
            if(body.isGrounded&&vertical<0)vertical=-2;
            if(body.isGrounded&&Down(KeyCode.Space)&&duck<.2f)vertical=4.35f;
            vertical-=13.6f*dt;
            float speed=(3.55f+run*2.55f)*(1-.45f*duck)*(1-.4f*ads);
            previous=Position;
            body.Move((direction*speed+Vector3.up*vertical)*dt);
            if(body.isGrounded&&vertical< -3.7f){land=.069f;Footfall(true);}
            if((body.collisionFlags&CollisionFlags.Above)!=0)vertical=Mathf.Min(vertical,0);
            land=Follow(land,0,9);
            float meters=Vector3.ProjectOnPlane(Position-previous,Vector3.up).magnitude;
            pace=Follow(pace,body.isGrounded?Mathf.Clamp01(meters/dt*.25f):0,12);
            lean=Follow(lean,-moveX*pace,9);
            int old=(int)(stride/Mathf.PI);
            if(body.isGrounded)stride+=meters*(3.44f-.87f*run);
            if((int)(stride/Mathf.PI)!=old)Footfall(false);
        }
        void Advance(){
            long next=Math.Max(0L,origin+(long)Mathf.Floor(Position.z/Span));
            if(next!=here){
                if(!data.armed)SetArmed(true);
                here=next;data.furthest=Math.Max(data.furthest,here);
                if(Math.Abs(here-origin)>=32){
                    Vector3 delta=Vector3.back*Z(here);
                    body.enabled=false;body.transform.position+=delta;body.enabled=true;
                    foreach(var b in bays)if(b.id>=0)b.root.position+=delta;
                    if(waitingInHall)apparition.position+=delta;
                    ShiftFX(delta);ShiftTargets(delta);origin=here;
                }
                Stream();Physics.SyncTransforms();Save();
            }
        }
        void Frame(){
            float motion=data.motion==2?.72f:data.motion==1?.34f:0;
            float b=Mathf.Sin(stride*2)*pace*(1-.74f*ads)*motion;
            var pos=Position+V(0,1.586f-.564f*duck+.016f*b-land*motion+.002f*Mathf.Sin(t*1.8f),0);
            cam.transform.SetPositionAndRotation(pos,Quaternion.Euler(tilt-recoil.x-shake*.42f,yaw+recoil.y,lean*1.1f*motion+shake*.38f));
            cam.fieldOfView=65.5f+run*5-ads*(data.slot==0?19:14)+shake*.38f;
            sight.fieldOfView=55-ads*6;
            BodyFrame();
        }
        void LightField(){
            UpdateNight();
            optics.SetFloat("_Low",data.steady?0:Ease((44-health)/37));
            weaponPaint.SetFloat("_WindowWash",.135f+.227f*localLight+.28f*flashSky+(torch?.045f:0));
            var light=cam.transform.forward;
            Shader.SetGlobalVector("_ExamLamp",new Vector4(light.x,light.y,light.z,torch?1:0));
            Shader.SetGlobalFloat("_ExamOffset",(float)(origin%400));
            Shader.SetGlobalFloat("_ExamTime",t);Shader.SetGlobalFloat("_ExamLight",1-.037f*blink);
            var burst=models[data.slot].flame.position;
            Shader.SetGlobalVector("_ExamShot",new Vector4(burst.x,burst.y,burst.z,flash*1.95f));
            Bay b=Find(here);var p=b.clock.position;
            Shader.SetGlobalVector("_ExamSeal",new Vector4(p.x,p.y,p.z,b.clock.gameObject.activeSelf?.56f:0));
        }
    }
}