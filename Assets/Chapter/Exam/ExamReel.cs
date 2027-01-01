#if UNITY_EDITOR
using UnityEngine;
using System.IO;
using System.Collections;
using UnityEditor;
namespace Weijing.AfterClass
{
    public sealed partial class SchoolChapter
    {
        // Reproducible Play Mode review. No keystrokes sent to the computer or game saves made.
        public void CaptureExam(string directory){
            if(!Allowed())throw new System.InvalidOperationException("Start at the title.");
            checking=true;court.volume=pages.volume=0;volume=0;
            var exam=EnterExam(true);exam.BeginReel(directory);
        }
    }
    public sealed partial class ExamHall
    {
        const int Fps=30,Rate=32000,Seconds=22;
        int reelFrame;
        float[] mono;
        string reelDir;
        void BeginSound(string id,float gain,float rate){
            if(mono==null)return;
            var clip=library[id];if(!clip||clip.loadState!=AudioDataLoadState.Loaded)return;
            int n=clip.samples,channels=clip.channels;
            float[] buffer=new float[n*channels];if(!clip.GetData(buffer,0))return;
            if(n<2||channels<1)return;
            float step=rate*clip.frequency/Rate;
            for(int k=reelFrame*Rate/Fps,j=0;k<mono.Length&&j*step<n-1;k++,j++){
                float pos=j*step;int index=Mathf.Clamp((int)pos,0,n-2);
                mono[k]+=gain*Mathf.Lerp(buffer[index*channels],buffer[(index+1)*channels],pos-index);
            }
        }
        internal void BeginReel(string directory){
            Application.runInBackground=true;reelDir=directory;Directory.CreateDirectory(reelDir);
            mono=new float[Rate*Seconds];
            StartCoroutine(Reel());
        }
        IEnumerator Reel(){
            yield return null;yield return new WaitForEndOfFrame();
            SetArmed(true);triggerGuard=false;float last=0;dt=1f/Fps;t=3.8f;intro=0;skip=0;grace=4.25f;talk=0;quiet=false;
            var capture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            for(reelFrame=0;reelFrame<Seconds*Fps;reelFrame++){
                float v=(float)reelFrame/Fps;
                if(reelFrame%(3*Fps)==0)BeginSound("buzz",.062f,1);
                float L(float a,float b)=>Ease((v-a)/(b-a));
                float dz=1.01f+.93f*L(0,2.71f)+.8f*L(4.34f,5.22f)+
                    10.41f*L(7.66f,11.55f)+4.55f*L(11.43f,13.52f)+8.42f*L(14.1f,17.96f)+6.81f*L(19.4f,22);
                float x=-.13f-.43f*L(0,1.81f)+1.48f*L(4.15f,5.47f)-1.41f*L(7.11f,9.33f)+1.09f*L(10.45f,13.48f)-.61f*L(14.23f,16.87f);
                var destination=V(x,0,dz);
                var delta=destination-Position;delta.y=-.05f;
                body.Move(delta);Advance();
                float dist=dz-last;last=dz;
                pace=Follow(pace,Mathf.Clamp01(dist*Fps/4.3f),11);
                float before=stride;stride+=dist*3.41f;
                if((int)(before/Mathf.PI)!=(int)(stride/Mathf.PI))Footfall(false);
                t+=dt;grace-=dt;talk-=dt;bruise=Mathf.Max(0,bruise-dt*1.6f);blink=Mathf.Max(0,blink-dt*7);
                HandsTick();
                int enemy=v<4?0:v<13.93f?1:2;
                var aimAt=echoes[enemy].asleep?echoes[enemy].disguise.position+Vector3.up*.03f:echoes[enemy].eye.position;
                float focus=L(.67f,1.85f)-L(2.59f,3.48f)+L(10.5f,11.91f)-L(12.39f,13.45f)+L(16.65f,17.52f)-L(18.55f,19.63f);
                float clock=L(4.18f,5.75f)-L(6.96f,8.24f);
                var dir=(aimAt-cam.transform.position).normalized;
                var target=Quaternion.LookRotation(dir).eulerAngles;
                var alarm=Quaternion.LookRotation(Find(0).clock.position-cam.transform.position).eulerAngles;
                float ax=Mathf.Lerp(12-L(0,1.2f)*13+3*Mathf.Sin(v*1.6f),Mathf.DeltaAngle(0,target.y),focus);
                float ay=Mathf.Lerp(3+1.34f*Mathf.Cos(v*2f),Mathf.DeltaAngle(0,target.x),focus);
                if(v<1.68f){ay=Mathf.Lerp(81,ay,L(.25f,1.54f));ax=Mathf.Lerp(0,ax,L(.54f,1.44f));}
                float newYaw=Mathf.Lerp(ax,Mathf.DeltaAngle(0,alarm.y),clock),newTilt=Mathf.Lerp(ay,Mathf.DeltaAngle(0,alarm.x),clock);
                mouseDelta=new Vector2(newYaw-yaw,tilt-newTilt);yaw=newYaw;tilt=newTilt;
                if(reelFrame==82||reelFrame==398)BeginLoad();
                if(reelFrame==278||reelFrame==585)ChangeWeapon(1-data.slot);
                if(reelFrame==446){torch=true;BeginSound("click",.48f,1.4f);}
                if(reelFrame==510)torch=false;
                float zoom=L(1.49f,1.93f)-L(2.42f,2.81f)+L(5.53f,5.91f)-L(6.63f,7.11f)+L(11.6f,11.95f)-L(12.42f,12.97f);
                ads=zoom;run=(L(8.2f,8.8f)-L(9.12f,9.82f)+L(14.34f,14.79f)-L(15.32f,16.32f))*.66f;
                if(reelFrame==451)inspect=1.98f;
                bool tap=reelFrame==61||reelFrame==184||reelFrame==362||reelFrame==531||reelFrame==558||reelFrame==630;
                bool held=tap||(reelFrame>61&&reelFrame<70)||(reelFrame>630&&reelFrame<642);
                Trigger(tap,held);Frame();Pose();UseRoom(false);FireIfReady();
                Threats();AnimateRooms();Particles();LightField();
                yield return new WaitForEndOfFrame();
                capture.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                File.WriteAllBytes(Path.Combine(reelDir,reelFrame.ToString("D4")+".jpg"),capture.EncodeToJPG(90));
                yield return null;
            }
            Destroy(capture);
            for(int i=0;i<mono.Length;i++)mono[i]=.94f*(float)System.Math.Tanh(mono[i]*1.37f);
            byte[] bytes=new byte[mono.Length*4];System.Buffer.BlockCopy(mono,0,bytes,0,bytes.Length);
            File.WriteAllBytes(Path.Combine(reelDir,"foley.f32"),bytes);
            File.WriteAllText(Path.Combine(reelDir,"take.txt"),Screen.width+"x"+Screen.height+" / "+data.shots+" rounds / "+data.kills+" clears / clocks "+data.stamps);
            mono=null;Exit();EditorApplication.isPlaying=false;
        }
    }
}
#endif