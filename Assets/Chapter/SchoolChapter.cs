using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Weijing.Room307;
namespace Weijing.AfterClass
{
    [DefaultExecutionOrder(-500)]
    public sealed partial class SchoolChapter : MonoBehaviour
    {
        enum ScreenMode { Title, TitleOut, Eyes, Intro, Walk, Read, Book, Pause, Confirm, Crossing }
        const string Key="Weijing.AfterClass.C1.v3";
        const string Assets="AfterClass/";
        ScreenMode mode;
        Camera eyes;
        RoomGrade grade;
        Light sun;
        ChapterWorld stage;
        readonly Stride stride=new Stride();
        XingBody xing;
        WalkMap sim;
        SchoolData data;
        Walker Pos {get{return sim.p;}}
        float rising,timer,elapsed,eye,roll,zoom,aperture=1,fogFade,saveTimer;
        float volume=.67f,mouse=1;
        readonly List<string> read=new List<string>();
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        AudioSource court,pages,sfx;
        bool hud=true,fromBook,ready;
        Bookmark previous;
        Note reading;
        string outcome;
        int leafIndex;
        object aim;
        float best;
        public static void Launch(RoomMap map)
        {
            var root=new GameObject("放学以后 · 第一章");
            var chapter=root.AddComponent<SchoolChapter>();
            chapter.Prepare(map);
        }
        UnityEngine.Rendering.RenderPipelineAsset oldDefault,oldQuality;
        void Prepare(RoomMap map)
        {
            oldDefault=UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            oldQuality=QualitySettings.renderPipeline;
            QualitySettings.renderPipeline=null;
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=null;
            var demo=map.GetComponentInChildren<RoomWalk>(true);
            demo.enabled=false;
            var file=Resources.Load<TextAsset>(Assets+"School");
            if(!file)throw new Exception("Missing School.json");
            data=JsonUtility.FromJson<SchoolData>(file.text);
            sim=new WalkMap(data);
            stage=new ChapterWorld(map,data,transform);
            eyes=demo.eyes;eyes.transform.SetParent(transform,false);
            eyes.fieldOfView=59;eyes.nearClipPlane=.028f;
            grade=eyes.GetComponent<RoomGrade>();grade.schoolFilm=true;
            InitializeStudy();
            xing=new XingBody(transform);
            foreach(var l in map.GetComponentsInChildren<Light>(true)){
                l.transform.SetParent(transform,true);
                if(l.name=="Late sunlight")sun=l;
            }
            map.gameObject.SetActive(false);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            QualitySettings.shadowDistance=33;
            Application.targetFrameRate=120;
            foreach(string sound in new[]{"Court","Pages","Wake","Rustle","Step","Handle"})
                clips[sound]=Resources.Load<AudioClip>(Assets+sound);
            sfx=Audio(null);court=Audio("Court");pages=Audio("Pages");
            typeface=Resources.Load<Font>(Assets+"SchoolSerif");
            if(!typeface)typeface=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimSun","PingFang SC","Noto Sans CJK SC","Arial"},22);
            PrepareWriting();
            if(PlayerPrefs.HasKey(Key)){
                try{previous=JsonUtility.FromJson<Bookmark>(PlayerPrefs.GetString(Key));}
                catch(Exception e){Debug.LogWarning("Bookmark unreadable: "+e.Message);}
            }
            ready=true;
            if(HasResume){volume=previous.volume;mouse=previous.mouse;}
            SetupTitle();
            Change(ScreenMode.Title);
            Sync();
            var arguments=Environment.GetCommandLineArgs();
            if(Array.IndexOf(arguments,"-exam-qa")>=0){
#if UNITY_EDITOR
                CheckExam(System.IO.Path.GetFullPath("Logs/ExamChecks073"));
#else
                var review=EnterExam(true);
                review.CheckRun(System.IO.Path.Combine(Application.persistentDataPath,"ExamChecks073"));
#endif
            }else if(Array.IndexOf(arguments,"-exam")>=0)EnterExam();
        }
        AudioSource Audio(string sound)
        {
            var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;
            if(sound!=null&&clips[sound]){a.loop=true;a.clip=clips[sound];a.volume=0;a.Play();}
            return a;
        }
        void Fx(string name,float amount,float pitch=1){
            if(!clips[name])return;sfx.pitch=pitch;sfx.PlayOneShot(clips[name],amount*volume);
        }
        Bookmark BookmarkNow(bool done)=>new Bookmark{pos=Pos,volume=volume,mouse=mouse,done=done,leaves=data.doors.Select(d=>d.k).ToArray(),opened=data.doors.Select(d=>d.goal>.5f).ToArray(),visited=read.ToArray(),flags=sim.flags.ToArray()};
        void Save(bool done=false)
        {
#if UNITY_EDITOR
            if(checking)return;
#endif
            if(!ready||mode==ScreenMode.Eyes||mode==ScreenMode.Intro||AtTitle||mode==ScreenMode.Confirm)return;
            var b=BookmarkNow(done);
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(b));PlayerPrefs.Save();
        }
        void Restore()
        {
            sim.p=previous.pos;
            sim.ResetDoors(previous.opened,previous.leaves);read.Clear();sim.flags.Clear();sim.flags.UnionWith(previous.flags??Array.Empty<string>());
            foreach(var id in previous.visited??Array.Empty<string>())if(data.notes.Any(n=>n.id==id))read.Add(id);
            if(!sim.Valid(Pos.x,Pos.y))Recover();else Walk();
        }
        void Change(ScreenMode next)
        {
            bool menu=next==ScreenMode.Book||next==ScreenMode.Pause;
            // Opening an item from the notebook and returning it never starts a veil.
            roomMist=menu&&mode==ScreenMode.Walk;
            rising=next==ScreenMode.Walk&&mode==ScreenMode.Intro?1:0;mode=next;timer=0; if(next==ScreenMode.Book){leafBeat=0;RefreshPocket();}
#if UNITY_EDITOR
            if(checking)return;
#endif
            Cursor.lockState=mode==ScreenMode.Walk?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=mode!=ScreenMode.Walk&&mode!=ScreenMode.Crossing;
        }
        void Walk(){
            if(mode==ScreenMode.Intro){
                sim.p=new Walker();Fx("Wake",.43f);
            }
            Change(ScreenMode.Walk);Save();aim=null;FindFocus();
        }
        void NewStory(){
            stride.Reset();
            PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();previous=null;read.Clear();sim.flags.Clear();sim.p=new Walker();sim.ResetDoors(null);
            elapsed=roll=zoom=fogFade=0;aperture=0;eye=.878f;
            hud=true;Change(ScreenMode.Eyes);WakePose(0);
        }
        void Recover(){
            stride.Reset();
            int f=Pos.f;
            sim.p=f==1?new Walker():f==4?new Walker{x=7.77f,y=.32f,yaw=-1.82f,pitch=0,f=4}:new Walker{x=6.05f,y=0,f=f,yaw=.04f,pitch=-.08f};
            eye=1.59f;Walk();
        }
        void Read(Note n,bool again){
            fromBook=again;reading=n;outcome=null;
            if(!read.Contains(n.id))read.Add(n.id);
            BeginStudy();Fx("Rustle",.3f);Change(ScreenMode.Read);Save();
        }
        void StartCrossing(){Save();Change(ScreenMode.Crossing);Fx("Handle",.72f,.72f);}
        void Use(){
            if(stride.air)return;
            if(aim==sim.exit){StartCrossing();return;}
            if(aim is Door d){d.goal=1-d.goal;Fx("Handle",.56f,d.goal==1?1:.89f);Save();}
            else if(aim is Note n)Read(n,false);
        }
        void Offer(object item,Vector3 pos,float range,float threshold,float bias)
        {
            var diff=pos-eyes.transform.position;float len=diff.magnitude;
            if(len>range+1.6f)return;
            float dot=Vector3.Dot(diff.normalized,eyes.transform.forward);
            float score=1-dot+.021f*len+bias;
            if(len<=range&&dot>threshold&&score<best){aim=item;best=score;}
        }
        void FindFocus()
        {
            best=5;aim=null;
            if(stride.air)return;
            foreach(var note in data.notes)if(sim.Visible(note))Offer(note,new Vector3(note.x,note.z,note.y),2.38f,.955f,-.012f);
            foreach(var d in data.doors)if(sim.Visible(d)){
                float a=WalkMap.Swing(d.k);
                for(float u=.24f;u<1;u+=.35f)Offer(d,new Vector3(d.x-u*Mathf.Sin(a),4*(d.f-1)+1.4f,d.y-u*Mathf.Cos(a)),2.46f,.781f,0);
            }
            if(Pos.f==4)Offer(sim.exit,new Vector3(sim.exit.x,sim.exit.z,sim.exit.y),2.75f,.65f,-.15f);
        }
        static float Ease(float u){u=Mathf.Clamp01(u);return u*u*(3-2*u);}
        void WakePose(float t)
        {
            float j=Ease((t-1.6f)/4.9f);
            Pos.x=Mathf.Lerp(-1.91f,-1.971f,j);Pos.y=Mathf.Lerp(-14.792f,-15.13f,j);
            Pos.yaw=Mathf.Lerp(-.31f,.255f,j);Pos.pitch=Mathf.Lerp(-.831f,-.085f,j);
            eye=Mathf.Lerp(.878f,1.18f,j);roll=Mathf.Lerp(-.217f,0,j);
            aperture=Mathf.Clamp01(Ease((t-.5f)/2.55f)-.31f*Mathf.Exp(-Mathf.Pow(t-2.43f,2)/.05f));
        }
        void Sync(){
            var p=Pos;float z=sim.Height;
            float open=mode==ScreenMode.Crossing?Ease((timer-.28f)/1.1f):0;
            stage.Draw(sim,elapsed,open,mode==ScreenMode.Read&&(reading.portable||Hanging)?reading.id:null,AtTitle);
            bool inWorld=mode==ScreenMode.Walk||mode==ScreenMode.Book||mode==ScreenMode.Pause;
            eyes.fieldOfView=59-21*zoom;
            xing.Show(p,elapsed,z,stride,inWorld&&rising<.22f,eyes.fieldOfView);
            float k=Ease(rising);
            eyes.transform.SetPositionAndRotation(new Vector3(Mathf.Lerp(p.x,-1.971f,k),z+eye+(inWorld||mode==ScreenMode.Read||mode==ScreenMode.Confirm?stride.Lift+stride.Bob:0),Mathf.Lerp(p.y,-15.13f,k)),
                Quaternion.Euler(-Mathf.Lerp(p.pitch,-.085f,k)*Mathf.Rad2Deg,Mathf.Lerp(p.yaw,.255f,k)*Mathf.Rad2Deg,roll*Mathf.Rad2Deg));
            if(AtTitle)FrameTitle();
            else if(mode==ScreenMode.Crossing){
                float t=Ease(timer/.7f);
                var end=new Vector3(Mathf.Max(7.96f,p.x),z+1.59f,.30f);
                var rot=Quaternion.Euler(5.21f,-98.84f,0);
                eyes.transform.SetPositionAndRotation(Vector3.Lerp(eyes.transform.position,end,t),Quaternion.Slerp(eyes.transform.rotation,rot,t));
            }
            grade.title=AtTitle;grade.titleClock=elapsed;
            float a=Ease(z*.25f),b=Ease(z*.25f-1);
            Shader.SetGlobalFloat("_ChapterStage",a+b);
            Shader.SetGlobalFloat("_WakeBlur",mode==ScreenMode.Eyes?1-Ease((timer-1.6f)/4.9f):0);
            grade.cool=.20f+.49f*a+.14f*b;grade.exposure=1.02f-.053f*a+.19f*b;
            if(sun)sun.intensity=3.65f-2.08f*a-.95f*b;
            RenderSettings.fogDensity=.018f+.016f*a+.082f*b;
            var col=Color.Lerp(Color.Lerp(new Color(.83f,.92f,.994f),new Color(.744f,.823f,.885f),a),new Color(.968f,.98f,.982f),b);
            RenderSettings.fogColor=eyes.backgroundColor=col;
            if(mode==ScreenMode.Walk)FindFocus();
            RenderStudy();
            float gain=volume*(AtTitle?.45f:mode==ScreenMode.Pause||mode==ScreenMode.Book?.31f:mode==ScreenMode.Read?.52f:1);
            float dt=Time.unscaledDeltaTime*3;
            court.volume=Mathf.Lerp(court.volume,Mathf.Lerp(.72f,.068f,a)*(1-.62f*b)*gain,dt);
            pages.volume=Mathf.Lerp(pages.volume,Mathf.Lerp(.01f,.37f,a)*(1-.72f*b)*gain,dt);
            court.pitch=1-.28f*b;pages.pitch=1-.57f*b;
        }
        static bool Press(KeyCode k){return Input.GetKeyDown(k);}
        static float Held(KeyCode k){return Input.GetKey(k)?1:0;}
        void Motion(float dt)
        {
            var p=Pos;
            if(Cursor.lockState==CursorLockMode.Locked){
                p.yaw+=Input.GetAxisRaw("Mouse X")*.021f*mouse;
                p.pitch+=Input.GetAxisRaw("Mouse Y")*.021f*mouse;
            }else if(Input.GetMouseButtonDown(0)){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
            p.yaw+=(Held(KeyCode.RightArrow)-Held(KeyCode.LeftArrow))*dt*1.68f;
            p.pitch=Mathf.Clamp(p.pitch+(Held(KeyCode.UpArrow)-Held(KeyCode.DownArrow))*dt*1.35f,-1.473f,1.47f);
            zoom=Mathf.Lerp(zoom,Input.GetMouseButton(1)?1:0,dt*9);
            eye=Mathf.Lerp(eye,1.59f,dt*5);rising=Mathf.Max(0,rising-dt/.78f);
            float co=Mathf.Cos(p.yaw),si=Mathf.Sin(p.yaw);
            var dir=Vector2.ClampMagnitude(new Vector2(Held(KeyCode.D)-Held(KeyCode.A),Held(KeyCode.W)-Held(KeyCode.S)),1);
            float speed=(Held(KeyCode.LeftShift)+Held(KeyCode.RightShift)>0?3.67f:2.17f)*dt;
            if(Press(KeyCode.Space)&&rising<.22f&&stride.Jump(sim.Height))Fx("Step",.21f,1.19f);
            int old=p.f;Vector2 start=new Vector2(p.x,p.y);
            if(dir.sqrMagnitude>0)sim.Move(speed*(co*dir.x+si*dir.y),speed*(co*dir.y-si*dir.x));
            if(stride.Step(dt,sim.Height,p.x-start.x,p.y-start.y,p.yaw))Fx("Step",.54f,.875f);
            else if(stride.footfall)Fx("Step",.39f,UnityEngine.Random.Range(.92f,1.1f));
            if(sim.TurnDoors(dt))Fx("Handle",.24f,.71f);
            if(p.f!=old)Save();
            if(Press(KeyCode.H))hud=!hud;
            if((saveTimer+=dt)>3){saveTimer=0;Save();}
        }
        void Update()
        {
#if UNITY_EDITOR
            if(checking)return;
#endif
            if(!ready)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.089f);
            bool enter=Press(KeyCode.E)||Press(KeyCode.Return)||(mode!=ScreenMode.Walk&&Press(KeyCode.Space));
            bool esc=Press(KeyCode.Escape),tab=Press(KeyCode.Tab);
            timer+=dt;arrival=Mathf.Max(0,arrival-dt/.64f);
            if(AtTitle||mode==ScreenMode.Eyes||mode==ScreenMode.Walk||mode==ScreenMode.Crossing)elapsed+=dt;
            switch(mode){
                case ScreenMode.Title:
                    if(Press(KeyCode.Alpha2)||(Input.GetMouseButtonDown(0)&&ExamAtTitle())){EnterExam();return;}
                    if(enter||Input.GetMouseButtonDown(0)||Input.touchCount>0)Change(ScreenMode.TitleOut);
                    break;
                case ScreenMode.TitleOut:
                    if(timer>=.76f){
                        if(HasResume){eye=1.59f;arrival=1;Restore();}else NewStory();
                    }
                    break;
                case ScreenMode.Eyes:
                    WakePose(timer);
                    if(enter||esc||Input.GetMouseButtonDown(0)||timer>6.9f){WakePose(7);Change(ScreenMode.Intro);}
                    break;
                case ScreenMode.Intro:if(enter||Input.GetMouseButtonDown(0))Walk();break;
                case ScreenMode.Walk:
                    if(esc||Press(KeyCode.P)){Save();Change(ScreenMode.Pause);}
                    else if(tab){bagOnly=false;leafIndex=0;Fx("Rustle",.23f);Change(ScreenMode.Book);}
                    else{Motion(dt);if(enter||(Input.GetMouseButtonDown(0)&&timer>.17f)){Sync();Use();}}
                    break;
                case ScreenMode.Read:
                    StudyTick(dt);
                    break;
                case ScreenMode.Book:
                    if(enter||esc||tab||Input.GetMouseButtonDown(1))Walk();
                    else if(Press(KeyCode.F))SwitchPocket();
                    else if(Press(KeyCode.LeftArrow)||Input.mouseScrollDelta.y>.01f)TurnLeaf(-1);
                    else if(Press(KeyCode.RightArrow)||Input.mouseScrollDelta.y<-.01f)TurnLeaf(1);
                    break;
                case ScreenMode.Pause:if(enter||esc||tab)Walk();break;
                case ScreenMode.Confirm:if(esc)Change(confirmOrigin);break;
                case ScreenMode.Crossing:
                    fogFade=Ease((timer-.69f)/1.24f);
                    if(timer>1.97f){CrossToExam();return;}
                    break;
            }
            Sync();
        }
        void OnApplicationFocus(bool focus){
#if UNITY_EDITOR
            if(checking)return;
#endif
            if(ready&&!focus&&mode==ScreenMode.Walk){Save();Change(ScreenMode.Pause);}}
        void OnApplicationQuit(){if(ready&&(mode==ScreenMode.Walk||mode==ScreenMode.Pause))Save();}
        void OnDestroy(){
            xing?.Dispose();ReleaseTitle();ReleaseWriting();ReleaseStudy();stage?.Dispose();
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
#if UNITY_EDITOR
            // Restore the host editor. The single-scene player shuts down with
            // the built-in renderer and no URP global settings to restore.
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=oldDefault;
            QualitySettings.renderPipeline=oldQuality;
#endif
        }
    }
}


