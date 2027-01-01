using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using UObject=UnityEngine.Object;

namespace Weijing.Room307
{
    [InitializeOnLoad]
    public static class RoomTools
    {
        const string Level="Assets/Room307/Scenes/Room307.unity";
        const string Art="Assets/Room307/Art";
        const string Marker="Room307Project.txt";
        const string Started="Weijing.Room307.AutoRan";
        const string Ready="Library/Room307.Ready";
        static string Root { get { return Directory.GetParent(Application.dataPath).FullName; } }
        static bool Command(string option){return Array.IndexOf(Environment.GetCommandLineArgs(),option)>=0;}
        static RoomTools(){
            if(!Application.isBatchMode)EditorApplication.delayCall+=OpenOnFirstRun;
        }
        static void OpenOnFirstRun()
        {
            if(!File.Exists(Path.Combine(Root,Marker))||SessionState.GetBool(Started,false))return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=OpenOnFirstRun;return;}
            SessionState.SetBool(Started,true);
            bool play=Command("-room307Play"),explicitOpen=play||Command("-room307Edit");
            if(!explicitOpen&&File.Exists(Path.Combine(Root,Ready)))return;
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            try{
                Setup();
                if(play)EditorApplication.delayCall+=BeginPlay;
            }catch(Exception ex){
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Room 307","初始化没有完成。请检查 Console 中的首条错误。\n"+ex.Message,"确定");
            }
        }
        static void BeginPlay()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=BeginPlay;return;}
            if(SceneManager.GetActiveScene().path==Level)EditorApplication.isPlaying=true;
        }
        static UObject Store(string relative,UObject source)
        {
            string path=Art+"/"+relative;
            var known=AssetDatabase.LoadMainAssetAtPath(path);
            if(known){
                if(known.GetType()!=source.GetType())throw new InvalidDataException("An unrelated asset occupies "+path);
                UObject.DestroyImmediate(source);
                return known;
            }
            AssetDatabase.CreateAsset(source,path);
            return source;
        }
        static RoomMap SceneMap(Scene scene)
        {
            foreach(var r in scene.GetRootGameObjects()){
                RoomMap m=r.GetComponent<RoomMap>();if(m)return m;
            }
            throw new InvalidDataException("RoomMap not found in "+scene.path);
        }
        static void Setup()
        {
            if(!File.Exists(Path.Combine(Root,Level)))throw new FileNotFoundException(Level);
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=Level)scene=EditorSceneManager.OpenScene(Level,OpenSceneMode.Single);
            var map=SceneMap(scene);
            if(!map.assembled||map.GetComponentInChildren<MeshRenderer>(true)==null)
            {
                if(!AssetDatabase.IsValidFolder(Art))AssetDatabase.CreateFolder("Assets/Room307","Art");
                try{
                    if(!Application.isBatchMode)EditorUtility.DisplayProgressBar("Room 307","生成网格与材质，保留场景中的独立门轴和座位",.4f);
                    map.Assemble(Store);
                    AssetDatabase.SaveAssets();
                    EditorUtility.SetDirty(map);
                    EditorSceneManager.MarkSceneDirty(scene);
                    Inspect(scene);
                    if(!EditorSceneManager.SaveScene(scene,Level))throw new IOException("SaveScene failed");
                }finally{if(!Application.isBatchMode)EditorUtility.ClearProgressBar();}
            }
            if(File.Exists(Path.Combine(Root,Marker))){
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Level,true)};
                PlayerSettings.companyName="Weijing";
                PlayerSettings.productName="After Class";
                PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
                PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
                PlayerSettings.resizableWindow=true;
            }

            File.WriteAllText(Path.Combine(Root,Ready),"AfterClass 0.6.1 / "+Application.unityVersion);
            if(!Application.isBatchMode&&SceneView.lastActiveSceneView!=null){
                var sv=SceneView.lastActiveSceneView;
                sv.LookAt(new Vector3(-.19f,1.35f,.37f),Quaternion.Euler(4f,-12f,0f),2.53f,false,true);
            }
        }
        static void Demand(bool condition,string message){
            if(!condition)throw new InvalidDataException(message);
        }
        static void Inspect(Scene scene)
        {
            var map=SceneMap(scene);
            var meshes=map.GetComponentsInChildren<MeshFilter>(true);
            var renders=map.GetComponentsInChildren<MeshRenderer>(true);
            var shapes=map.GetComponentsInChildren<BoxCollider>(true);
            var acts=map.GetComponentsInChildren<RoomAction>(true);
            var walk=map.GetComponentInChildren<RoomWalk>(true);
            Demand(walk && walk.eyes && walk.board && walk.paper && walk.ceiling,"Player bindings missing");
            Demand(map.maps.Length==18&&map.maps.All(tex=>tex!=null),"Texture binding missing");
            Demand(meshes.Length==401&&renders.Length==401,"Expected 401 renderable objects");
            Demand(meshes.All(m=>m.sharedMesh!=null),"Missing shared mesh");
            Demand(meshes.Select(m=>m.sharedMesh).Distinct().Count()==233,"Expected 233 shared meshes");
            var materials=renders.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
            Demand(materials.Length==72&&materials.All(m=>m&&m.shader!=null),"Missing Room307 material");
            Demand(shapes.Length==106&&shapes.All(s=>s.enabled&&!s.isTrigger),"Expected 106 enabled solid boxes");
            Demand(acts.Length==56&&acts.Select(a=>a.id).Distinct().Count()==56,"Expected 56 unique action IDs");
            Demand(acts.Count(a=>a.kind=="seat")==36,"Room307 seats missing");
            foreach(string label in new[]{"Rear","Front"}){
                var d=acts.Single(a=>a.id=="Use_"+label);
                Demand(d.transform.parent==shapes.Single(s=>s.name=="BOX_Door_"+label).transform.parent,"Door hierarchy mismatch");
            }
            var crane=acts.Single(a=>a.id=="Pick_Crane");
            Demand(crane.transform.parent.name=="Folded_Crane"&&crane.transform.parent.parent.name=="Desk_B6","Missing paper crane");
            Demand(Mathf.Abs(shapes.Single(s=>s.name=="BOX_Desk_B6").transform.lossyScale.x-.677f)<.002f,"Desk dimensions are wrong");
            var finish=walk.eyes.GetComponent<RoomGrade>();
            Demand(finish&&finish.filterShader,"Colour grade is missing");
            foreach(Shader shader in new[]{map.surfaceShader,map.glassShader,finish.filterShader,walk.projectionShader}){
                Demand(shader!=null,"Null shader");
                if(ShaderUtil.ShaderHasError(shader))throw new InvalidDataException("Shader compiler error in "+shader.name);
            }
            int triangles=0;
            foreach(var mf in meshes)for(int i=0;i<mf.sharedMesh.subMeshCount;i++)triangles+=(int)mf.sharedMesh.GetIndexCount(i)/3;
            Demand(triangles==658404,"Unexpected geometry count "+triangles);
            var level=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Chapter/Resources/AfterClass/School.json");
            Demand(level!=null,"Missing School.json");
            var plan=JsonUtility.FromJson<Weijing.AfterClass.SchoolData>(level.text);
            plan.Check(map.GetComponentsInChildren<Transform>(true).Select(g=>g.name));
            var nav=new Weijing.AfterClass.WalkMap(plan);
            Demand(nav.Valid(nav.p.x,nav.p.y),"Spawn is blocked");
            string path="Assets/Chapter/Resources/AfterClass/";
            Demand(AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Title.png")!=null,"Missing opening title");
            var body=AssetDatabase.LoadAssetAtPath<TextAsset>(path+"Xing.bytes");
            Demand(body && body.bytes.Length>4096 && BitConverter.ToInt32(body.bytes,0)==0x35474e58,"Missing or invalid Xing mesh");
            var contour=AssetDatabase.LoadAssetAtPath<Shader>(path+"Contour.shader");
            Demand(contour!=null && !ShaderUtil.ShaderHasError(contour),"Chapter contour shader missing or invalid");
            var printed=AssetDatabase.LoadAssetAtPath<Shader>(path+"Printed.shader");
            Demand(printed!=null && !ShaderUtil.ShaderHasError(printed),"Chapter print shader missing or invalid");
            Demand(AssetDatabase.LoadAssetAtPath<Texture2D>(path+"PrintMaster.png")!=null,"Missing labels");
            Demand(AssetDatabase.LoadAssetAtPath<Texture2D>(path+"CampusPrint.png")!=null,"Missing campus artwork");
            Demand(AssetDatabase.LoadAssetAtPath<Font>(path+"SchoolSerif.otf")!=null,"Missing chapter font");
            foreach(string file in new[]{"Court.mp3","Pages.mp3","Handle.wav","Rustle.wav","Wake.wav","Step.wav"})
                Demand(AssetDatabase.LoadAssetAtPath<AudioClip>(path+file)!=null,"Missing "+file);
            var ink=AssetDatabase.LoadAssetAtPath<Shader>(path+"Folio.shader");
            Demand(ink!=null && !ShaderUtil.ShaderHasError(ink),"Missing folio shader or compilation failure");
            string dir=path+"Folios/";
            var prints=new HashSet<string>(AssetDatabase.FindAssets("t:TextAsset",new[]{dir.TrimEnd('/')})
                .Select(g=>Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g))));
            foreach(string key in new[]{"Index","Ledger","Bread","BreadBack","Leather","Verso","Proofs","P22s","P39s","P59s",
              "P03b","P05b","P07b","P13b","P17b","P22b","P28b","P30b","P35b","P38b","P44b","P46b","P49b","P52b","P57b"})
                Demand(prints.Contains(key),"Missing print: "+key);
            foreach(var note in plan.notes)
                if(!new[]{"P01","P02","P10","P19","P24","P32","P42","P48"}.Contains(note.id))
                    Demand(prints.Contains(note.id),"Missing print: "+note.id);
            Demand(map.playChapter,"Enable Play Chapter on the Room307 root");
            Debug.Log("AFTERCLASS: "+plan.notes.Length+" readings / "+plan.doors.Length+" door leaves / roof");
            Debug.Log("ROOM307 VALIDATED / 401 renderers / 233 unique meshes / "+triangles+" triangles / 106 boxes / 56 action IDs.");
        }
        [MenuItem("After Class/Open and prepare")]
        public static void OpenMap()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();
        }
        [MenuItem("After Class/Validate active scene")]
        public static void ValidateScene(){Inspect(SceneManager.GetActiveScene());}
        public static void ValidateBatch(){Setup();Inspect(SceneManager.GetActiveScene());}
        [MenuItem("After Class/Build Windows x64")]
        public static void BuildWindows()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Setup();Inspect(SceneManager.GetActiveScene());
            const BuildTarget target=BuildTarget.StandaloneWindows64;
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
                throw new InvalidOperationException("Windows Build Support not available for this editor");
            string dir=Path.Combine(Root,"Build","Win64");Directory.CreateDirectory(dir);
            string output=Path.Combine(dir,"AfterClass.exe");
            var options=new BuildPlayerOptions {scenes=new[]{Level},locationPathName=output,target=target,options=BuildOptions.None};
            var report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Room307 build failed: "+report.summary.result);
            Debug.Log("ROOM307 BUILT / "+output);
        }
    }
}
