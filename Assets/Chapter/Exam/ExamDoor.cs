using UnityEngine;
namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        static Rect ExamRect(float w,float h)=>new Rect(w-286,h-77,251,45);
        bool ExamAtTitle(){
            float s=Mathf.Max(.1f,Mathf.Min(Screen.width/1035f,Screen.height/768f));
            var p=Input.mousePosition;
            return ExamRect(Screen.width/s,Screen.height/s).Contains(new Vector2(p.x/s,(Screen.height-p.y)/s));
        }
        ExamHall CrossToExam(bool testing=false){
            // Snapshot the live bag before deactivating the first chapter.
            if(!testing){previous=BookmarkNow(true);Save(true);}
            fogFade=0;
            return EnterExam(testing);
        }
        internal ExamHall EnterExam(bool testing=false){
            var hall=new GameObject("第二章  /  混乱的考场").AddComponent<ExamHall>();
            float fog=RenderSettings.fogDensity;
            var tone=RenderSettings.fogColor;
            var ambient=RenderSettings.ambientLight;float reflection=RenderSettings.reflectionIntensity;
            var am=RenderSettings.ambientMode;
            var sky=RenderSettings.skybox;
            var fogOn=RenderSettings.fog;var fogType=RenderSettings.fogMode;
            int pixelLights=QualitySettings.pixelLightCount,aa=QualitySettings.antiAliasing;
            var first=previous;
            int carried=testing||first==null?0:ExamRules.Carry(first.flags,first.visited);
            void ReturnToTitle(float v,float m){
                RenderSettings.fog=fogOn;RenderSettings.fogMode=fogType;
                QualitySettings.pixelLightCount=pixelLights;QualitySettings.antiAliasing=aa;RenderSettings.fogDensity=fog;
                RenderSettings.fogColor=tone;RenderSettings.ambientLight=ambient;RenderSettings.reflectionIntensity=reflection;RenderSettings.ambientMode=am;RenderSettings.skybox=sky;
                volume=v;mouse=m;
                gameObject.SetActive(true);
                Change(ScreenMode.Title);
                Sync();
            }
            gameObject.SetActive(false);
            try{
                hall.Open(volume,mouse,grade.filterShader,keyFont,captionFont,ReturnToTitle,testing,carried);
            }catch{
                hall.gameObject.SetActive(false);
                Destroy(hall.gameObject);
                ReturnToTitle(volume,mouse);
                throw;
            }
            return hall;
        }
    }
}