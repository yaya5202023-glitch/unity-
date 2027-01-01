using System;
using System.IO;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
namespace Weijing.AfterClass
{
    #if UNITY_EDITOR
    public sealed partial class SchoolChapter
    {
        [MenuItem("After Class/Test exam in Play Mode",true)]
        static bool ExamAllowed()=>Allowed();
        [MenuItem("After Class/Test exam in Play Mode")]
        static void TestExamMenu(){
            UnityEngine.Object.FindAnyObjectByType<SchoolChapter>().CheckExam(Path.GetFullPath("Temp/ExamChecks"));
        }
        public void CheckExam(string folder){
            if(!Allowed())throw new InvalidOperationException("Start from the title.");
            Directory.CreateDirectory(folder);checking=true;shotDir=folder;volume=0;court.volume=pages.volume=0;
            StartCoroutine(CrossTest());
        }
        IEnumerator CrossTest(){
            timer=elapsed=3.4f;yield return Snap("title");
            sim.p=new Walker{f=4,x=7.8f,y=.29f,yaw=-1.59f,pitch=-.13f};eye=1.59f;mode=ScreenMode.Walk;
            Sync();Check(aim==sim.exit,"roof door");
            Use();Check(mode==ScreenMode.Crossing,"crossing");
            timer=1.4f;Sync();yield return Snap("door");
            timer=2;var hall=CrossToExam(true);
            hall.CheckRun(shotDir);
        }
    }
    #endif
    public sealed partial class ExamHall
    {
        string qaPath;
        void AssertQA(bool ok,string name){
            File.AppendAllText(Path.Combine(qaPath,"test.log"),(ok?"OK":"FAILED")+" "+name+"\n");
            if(!ok){
                File.WriteAllText(Path.Combine(qaPath,"result.txt"),"FAILED / "+name);
                Debug.LogError("Exam QA failed / "+name);
#if !UNITY_EDITOR
                Application.Quit(1);
#endif
                throw new Exception("Exam QA failed / "+name);
            }
        }
        internal void CheckRun(string folder){
            #if !UNITY_EDITOR
            var args=Environment.GetCommandLineArgs();
            int arg=Array.IndexOf(args,"-exam-qa-output");
            if(arg>=0&&arg+1<args.Length)folder=Path.GetFullPath(args[arg+1]);
            else folder=Path.Combine(Application.persistentDataPath,"ExamChecks092");
            #endif
            Application.runInBackground=true;Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"result.txt"),"RUNNING");
            qaPath=folder;File.WriteAllText(Path.Combine(folder,"test.log"),"Exam QA "+Screen.width+" x "+Screen.height+"\n");
            StartCoroutine(ProbeHall());
        }
        IEnumerator TakeShot(string file){
            LightField();yield return null;yield return new WaitForEndOfFrame();
            #if UNITY_EDITOR
            // Allow the GPU programs requested by the new view to replace the editor's cyan stand-ins.
            for(int wait=0;ShaderUtil.anythingCompiling&&wait<240;wait++)yield return null;
            yield return null;yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture(Screen.width<1050?2:1);
            #else
            // A hidden player can have no swapchain image. Render the real two
            // cameras explicitly when testing offscreen. IMGUI is checked in Play mode.
            if(file!="hall"&&file!="rain"&&file!="architecture"&&file!="bolt"&&file!="desks"&&file!="white"&&file!="arrival"&&file!="rifle-inspect"&&file!="ads"&&file!="reload"&&file!="pump"&&file!="desk-return")yield break;
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            var oldRT=RenderTexture.active;var original=cam.targetTexture;var hands=sight.targetTexture;
            try{
                cam.targetTexture=target;
                cam.Render();
                if(sight.enabled){sight.targetTexture=target;sight.Render();}
                RenderTexture.active=target;image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                image.Apply(false,false);
            }finally{
                cam.targetTexture=original;sight.targetTexture=hands;
                RenderTexture.active=oldRT;RenderTexture.ReleaseTemporary(target);
            }
            if(file=="rain"){
                float range=0,min=1;
                for(int y=20;y<image.height;y+=37)for(int x=10;x<image.width;x+=39){
                    float lum=image.GetPixel(x,y).grayscale;
                    min=Mathf.Min(lum,min);range=Mathf.Max(lum,range);
                }
                AssertQA(range-min>.12f&&optics.shader.isSupported,"visible rendered frame on both player cameras");
            }
            #endif
            try{File.WriteAllBytes(Path.Combine(qaPath,file+".png"),image.EncodeToPNG());}finally{Destroy(image);}
        }
        void Stand(float x,float z,float look,float down){
            body.enabled=false;body.transform.position=V(x,.035f,z);body.enabled=true;
            Advance();yaw=look;tilt=down;intro=talk=0;Frame();Physics.SyncTransforms();Pose();LightField();
        }
        IEnumerator CheckVisitors(){
            data=new Sheet{seed=9173,armed=true};Spawn(false);
            Bay VisitSeat(int pair,bool optional=true){
                int id=2*pair;
                if((ExamRules.Witness(id,data.seed)<0)!=optional)id++;
                var room=Find(id);
                Stand(6.23f*room.side,Span*id+2.60f,136*room.side,15);
                AnimateMemories();UseRoom(true);return room;
            }
            AssertQA(data.metAt[0]==0&&ObjectPlace(0)=="未找到","streamed rooms reveal no notebook locations");
            var peer=VisitSeat(0);
            AssertQA(peer.visitor==Peer&&conversation==peer&&health==96,"peer starts once");
            yield return TakeShot("peer");
            AnswerVisitor(false,true);UseRoom(true);
            AssertQA(conversation==peer&&health==96,"no repeat charge for the same voice");
            AnswerVisitor(false);
            AssertQA(peer.spirit.gameObject.activeSelf&&data.freed==0,"optional memory is not a main objective");
            var waiting=VisitSeat(0,false);
            AssertQA(waiting.tint==0&&health==94,"blue witness still needs an object");
            UseRoom(true);AssertQA(health==94,"no repeat charge for a hint");
            long spokenRoom=waiting.id;
            string stamp="在 "+(2701+spokenRoom)+" 见过她";
            AssertQA(ObjectPlace(0)==stamp&&data.metAt[0]==spokenRoom+1,"notebook records the actual room");
            yield return TakeShot("blue");
            showID=true;bagPage=0;yield return TakeShot("met");showID=false;
            var fake=VisitSeat(1);
            AssertQA(fake.visitor==Forgery&&conversation==fake&&!testimony.Contains((2701+fake.id)+" 考场"),"false room number");
            yield return TakeShot("dispute");
            string before=JsonUtility.ToJson(data);
            AnswerVisitor(false);AssertQA(health==58&&data.unmasked.Count==0,"believing a forgery costs 32");
            data=JsonUtility.FromJson<Sheet>(before);Spawn(false);fake=VisitSeat(1);
            AssertQA(ObjectPlace(0)==stamp,"meeting room survives a save round trip");
            AnswerVisitor(true);
            long roomId=fake.id;
            int slot=(int)(roomId%RadiusSlots);
            var extra=echoes[slot+RadiusSlots];
            AssertQA(extra.id==roomId&&extra.extra&&echoes[slot].id==roomId&&health==100,"revealing keeps both enemies and does not charge twice");
            for(int i=0;i<32;i++)UpdateEcho(extra);
            yield return TakeShot("reveal");
            Stand(0,Span*19+1,0,0);Stand(0,Span*roomId+1,0,0);
            AssertQA(extra.id==roomId&&!Find(roomId).spirit.gameObject.activeSelf,"revealed enemy persists across pool reuse");
            AssertQA(ObjectPlace(0)==stamp,"recycled bays do not rewrite the notebook");
            Stand(6.23f*Find(roomId).side,Span*roomId+2.60f,136*fake.side,15);
            for(int i=0;i<32;i++)UpdateEcho(extra);
            var originPoint=cam.transform.position;
            Trace(originPoint,(extra.pivot.position-originPoint).normalized,200,true);
            AssertQA(data.defeated.Contains(roomId)&&!data.absent.Contains(roomId),"dispelled forgery does not remove normal occupant");
            var pink=VisitSeat(2);
            AssertQA(conversation==pink&&pink.visitor==Margin&&pink.tint==2,"pink visitor reachable");
            yield return TakeShot("pink");
            AnswerVisitor(false);
            AssertQA(data.pinkClue&&!data.seatTag&&!data.secondVisit&&data.freed==0&&!RestartSheet().secondVisit,"first visit clue only");
            var saved=JsonUtility.FromJson<Sheet>(JsonUtility.ToJson(data));
            AssertQA(saved.pinkClue&&saved.defeated.Contains(roomId)&&saved.settled.Count==3,"visitor save round trip");
            data.finished=true;data=RestartSheet();data.seed=9173;data.armed=true;Spawn(false);
            AssertQA(data.metAt[0]==0&&data.asked==0,"new run starts with an unmarked notebook");
            pink=VisitSeat(2);AnswerVisitor(false);
            AssertQA(data.seatTag&&data.secondVisit&&data.freed==0&&!Finishable,"repeat visit optional blank seat tag");
            ShowPass();showID=true;yield return TakeShot("tag");showID=false;
            int nextPink=6;
            while(nextPink<12&&(Visitor(nextPink,data.seed)!=Margin||ExamRules.Witness(nextPink,data.seed)>=0))nextPink++;
            AssertQA(nextPink<12&&!Find(nextPink).spirit.gameObject.activeSelf,"no duplicate pink item after collection");
            data=JsonUtility.FromJson<Sheet>(JsonUtility.ToJson(data));Spawn(false);
            AssertQA(data.seatTag&&data.secondVisit&&!Find(nextPink).spirit.gameObject.activeSelf,"seat tag stays collected on reload");
        }
        void CheckRoomUpdates(){
            var room=Find(0);
            var rotation=cam.transform.rotation;
            try{
                cam.transform.rotation=Quaternion.Euler(-82,0,0);
                AssertQA(!HallReflection.CanSeeFloor(cam),"ceiling view can skip the mirror");
                cam.transform.rotation=Quaternion.Euler(-6,42,16);
                AssertQA(HallReflection.CanSeeFloor(cam),"rolled view keeps visible floor reflections");
            }finally{cam.transform.rotation=rotation;}
            float left=ExamRules.WindowSide(1,1,-1,Span-.001f,Span);
            float right=ExamRules.WindowSide(1,-1,-1,.001f,Span);
            AssertQA(Mathf.Abs(left-right)<.002f&&ExamRules.WindowSide(1,-1,1,6,Span)==-1,
                "rain changes sides continuously across a doorway");
            UpdateRoomLights(room,3,1,0);
            AssertQA(!room.window.enabled&&!room.boardLamp.enabled&&!room.spots[0].enabled,
                "far light band disables room sources");
            UpdateRoomLights(room,2,1,0);
            AssertQA(!room.boardLamp.enabled&&room.spots[0].enabled&&room.spots[0].shadows==LightShadows.None,
                "approach restores tubes without shadows");
            UpdateRoomLights(room,1,.5f,.8f);
            AssertQA(room.window.enabled&&Mathf.Abs(room.window.intensity-4.2f)<.001f&&
                Mathf.Abs(room.boardLamp.intensity-.82f)<.001f,"storm and circuit have separate intensities");
            UpdateRoomLights(room,1,.5f,0);
            AssertQA(Mathf.Abs(room.window.intensity-1.24f)<.001f&&Mathf.Abs(room.boardLamp.intensity-.82f)<.001f,
                "lightning can subside during a brownout");
            LightField();
            AssertQA(room.spots[0].shadows==LightShadows.Soft&&room.spots[1].shadows==LightShadows.None&&
                Mathf.Abs(room.boardLamp.intensity-1.64f)<.001f,"return restores near shadows and luminance");
        }
        IEnumerator ProbeHall(){
            string prior=PlayerPrefs.GetString(PreviousKey,"");string combatBookmark=PlayerPrefs.GetString(CombatKey,"");
            string old=PlayerPrefs.GetString(SaveKey,"");string first=PlayerPrefs.GetString("Weijing.AfterClass.C1.v3","");
            t=4.325f;dt=.01667f;skip=intro=0;talk=0;Frame();Pose();Threats();AnimateRooms();
            AssertQA(cam&&body&&sight&&Find(0).clock.gameObject.activeInHierarchy,"start at 2701");
            AssertQA(white.shader.isSupported&&letters.shader.isSupported,"surface and lettering shaders");
            AssertQA(foleyReady&&library["glass"]!=library["bell"]&&library["Stone0"]!=library["Wood0"]
                    &&library["Corridor"].length>library["Classroom"].length,"15 Foley clips, two floor materials, two room tails");
            AssertQA(echoes[0].type==Encounter.Patrol&&echoes[1].type==Encounter.Book
                &&echoes[2].keeper&&echoes[3].type==Encounter.Page,"teaching sequence");
            AssertQA(echoes[1].asleep&&echoes[3].asleep&&boundBook!=looseSheet,"two distinct disguises");
            AssertQA(Encounter.Wood(-1,-4,1.68f)&&Encounter.Wood(1,4,1.68f)&&!Encounter.Wood(1,4,2.4f)
                &&!Encounter.Wood(-1,4,1.6f),"platform footprint on both sides");
            AssertQA(ExamRules.Carry(new[]{"bagP02","pen","bagP40"},null)==7,"first chapter bag mapping");
            AssertQA(detailedRifle&&rifleBody.vertexCount==14598&&rifleMag.vertexCount==924,"FBX parts loaded");
            foreach(var layout in layouts){
                var bounds=layout.bounds;
                AssertQA(bounds.min.z>-.11f&&bounds.max.z<12.11f&&bounds.size.x<13.41f,"all fittings in own bay "+layout.name);
            }
            CheckRoomUpdates();
            AssertQA(Find(0).boardLamp.enabled&&!Find(4).boardLamp.enabled,"only nearby chalkboards cast light");
            AssertQA(RenderSettings.ambientLight.maxColorComponent==0&&RenderSettings.reflectionIntensity==0,"no global ambient or reflection probe light");
            AssertQA(interior.shader.isSupported&&Find(0).activeShell!=null&&Find(0).lastLevel>0,"night paint and bay circuit");
            AssertQA(!UsesMist(3)&&!UsesMist(4)&&UsesMist(1)&&UsesMist(2)&&FogWeight(.16f)>.99f&&FogWeight(.53f)==0,"no inventory pickup / speech flash");
            AssertQA(MistBetween(0,1)&&MistBetween(2,0)&&!MistBetween(1,4)&&!MistBetween(4,0)&&!MistBetween(3,2),"mist restricted to menus");
            AssertQA(!mistGrade.schoolFilm&&LocalMist.MaxOpacity<=.16f,"exam exposure independent of school");
            foreach(var glove in gloves)AssertQA(glove!=null&&glove.vertexCount>3000&&glove.triangles.Length>20000,"smooth glove surface");
            AssertQA(paintShader&&paintShader.isSupported&&roomShader&&roomShader.isSupported,"night materials");
            AssertQA(optics.shader.isSupported&&rainGlass.shader.isSupported&&floorFinish.shader.isSupported,"storm glass and wet stone");
            AssertQA(Physics.Raycast(V(0,1.6f,5),Vector3.left,3,WorldMask),"window blocks passage");
            AssertQA(Physics.Raycast(V(0,1.6f,Span+9.52f),Vector3.left,3,WorldMask),"sealed back door blocks passage");
            AssertQA(!Physics.Raycast(V(0,1.6f,Span+2.48f),Vector3.left,3.2f,WorldMask),"front entrance stays accessible");
            yield return TakeShot("hall");
            AssertQA(!data.armed&&rifleTable.gameObject.activeInHierarchy,"rifle pickup present");
            Stand(.61f,1.65f,33,18);UseRoom(true);
            AssertQA(data.armed&&view.gameObject.activeInHierarchy&&rifleTable.gameObject.activeSelf&&!tableWeapon.gameObject.activeSelf,"pickup leaves desk in place");
            skip=0;triggerGuard=false;
            yaw=0;Stand(0,1.6f,0,0);yield return TakeShot("rifle");
            AssertQA(Vector3.Dot(view.forward,cam.transform.up)<-.23f&&view.localPosition.x>.12f,"idle muzzle lowered and clear of centre");
            run=1;Pose();AssertQA(Vector3.Dot(view.forward,cam.transform.up)<-.45f,"sprint lowers weapon");
            run=0;wall=1;Pose();AssertQA(Vector3.Dot(view.forward,cam.transform.up)<-.62f,"wall tuck");wall=0;Pose();
            AssertQA(Kind(1)%2==Kind(2)%2&&Kind(0)%2!=Kind(1)%2,"asymmetric first classroom sides");
            float oldTime=t;
            Stand(.58f,2.24f,-14,4);yield return TakeShot("rain");
            Stand(-1.02f,4.04f,-58,1);yield return TakeShot("glass");
            Stand(.10f,12.94f,5,3);yield return TakeShot("second");
            Stand(.10f,12.94f,5,3);quiet=true;view.gameObject.SetActive(false);yield return TakeShot("architecture");
            quiet=false;view.gameObject.SetActive(true);
            Stand(.58f,2.24f,-14,4);t=nextBolt+.08f;yield return TakeShot("bolt");
            AssertQA(flashSky>.8f,"luminous pulse");
            data.steady=true;LightField();AssertQA(flashSky==0,"stable lights suppress lightning");data.steady=false;
            t=oldTime;ResetWeather();Stand(0,1.6f,0,0);
            inspect=1;Pose();yield return TakeShot("rifle-inspect");inspect=0;
            AssertQA(actor!=null&&leftSleeve.vertexCount>800&&rightSleeve.vertexCount>800,"Xing V5.4 and both original sleeves");
            Stand(0,1.06f,0,82);yield return TakeShot("xing");
            duck=1;Stand(0,1.06f,0,79);yield return TakeShot("crouch");duck=0;
            Stand(0,1.06f,0,25);ShowPass();showID=true;yield return TakeShot("student");showID=false;
            Stand(-1.21f,.95f,36,4);yield return TakeShot("doorway");
            Stand(3.44f,2.32f,51,5.1f);yield return TakeShot("desks");
            Stand(1.27f,2.8f,91,-3f);yield return TakeShot("dial");
            Stand(0,1.6f,0,0);var echo=echoes[0];
            var e=Quaternion.LookRotation(echo.eye.position-cam.transform.position).eulerAngles;
            yaw=e.y;tilt=Mathf.DeltaAngle(0,e.x);ads=1;Frame();Pose();yield return TakeShot("ads");
            AssertQA(Vector3.Dot(view.forward,cam.transform.forward)>.999f&&Mathf.Abs(view.localPosition.y+models[0].optic)<.0001f,"sight aligns with camera");

            Fire();AssertQA(data.rounds==27&&data.hits>0&&recoil.x>0&&data.kills==1,"ADS sight line, critical hit, cartridge, recoil");
            yield return TakeShot("first-shot");
            for(int i=0;i<30;i++)HandsTick();ads=0;Frame();BeginLoad();
            for(int i=0;i<37;i++)HandsTick();Pose();yield return TakeShot("reload");
            AssertQA(data.rounds==27,"no ammunition created before magazine seats");
            for(int i=0;i<84;i++)HandsTick();
            AssertQA(data.rounds==28&&data.reserve==41&&!busy,"magazine conservation");
            ChangeWeapon(1);for(int i=0;i<34;i++)HandsTick();
            AssertQA(Pump&&!busy,"weapon switch");
            Particles();Stand(.16f,12.71f,-6.45f,3.35f);Threats();AnimateRooms();yield return TakeShot("pump");
            Stand(-3.23f,14.57f,-52,4.1f);yield return TakeShot("room");
            Stand(0,18.25f,0,0);Fire();for(int i=0;i<83;i++)HandsTick();
            AssertQA(Loaded==5&&pumped&&pumpTime==0,"pump cycle and spent shell");
            BeginLoad();for(int i=0;i<50;i++)HandsTick();
            AssertQA(Loaded==6&&Stock==5&&!busy,"per-shell reload");
            ClearFX();prompt="";Stand(.1f,25.42f,3.2f,2.88f);Threats();AnimateRooms();yield return TakeShot("keeper");
            torch=true;yield return TakeShot("light");torch=false;
            inspect=1;Pose();yield return TakeShot("inspect");inspect=0;
            Stand(0,1.21f,0,0);
            int dent=holeIx;
            AssertQA(!Trace(cam.transform.position,Vector3.left,40,true)&&holeIx==dent+1&&holes[dent%holes.Length].gameObject.activeSelf,"wall stops ray and leaves a mark");
            for(int i=0;i<3;i++){
                int s=Find(i).side;Stand(.1f*s,Span*i+2.6f,90*s,0);
                var target=Find(i).clock.position;
                AssertQA(Trace(cam.transform.position,(target-cam.transform.position).normalized,30,true)&&!Find(i).clock.gameObject.activeSelf,"clock "+i);
            }
            AssertQA(data.stamps==3&&!Finishable,"clocks slow enemies without ending the chapter");
            int ammo=0;while(ammo<4&&!ExamRules.Ammo(ammo,data.seed))ammo++;
            AssertQA(ammo<4,"sparse supplies");
            Stand(5.05f*Find(ammo).side,Span*ammo+2.26f,180,27);UseRoom(true);
            AssertQA(data.taken.Contains(ammo)&&data.box==8,"supply cache");
            Stand(-5.65f,Span+2.23f,180,31);health=42;UseRoom(true);
            AssertQA(health==78&&data.drinks.Contains(1),"single use soda");
            health=100;
            Stand(-4.41f,Span+1.95f,0,13);
            Threats();AssertQA(!echoes[1].asleep&&data.roused.Contains(1),"room 2702 ambush");
            var book=echoes[1];
            for(int k=0;k<36;k++)UpdateEcho(book);
            AssertQA(book.pivot.localScale.x>.99f,"book rises before first attack");
            yield return TakeShot("book");
            book.aim=Vector3.back*4.1f;
            BeginRush(book,book.pivot.position);
            AssertQA(book.travel.magnitude>0&&book.travel.magnitude<2.6f,"front wall limits book rush");
            for(int k=0;k<6;k++)UpdateEcho(book);
            Vector3 stopped=book.pivot.position;
            BreakAttack(book,2.5f);
            UpdateEcho(book);
            AssertQA(book.touched&&(book.pivot.position-stopped).magnitude<.22f,"interrupted charge returns without snapping");
            for(int k=0;k<51;k++)UpdateEcho(book);
            AssertQA(book.flight==0&&book.stun>0,"clock stops a rushing book");
            Stand(-5.30f,3*Span+3.27f,-97,37);
            var page=echoes[3];
            var lookAtPage=(page.disguise.position+Vector3.up*.02f-cam.transform.position).normalized;
            AssertQA(DecoyDistance(page,cam.transform.position,lookAtPage)<3.1f
                     &&DecoyDistance(page,cam.transform.position,Vector3.left)>49,"aim hits the paper, not air");
            UseRoom(true);AssertQA(!page.asleep&&data.roused.Contains(3),"pick up the answer card at a distance");
            grace=0;tilt=0;yaw=-97;Frame();
            for(int k=0;k<54;k++)UpdateEcho(page);
            page.charge=.93f;page.locked=true;UpdateEcho(page);
            AssertQA(!page.locked&&page.charge<=.46f,"direct gaze cancels telegraph");
            AssertQA(!Array.Exists(darts,d=>d.life>0),"no dart while observed");
            yield return TakeShot("page");
            yaw=90;Frame();
            for(int k=0;k<112;k++)UpdateEcho(page);
            AssertQA(Array.Exists(darts,d=>d.life>0),"sheet fires after looking away");
            ClearThreats();SpawnTargets();
            AssertQA(!echoes[1].asleep&&!echoes[3].asleep,"pool reuse does not repeat a reveal");
            grace=3.3f;

            for(int i=0;i<6;i+=2){
                var room=Find(i);
                Stand(8.78f*room.side,Span*i+2.24f,180,30);
                UseRoom(true);AssertQA(readingNote&&openPage==i/2,"note "+i);
                AssertQA(!puttingAway&&LetterWeight==1&&Overlay==4,"physical note in hand");
                if(i==0){
                    AssertQA(health==97,"reading the first note costs three");
                    yield return TakeShot("letter");
                }
                CloseNote();
                int j=room.witness>=0?i:i+1;room=Find(j);
                Stand(5.82f*room.side,Span*j+1.95f,90*room.side,14);
                AnimateMemories();
                if(i==0){
                    AssertQA(room.tint==1,"ready to return shows gold mist");
                    yield return TakeShot("mist");
                }
                UseRoom(true);
                AssertQA(ExamRules.Count(data.freed)==i/2+1,"return "+i);
                AssertQA(room.tint==5&&room.spirit.gameObject.activeSelf,"white spirit "+i);
                AssertQA(room.returned.gameObject.activeSelf&&room.returned.sharedMesh==deposits[i/2]&&room.motto.text==InChalk[i/2],"physical keepsake and writing "+i);
                if(i==0){
                    Resolve(room);AssertQA(data.freed==1&&data.returnedAt.Count==1,"duplicate return ignored");
                    yield return TakeShot("white");
                    prompt="";talk=lossFade=0;Stand(8.66f*room.side,Span*j+2.09f,173*room.side,34);
                    yield return TakeShot("desk-return");
                }
            }
            AssertQA(Finishable&&waitingInHall&&data.reply&&finishTime==0&&data.returnedAt.Count==3,"three unique returns; no forced camera encounter");
            var where=apparition.position;
            BeginFinale();
            AssertQA(where==apparition.position&&apparition.parent==transform&&(where-Position).sqrMagnitude>18,"single distant visitor in the world");
            prompt="";lossFade=0;Stand(0,where.z-4.72f,0,0);grace=5;
            for(int j=0;j<90;j++){t+=dt;FollowVisitor();}
            AssertQA(waitingInHall&&finishTime==0,"distant visitor leaves controls active");
            yield return TakeShot("arrival");
            Stand(0,apparition.position.z-2.27f,0,0);FollowVisitor();
            AssertQA(!waitingInHall&&finishTime>0,"nearby visitor starts one transition");
            for(int n=0;n<112;n++)Finale(1f/30);
            yield return TakeShot("visitor");
            for(int n=0;n<100&&finishTime>0;n++)Finale(1f/30);
            AssertQA(ending&&data.finished,"chapter III opening");yield return TakeShot("ending");ContinueHall();
            prompt="";Stand(0,1.1f,0,0);
            for(int i=0;i<991;i++){body.Move(V(0,-.045f,.081f));Advance();}
            AssertQA(here>=6&&Position.x<.1f,"unbroken 80 metre centreline");
            for(int i=0;i<70;i++){Stand(0,Z(here+1)+1,0,0);}
            AssertQA(here>=76&&origin>=64&&Mathf.Abs(localZ-1)<.01f,"stream past two precision shifts");
            Threats();AnimateRooms();yield return TakeShot("far");
            for(long i=here;i>0;i--)Stand(0,Z(here-1)+1,0,0);
            AssertQA(here==0&&entrance.activeSelf&&!Find(0).clock.gameObject.activeSelf&&!Find(0).cache.gameObject.activeSelf&&echoes[0].id!=0,"backtrack without resetting state");
            var restored=JsonUtility.FromJson<Sheet>(JsonUtility.ToJson(data));
            foreach(long id in data.returnedAt)
                AssertQA(Find(id).returned.gameObject.activeSelf&&Find(id).motto.text==InChalk[Find(id).witness],"return survives recycled room "+id);
            float beforeReading=health;int seen=data.clues;
            bagPage=0;noteIndex=0;TurnIndex(1);BrowseNote(-1);
            AssertQA(noteIndex==2&&bagPage==1&&seen==data.clues&&beforeReading==health,"review wraps, costs nothing, and preserves clues");
            bagPage=0;
            AssertQA(restored.returnedAt.Count==3,"rescued NPC room keys in temporary save");
            var marked=data;
            data=restored;data.metAt=null;ReadyVisitors();
            AssertQA(data.metAt.Length==3&&ObjectPlace(0)=="留在 "+(2701+data.returnedAt[0])+" 考场",
                "legacy bookmark preserves the real return location");
            data=new Sheet{seed=9173,asked=1,metAt=new long[]{-1,0,0}};
            ReadyVisitors();
            AssertQA(data.metAt[0]==0&&ObjectPlace(0)=="未找到","invalid meeting marks never invent a room");
            data=marked;
            AssertQA(restored.finished&&restored.taken.Contains(ammo)&&restored.reply&&restored.freed==7&&restored.stamps==3&&restored.absent.Contains(0)&&restored.roused.Contains(1)&&restored.roused.Contains(3)&&restored.motion==2,"save round trip");
            grace=0;Damage(V(0,0,12));AssertQA(health==77,"stability");
            for(int j=0;j<4;j++){grace=0;Damage(V(0,0,12));}
            AssertQA(failed,"knockout");Spawn(true);AssertQA(!failed&&health==100,"retry");
            Pause(true);yield return TakeShot("pause");controls=true;yield return TakeShot("controls");controls=false;settings=true;yield return TakeShot("settings");Pause(false);
            showID=true;yield return TakeShot("bag");bagPage=1;yield return TakeShot("pages");bagPage=2;yield return TakeShot("record");showID=false;bagPage=0;
            AssertQA(wave.Count>=15&&wave.ContainsKey("HUD_理智波形")&&wave.ContainsKey("薄雾")&&rain&&library["Storm"].length>3,"waveform assets and rain foley");
            var actual=data;
            foreach(int hz in new[]{30,60,90,120,144,165}){
                data=new Sheet{armed=true,seed=9173};ResetHands();dt=1f/hz;skip=0;
                Stand(0,1.04f,-90,8);
                for(int frame=0;frame<hz;frame++){HandsTick();Trigger(frame==0,true);FireIfReady();}
                AssertQA(data.shots==11&&data.rounds==17,"sustained fire at "+hz+" fps");
                data.single=true;ResetHands();
                for(int frame=0;frame<hz;frame++){HandsTick();Trigger(frame==0,true);FireIfReady();}
                AssertQA(data.shots==12&&data.rounds==16,"semi-auto latch at "+hz+" fps");
                data.rounds=0;data.reserve=9;ResetHands();BeginLoad();
                for(int frame=0;frame<hz*2.2f;frame++)HandsTick();
                AssertQA(Loaded==9&&Stock==0&&!busy,"low reserve, no duplicates at "+hz+" fps");
                data.slot=1;data.shells=1;data.box=5;ResetHands();BeginLoad();
                for(int frame=0;frame<hz*.51f;frame++)HandsTick();
                Trigger(true,true);FireIfReady();
                AssertQA(!busy&&Loaded==1&&Stock==4,"interrupt per-shell load at "+hz+" fps");
            }
            data=actual;
            dt=1f/60;
            yield return CheckVisitors();
            data=actual;
            AssertQA(combatBookmark==PlayerPrefs.GetString(CombatKey,"")&&prior==PlayerPrefs.GetString(PreviousKey,"")&&old==PlayerPrefs.GetString(SaveKey,"")&&first==PlayerPrefs.GetString("Weijing.AfterClass.C1.v3",""),"untouched bookmarks");
            string result="PASS / "+Screen.width+" x "+Screen.height+" / "+data.furthest+" segments / "+(data.furthest*12)+"m";
            File.WriteAllText(Path.Combine(qaPath,"result.txt"),result);Debug.Log(result);Exit();
#if UNITY_EDITOR
            EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}

