using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Weijing.Room307
{
    [DefaultExecutionOrder(-100)]
    public sealed class RoomWalk : MonoBehaviour
    {
        public Camera eyes;
        public Light ceiling;
        public Shader projectionShader;
        RoomProjection projector;
        public Texture2D board,paper;
        public float speed=2.16f, sensitivity=1.8f;
        CharacterController capsule;
        Transform crane;
        RoomAction[] actions;
        RoomAction focus, seated;
        Vector3 previous;
        float yaw, pitch, oldYaw,oldPitch;
        bool lit, hidden, captured, held;
        readonly List<Door> doors=new List<Door>();
        readonly Dictionary<string,RoomAction> points=new Dictionary<string,RoomAction>();
        string hint="", panelTitle;
        float hintEnd;
        Texture2D page;
        int cell=-1;
        GUIStyle label, heavy;
        Font chinese;
        const float EyeHeight=1.59f;
        bool hasStarted;

        sealed class Door
        {
            public Transform pivot;
            public Quaternion closed;
            public BoxCollider box;
            public bool opening;
            public float amount;
            public string id;
            public void Update(RoomWalk player,float dt)
            {
                float to=opening?1:0;
                if(Mathf.Abs(amount-to)<.00001f)return;
                float t=Mathf.MoveTowards(amount,to,1.48f*dt);
                Quaternion start=pivot.localRotation;
                pivot.localRotation=closed*Quaternion.Euler(0,-91f*Mathf.SmoothStep(0,1,t),0);
                Physics.SyncTransforms();
                Vector3 center=player.transform.position+Vector3.up*.92f;
                if(box && (box.ClosestPoint(center)-center).sqrMagnitude<.26f*.26f){
                    pivot.localRotation=start;Physics.SyncTransforms();opening=!opening;
                    player.Tell("请让开门扇经过的位置");return;
                }
                amount=t;
            }
        }
        static bool KeyHeld(KeyCode code,bool down=false)
        {
#if ENABLE_INPUT_SYSTEM
            var kb=Keyboard.current;
            if(kb==null)return false;
            Key k;
            switch(code){
                case KeyCode.P:k=Key.P;break;case KeyCode.L:k=Key.L;break;
                case KeyCode.W: k=Key.W;break;case KeyCode.S:k=Key.S;break;
                case KeyCode.D:k=Key.D;break;case KeyCode.A:k=Key.A;break;
                case KeyCode.E:k=Key.E;break;case KeyCode.H:k=Key.H;break;
                case KeyCode.Q:k=Key.Q;break;case KeyCode.R:k=Key.R;break;
                case KeyCode.Escape:k=Key.Escape;break;case KeyCode.F8:k=Key.F8;break;
                case KeyCode.LeftShift:k=Key.LeftShift;break;
                case KeyCode.Alpha1:k=Key.Digit1;break;case KeyCode.Alpha2:k=Key.Digit2;break;
                case KeyCode.Alpha3:k=Key.Digit3;break;case KeyCode.Alpha4:k=Key.Digit4;break;
                default:return false;
            }
            return down?kb[k].wasPressedThisFrame:kb[k].isPressed;
#else
            return down?Input.GetKeyDown(code):Input.GetKey(code);
#endif
        }
        static bool Press(KeyCode k){return KeyHeld(k,true);}
        static float Axis(KeyCode positive,KeyCode negative){return (KeyHeld(positive)?1:0)-(KeyHeld(negative)?1:0);}
        static bool Click(){
#if ENABLE_INPUT_SYSTEM
            return Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }
        static bool Zoom(){
#if ENABLE_INPUT_SYSTEM
            return Mouse.current!=null&&Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }
        static Vector2 MouseLook(){
#if ENABLE_INPUT_SYSTEM
            return Mouse.current==null?Vector2.zero:Mouse.current.delta.ReadValue()*.085f;
#else
            return new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));
#endif
        }

        void Start()
        {
            var root=transform.parent;
            actions=root.GetComponentsInChildren<RoomAction>(true);
            foreach(var a in actions){
                points[a.id]=a;
                if(a.kind=="hinge"){
                    Transform p=a.transform.parent;
                    doors.Add(new Door {id=a.id,pivot=p,closed=p.localRotation,box=p.GetComponentInChildren<BoxCollider>()});
                }
                if(a.id=="Pick_Crane")crane=a.transform.parent;
            }
            capsule=GetComponent<CharacterController>();
            if(!capsule)capsule=gameObject.AddComponent<CharacterController>();
            capsule.height=1.78f;capsule.radius=.26f;capsule.center=new Vector3(0,.89f,0);
            capsule.stepOffset=.094f;capsule.slopeLimit=43;capsule.skinWidth=.023f;capsule.minMoveDistance=0;
            Physics.SyncTransforms();
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=24;QualitySettings.pixelLightCount=4;
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.shadowCascades=2;
            Application.targetFrameRate=120;
            Shader.SetGlobalFloat("_RoomLights",0f);
            chinese=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Noto Sans CJK SC","PingFang SC","Arial"},20);
            if(projectionShader)projector=new RoomProjection(root,projectionShader);
            hasStarted=true;
            Jump(1);Capture(true);
            Tell("P 开投影　·　按 3 前往 B6 查看纸鹤",5);
            Debug.Log("ROOM307 READY   points="+actions.Length+"  doors="+doors.Count+"  renderer="+SystemInfo.graphicsDeviceName);
        }
        void Capture(bool enabledNow){
            captured=enabledNow;
            Cursor.lockState=captured?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!captured;
        }
        void OnApplicationFocus(bool value){if(!value&&hasStarted)Capture(false);}
        void OnDestroy(){projector?.Dispose();}
        void OnDisable(){if(hasStarted){Capture(false);Shader.SetGlobalFloat("_RoomLights",0f);}}
        void Tell(string t,float seconds=2.25f){hint=t;hintEnd=Time.unscaledTime+seconds;}
        void Place(Vector3 position,float h,float y,float x,bool walking){
            capsule.enabled=false;
            transform.position=position;
            eyes.transform.localPosition=new Vector3(0,h,0);
            yaw=y;pitch=x;UpdateEyes();
            if(walking)capsule.enabled=true;
            Physics.SyncTransforms();
        }
        void UpdateEyes(){
            transform.localRotation=Quaternion.Euler(0,yaw,0);
            eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        void Jump(int id){
            seated=null;page=null;focus=null;hintEnd=0;
            Vector3 pos=points["Start"].transform.position;pos.y=.01f;
            float y=-11.7f,p=3.55f;
            if(id==2){pos=new Vector3(3.55f,.01f,2.989f);y=-132.93f;p=8.6f;}
            if(id==3){pos=new Vector3(-1.195f,.01f,-3.97f);y=-53.28f;p=32.3f;}
            if(id==4){pos=points["Start_Corridor"].transform.position;pos.x+=.31f;pos.y=.01f;y=-90f;p=10.55f;}
            Place(pos,EyeHeight,y,p,true);
        }
        void Stand(){
            if(!seated)return;
            seated=null;Place(previous,EyeHeight,oldYaw,oldPitch,true);
        }
        RoomAction Aim()
        {
            Vector3 pos=eyes.transform.position,dir=eyes.transform.forward;
            RoomAction best=null;float score=float.MaxValue;
            foreach(RoomAction a in actions)
            {
                if(!a || a.kind=="portal" || a.kind=="spawn" || (a.kind=="seat"&&seated))continue;
                if(!a.isActiveAndEnabled && a.id!="Pick_Crane")continue;
                bool hinge=a.kind=="hinge";
                if(pos.x>4.24f&&!hinge)continue;
                Vector3 diff=a.Focus-pos;
                if(diff.x*diff.x+diff.z*diff.z>a.reach*a.reach)continue;
                float dot=Vector3.Dot(dir,diff.normalized);
                float limit=hinge?.789f:(a.kind=="seat"||a.id=="Read_Board"?.862f:.921f);
                if(dot<limit)continue;
                float rank=1-dot+.025f*diff.magnitude+(a.kind=="seat"?.044f:0)-(hinge?.042f:0);
                if(rank<score){score=rank;best=a;}
            }
            return best;
        }
        string Prompt(RoomAction point){
            if(!point)return seated?"起身":"";
            if(point.kind=="hinge")return (doors.Find(d=>d.id==point.id).opening?"关闭":"打开")+point.caption;
            if(point.kind=="seat")return "坐到 "+point.caption;
            if(point.id=="Use_Projector"&&projector!=null)return projector.on?"收起投影幕":"演示单摆";
            if(point.kind=="pickup")return held?"放回纸鹤":"拾起纸鹤";
            if(point.id.StartsWith("Use_Lamps"))return lit?"关闭照明":"打开照明";
            return "查看"+point.caption;
        }
        void Read(string title,Texture2D tex,int k=-1){panelTitle=title;page=tex;cell=k;}
        void Interact()
        {
            var a=focus;
            if(!a){if(seated)Stand();else Tell("走近目标，让准星对准它");return;}
            a.onUse?.Invoke();
            if(!a)return;
            if(a.kind=="seat"){
                previous=transform.position;oldYaw=yaw;oldPitch=pitch;seated=a;
                Vector3 pos=a.transform.position;pos.y=0;
                Place(pos,1.164f,a.transform.eulerAngles.y,9.5f,false);Tell("移动或按 Q 起身");return;
            }
            if(a.kind=="hinge"){
                Door d=doors.Find(v=>v.id==a.id);d.opening=!d.opening;return;
            }
            if(a.kind=="pickup"){
                held=!held;
                foreach(var item in crane.GetComponentsInChildren<MeshRenderer>())item.enabled=!held;
                Tell(held?"已拾起纸鹤，可在原处放回":"已放回纸鹤");return;
            }
            if(a.id.StartsWith("Use_Lamps")){
                lit=!lit;ceiling.intensity=lit?.92f:.18f;
                Shader.SetGlobalFloat("_RoomLights",lit?1f:0f);Tell(lit?"照明开启":"照明关闭");return;
            }
            switch(a.id){
                case "Use_Projector":projector?.Toggle();break;
                case "Read_Board":case "Read_Homework":Read(a.caption,board);break;
                case "Read_Notes":Read(a.caption,paper,8);break;
                case "Read_Timetable":Read(a.caption,paper,14);break;
                case "Read_Bulletin":Read("学习园地　·　值日安排",paper,13);break;
                case "Use_Shelves":Read("图书角　·　物理",paper,0);break;
                case "Use_Lectern":Read("讲台　·　课后作业",board);break;
                case "Look_Garden":Tell("16:47　·　教学楼西侧");break;
                default:Tell(a.caption+"　·　预留事件");break;
            }
        }
        void Update()
        {
            if(!hasStarted)return;
            if(page){if(Press(KeyCode.E)||Press(KeyCode.Escape)||Click())page=null;return;}
            if(Press(KeyCode.Escape)){Capture(!captured);return;}
            if(!captured){if(Click())Capture(true);return;}
            if(Press(KeyCode.H))hidden=!hidden;
            if(Press(KeyCode.F8))
            {
                string dest=System.IO.Path.Combine(Application.persistentDataPath,"Room307_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png");
                ScreenCapture.CaptureScreenshot(dest);
                Debug.Log("Room 307 screenshot: "+dest);
            }
            for(int i=0;i<4;i++)if(Press((KeyCode)((int)KeyCode.Alpha1+i)))Jump(i+1);
            if(Press(KeyCode.R))Jump(1);
            float dt=Mathf.Min(.08f,Time.deltaTime);
            if(projector!=null){
                if(Press(KeyCode.P)){points["Use_Projector"].onUse?.Invoke();projector.Toggle();}
                if(projector.on&&Press(KeyCode.L))projector.NextLength();
                projector.Tick(dt);
            }
            foreach(var d in doors)d.Update(this,dt);
            bool zoom=Zoom();
            Vector2 delta=MouseLook()*sensitivity*(zoom?.53f:1f);
            yaw+=delta.x;pitch=Mathf.Clamp(pitch-delta.y,-84,84);
            eyes.fieldOfView=Mathf.Lerp(eyes.fieldOfView,zoom?32f:57f,1-Mathf.Exp(-12*dt));
            UpdateEyes();
            var move=new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S));
            if(seated && (move.sqrMagnitude>0||Press(KeyCode.Q))){Stand();return;}
            if(!seated){
                Vector3 walk=Vector3.ClampMagnitude(transform.forward*move.y+transform.right*move.x,1f);
                Vector3 displacement=walk*speed*(KeyHeld(KeyCode.LeftShift)?1.53f:1f);
                capsule.Move((displacement+Vector3.down*1.2f)*dt);
                if(transform.position.y<-.4f)Jump(1);
            }
            focus=Aim();
            if(Press(KeyCode.E))Interact();
        }

        static void Panel(Rect r,float a=.74f){
            Color before=GUI.color;GUI.color=new Color(.035f,.088f,.123f,a);
            GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=before;
        }
        void Line(float x,float y,float w,float h,string t,bool bold=false){
            GUI.Label(new Rect(x,y,w,h),t,bold?heavy:label);
        }
        void OnGUI()
        {
            if(!hasStarted)return;
            if(label==null){
                label=new GUIStyle(GUI.skin.label);label.alignment=TextAnchor.MiddleCenter;
                label.normal.textColor=new Color(.917f,.96f,1f);if(chinese)label.font=chinese;
                heavy=new GUIStyle(label){fontStyle=FontStyle.Bold};
            }
            float s=Mathf.Clamp(Mathf.Min(Screen.width/1420f,Screen.height/840f),.64f,2.5f);
            var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            float w=Screen.width/s,h=Screen.height/s;
            label.fontSize=16;heavy.fontSize=20;
            if(page){
                Panel(new Rect(0,0,w,h),.91f);
                float ar=(float)page.width/page.height, ww=Mathf.Min(.88f*w,(h-169)*ar),hh=ww/ar;
                Rect crop=cell<0?new Rect(0,0,1,1):new Rect(cell%4*.25f,(3-cell/4)*.25f,.25f,.25f);
                GUI.DrawTextureWithTexCoords(new Rect((w-ww)*.5f,(h-hh)*.5f,ww,hh),page,crop);
                Line(0,(h-hh)*.5f-55,w,36,panelTitle,true);
                Line(0,(h+hh)*.5f+16,w,38,"E  /  Esc　返回教室");
            }else if(!captured){
                Panel(new Rect(0,0,w,h),.65f);Line(0,h*.5f-78,w,44,"307　·　课后",true);
                Line(0,h*.5f-29,w,40,"单击画面继续");
                if(Application.isEditor)Line(0,h*.5f+38,w,40,"在编辑器中按停止按钮结束试玩");
                else if(GUI.Button(new Rect(w*.5f-77,h*.5f+38,154,44),"Quit"))Application.Quit();
            }else if(!hidden){
                Panel(new Rect(23,22,206,44),.66f);
                Line(23,22,206,44,"307    /    "+(seated?seated.caption:transform.position.x>4.23f?"走廊":transform.position.z>2.45f?"讲台":"课后")+"    16:47");
                Panel(new Rect(w-385,22,362,44),.64f);Line(w-385,22,362,44,"1 后排　　2 讲台　　3 纸鹤　　4 走廊");
                float t0=focus?7:4;GUI.DrawTexture(new Rect((w-t0)*.5f,(h-t0)*.5f,t0,t0),Texture2D.whiteTexture);
                string act=Prompt(focus);
                if(act.Length>0){
                    float tw=Mathf.Max(140,label.CalcSize(new GUIContent(act)).x+80);
                    Panel(new Rect((w-tw)*.5f,h*.5f+28,tw,39));Line((w-tw)*.5f,h*.5f+28,tw,39,"E　 "+act);
                }
                if(projector!=null&&projector.on){
                    Panel(new Rect(w*.5f-285,78,570,40));Line(w*.5f-285,78,570,40,projector.Caption);
                }else if(Time.unscaledTime<hintEnd){Panel(new Rect(w*.5f-218,87,436,41));Line(w*.5f-218,87,436,41,hint);}
                Panel(new Rect(w*.5f-302,h-68,604,42),.69f);
                Line(w*.5f-302,h-68,604,42,"WASD 移动　　 鼠标环视　　 E 互动　　 P 投影　　 H 隐藏界面　　 Esc 暂停");
            }
            GUI.matrix=old;
        }
    }
}
