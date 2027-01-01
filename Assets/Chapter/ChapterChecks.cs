#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        // Play-mode checks run only from the title. No save is read into the test
        // walker and the autosave hook is suppressed until play mode exits.
        bool checking;
        string shotDir;
        int nShots;
        const string CheckMenu="After Class/Test chapter in Play Mode";
        [MenuItem(CheckMenu,true)]
        static bool Allowed(){
            var x=UnityEngine.Object.FindAnyObjectByType<SchoolChapter>();
            return Application.isPlaying&&x&&x.ready&&!x.checking&&x.mode==ScreenMode.Title;
        }
        [MenuItem(CheckMenu)]
        static void TestChapter(){
            var x=UnityEngine.Object.FindAnyObjectByType<SchoolChapter>();
            x.RunChecks(Path.GetFullPath("Temp/ChapterChecks"));
        }
        public void RunChecks(string directory){
            if(!Allowed())throw new InvalidOperationException("Open the title in Play Mode.");
            Directory.CreateDirectory(directory);
            checking=true;shotDir=directory;
            volume=0;court.volume=pages.volume=0;
            StartCoroutine(CheckChapter());
        }
        static void Check(bool ok,string what){
            if(!ok)throw new Exception("After Class check failed: "+what);
        }
        Note FindNote(string id)=>Array.Find(data.notes,n=>n.id==id);
        readonly Dictionary<Note,Walker> viewPoints=new Dictionary<Note,Walker>();
        int mapped;
        void MapChapter(){
            // Follow the actual movement and stair code. Offset the grid so the
            // sign test at the half landing never coincides with a sample.
            const float h=.14f;
            foreach(var door in data.doors){door.goal=door.k=1;}
            var start=(Mathf.RoundToInt(Pos.x/h),Mathf.FloorToInt(Pos.y/h),Pos.f);
            var queue=new Queue<(int x,int y,int floor)>();
            var found=new HashSet<(int,int,int)>();
            queue.Enqueue(start);found.Add(start);
            var points=new List<Walker>();
            var steps=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            while(queue.Count>0){
                var p=queue.Dequeue();float x=h*p.x,y=h*(p.y+.5f);
                points.Add(new Walker{x=x,y=y,f=p.floor});
                foreach(var step in steps){
                    int u=p.x+step.x,v=p.y+step.y;
                    int f=p.floor+(x>=12.18f&&((v<0)!=(p.y<0))?(v<0?-1:1):0);
                    if(found.Contains((u,v,f)))continue;
                    Pos.x=x;Pos.y=y;Pos.f=p.floor;
                    sim.Move(step.x*h,step.y*h);
                    if(Pos.f!=f||Mathf.Abs(Pos.x-u*h)>.0001f||Mathf.Abs(Pos.y-(v+.5f)*h)>.0001f)continue;
                    found.Add((u,v,f));queue.Enqueue((u,v,f));
                }
            }
            mapped=points.Count;
            var report=new List<string>();
            mode=ScreenMode.Walk;
            foreach(var n in data.notes.Concat(new[]{sim.exit})){
                float bestView=1000;
                var target=new Vector3(n.x,n.z,n.y);
                foreach(var pt in points){
                    float dx=n.x-pt.x,dy=n.y-pt.y;
                    if(Mathf.Abs(dx)>2.35f||Mathf.Abs(dy)>2.35f)continue;
                    sim.p=pt;
                    if(n==sim.exit?pt.f!=4:!sim.Visible(n))continue;
                    float d=Mathf.Sqrt(dx*dx+dy*dy);
                    if(d<.2f)continue;
                    var from=new Vector3(pt.x,sim.Height+eye,pt.y);
                    if((target-from).sqrMagnitude>2.37f*2.37f)continue;
                    float merit=Mathf.Abs(d-1.19f);
                    if(n.x>12||n.x< -3)merit+=2*Mathf.Abs(dy);
                    if(n.id=="P40"||n.id=="P13")merit+=2*Mathf.Abs(dx)+(dy<0?0:1);
                    if(merit>=bestView)continue;
                    eyes.transform.SetPositionAndRotation(from,Quaternion.LookRotation(target-from));
                    FindFocus();if(aim!=n)continue;
                    bestView=merit;
                    viewPoints[n]=new Walker{f=pt.f,x=pt.x,y=pt.y,yaw=Mathf.Atan2(dx,dy),pitch=Mathf.Atan2(target.y-from.y,d)};
                }
                Check(viewPoints.ContainsKey(n),"unreachable "+n.id);
                sim.p=viewPoints[n];Sync();Check(aim==n&&sim.Valid(Pos.x,Pos.y),"focus "+n.id);
                if(n!=sim.exit)Check(stage.Item(n,true)!=null,"missing on site "+n.id);
                report.Add((n.id??"roof")+"  "+Pos.f+"  "+Pos.x.ToString("F2")+"  "+Pos.y.ToString("F2"));
            }
            File.WriteAllLines(Path.Combine(shotDir,"viewpoints.txt"),report);
        }
        void Visit(string id,bool journalEntry=false){
            if(reading!=null){Unbind();reading=null;}
            var n=FindNote(id);
            sim.p=viewPoints[n];mode=ScreenMode.Walk;Sync();
            if(journalEntry||!sim.Visible(n)){Read(n,true);}
            else{Check(aim==n,"target "+id);Use();Check(reading==n,"open "+id);}
            Settle();
        }
        void Settle(float age=1.74f){
            timer=storyTime=age;pageMotion=0;bearing=turnAim;Sync();
        }
        IEnumerator Snap(string file){
            Sync();yield return null;yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            try{File.WriteAllBytes(Path.Combine(shotDir,file+".png"),image.EncodeToPNG());nShots++;}
            finally{Destroy(image);}
        }
        IEnumerator CheckChapter(){
            var before=PlayerPrefs.GetString(Key,"");
            Check(grade.schoolFilm&&grade.filterShader&&grade.filterShader.isSupported,"first chapter film");
            Check(stage.Decorated==53&&stage.VerifyDeskAssets(),"nine room desk assets");
            Check(Shader.GetGlobalTexture("_SchoolSeats")&&Shader.GetGlobalFloat("_SchoolSeatsReady")==1,"per-room occlusion");
            foreach(float aspect in new[]{9f/16,4f/3,16f/9,21f/9}){
                for(int k=0;k<=50;k++){
                    var box=LocalMist.Bounds(1000*aspect,1000,Vector2.one*.5f,k/50f);
                    Check(box.width<=340*aspect+.01f&&box.height<=350.01f&&box.width*box.height<=119001*aspect,"mist stays local");
                }
            }
            elapsed=3.24f;timer=3;yield return Snap("title");
            elapsed=5.4f;rising=0;roll=0;aperture=1;eye=1.59f;
            MapChapter();
            Visit("P03");
            Check(!roomMist&&grade.study<=.261f&&Weight==1,"direct hold");
            yield return Snap("diary");
            Perform();Settle();Check(sim.flags.Contains("diary"),"journal leaf");
            yield return Snap("diary-back");
            Visit("P50");Perform();Check(!sim.flags.Contains("hung"),"empty string");
            Visit("P02");TakeInHand();Check(sim.Carried(reading),"take crane");
            Visit("P50");Perform();Settle(1.58f);
            Check(thread&&sim.flags.Contains("hung")&&!sim.Carried(FindNote("P02")),"hang crane");
            yield return Snap("peg");
            for(int j=0;j<16;j++){
                bearing=j*22.5f;storyTime=.24f*j;Sync();
                Check((thread.GetPosition(0)-pivot.TransformPoint(anchor)).magnitude<.0001f,"joint");
            }
            bearing=70;Settle(4.82f);bearing=70;yield return Snap("peg-side");
            Visit("P59");Check(faceId=="P59s","crane echo");
            Visit("P48");TakeInHand();Check(sim.Carried(reading),"take ball");
            Visit("P49");Perform();Settle();Check(sim.flags.Contains("ball")&&!sim.Carried(FindNote("P48")),"return ball");
            Visit("P05");Perform();Visit("P28");Check(faceId=="P28b","water echo");
            Visit("P07");Perform();Visit("P39");Check(faceId=="P39s","wish echo");
            Visit("P13");Check(!HasPair,"pair locked");FlipPaper();Settle();Check(ShowingReverse,"photo reverse");
            TakeInHand();Check(sim.Carried(reading),"carry print");
            Visit("P40");Check(HasPair,"pair unlocked");
            yield return Snap("graduation");
            ComparePhotos();for(int i=0;i<11;i++)CompareInput(.05f);
            Check(comparing&&pairT==1&&photoMate,"spread open");yield return Snap("pair");
            stackT=1;registerAt=.54f;yield return Snap("stack");
            stackT=0;yield return Snap("quiet");
            ComparePhotos();for(int i=0;i<11;i++)CompareInput(.05f);
            Check(!comparing&&!photoMate&&pivot.localScale==Vector3.one,"spread closed");
            Visit("P13",true);ComparePhotos();pairT=1;yield return Snap("reverse-order");
            Lower(false);for(int j=0;j<5;j++)StudyTick(.08f);
            Check(mode==ScreenMode.Book&&!pivot&&!photoMate,"return to journal");
            Check(sim.Carried(FindNote("P13"))&&!sim.Carried(FindNote("P40")),"bag unchanged");
            Visit("P03");Settle(5);yield return Snap("reading");
            Lower(false);for(int j=0;j<5;j++)StudyTick(.08f);
            Check(mode==ScreenMode.Walk&&!pivot&&reading==null,"return to desk");
            Sync();yield return Snap("desk");
            int count=0;
            foreach(Note note in data.notes){
                Visit(note.id);
                Check(pivot||face,note.id);
                Check(!roomMist&&grade.study<=.261f&&Weight==1,"object without menu "+note.id);
                if(reading.portable)Check(stage.Item(reading,true)==null,"single copy "+note.id);
                if(CanUse){Perform();Settle();}
                if(Turnable){FlipPaper();Settle();Check(ShowingReverse,note.id+" back");}
                count++;if(count%3==0)yield return null;
            }
            Unbind();reading=null;
            Change(ScreenMode.Book);timer=1;
            Check(!roomMist,"back to notes without veil");
            Check(entries.Count==60,"handbook");
            TurnLeaf(3);timer=2;Check(leafIndex==3,"last spread");
            yield return Snap("journal");
            SwitchPocket();Check(entries.All(n=>sim.Carried(n)),"bag");
            Change(ScreenMode.Walk);Change(ScreenMode.Pause);
            Check(roomMist,"pause from gameplay");
            timer=.26f;yield return Snap("pause-local");
            timer=2;yield return Snap("pause");
            sim.p=new Walker{f=4,x=7.8f,y=.29f,yaw=-1.59f,pitch=-.13f};
            mode=ScreenMode.Walk;Sync();Check(aim==sim.exit,"roof");
            StartCrossing();timer=1.3f;fogFade=Ease((timer-.69f)/1.24f);
            Sync();Check(mode==ScreenMode.Crossing,"crossing");
            yield return Snap("door-local");
            var json=JsonUtility.ToJson(BookmarkNow(true));
            previous=JsonUtility.FromJson<Bookmark>(json);
            read.Clear();sim.flags.Clear();Restore();
            Check(read.Count==60&&sim.flags.Contains("hung")&&sim.flags.Contains("ball")&&sim.Carried(FindNote("P13")),"restore");
            Check(PlayerPrefs.GetString(Key,"")==before,"save changed");
            string summary="PASS. "+Screen.width+"x"+Screen.height+" / "+count+" objects / "+mapped+" positions / "+viewPoints.Count+" focuses / "+nShots+" shots / 16 peg angles / paired photographs in both orders / flags and save OK";
            File.WriteAllText(Path.Combine(shotDir,"result.txt"),summary);
            Debug.Log(summary);
            EditorApplication.isPlaying=false;
        }
    }
}
#endif
