using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        Material rainGlass;
        HallReflection reflection;
        float nextBolt,lastBolt,clapAt;
        float flashSky;
        void GlazedBay(int a,int variant){
            var b=build;
            // Recessed frame and sill with a continuous collider, including the expansion joint.
            var pane=Pane(a,variant);
            float left=pane.y,right=pane.z;
            float span=right-left,mid=(left+right)*.5f;
            int count=(int)pane.w;
            Block(-2.90f*a,1.8f,left*.5f,.20f,3.6f,left,White,3);
            Block(-2.90f*a,1.8f,(12+right)*.5f,.2f,3.6f,12-right,White,3);
            Block(-2.90f*a,.079f,mid,.2f,.158f,span,0x343e46);
            Block(-2.90f*a,3.375f,mid,.22f,.43f,span,White,3);
            Block(-2.911f*a,1.661f,mid,.028f,3.024f,span,0xffffff,7);
            for(int i=0;i<2;i++){
                float y=i==0?.172f:3.14f;
                b.Box(-2.858f*a,y,mid,.185f,.116f,span+.054f,0x222e36);
                b.Box(-2.737f*a,y-.012f,mid,.065f,.036f,span+.15f,0x869298);
                b.Box(-2.765f*a,y-.041f,mid,.061f,.037f,span+.09f,0x414e57);
            }
            for(int i=0;i<=count;i++){
                float z=left+span*i/count,w=i%3==0?.101f:.065f;
                b.Box(-2.851f*a,1.656f,z,.15f,3.018f,w,0x17242c);
                b.Box(-2.775f*a,1.656f,z,.038f,2.972f,w*.71f,0x4c5a62);
                b.Box(-2.752f*a,1.656f,z-w*.30f,.015f,2.954f,.008f,0xa1a9ac);
                if(i==count)continue;
                float q=z+span*.5f/count;
                b.Box(-2.859f*a,2.461f,q,.12f,.058f,span/count,0x18232a);
                b.Box(-2.79f*a,2.456f,q,.021f,.017f,span/count,0x637281);
                if((i+variant)%3==0){
                    b.Box(-2.794f*a,2.789f,q,.041f,.594f,span/count-.08f,0x263339);
                    for(int k=0;k<10;k++)b.Box(-2.764f*a,2.545f+.054f*k,q,.078f,.032f,span/count-.109f,0x526068,0,0,0,22*a);
                }
            }
            // A low double handrail keeps the scale legible at eye height.
            for(int i=0;i<2;i++){
                float h=i==0?1.015f:.365f;
                b.Tube(V(-2.618f*a,h,left),V(-2.618f*a,h,right),i==0?.034f:.021f,i==0?.034f:.021f,0x73818a,10);
            }
            for(int i=0;i<=count;i+=2){
                float z=left+span*i/count;
                b.Box(-2.622f*a,.526f,z,.046f,1.018f,.051f,0x45515b);
                b.Box(-2.622f*a,.023f,z,.12f,.046f,.116f,0x2a3238);
                b.Box(-2.70f*a,.947f,z,.19f,.032f,.048f,0x4d5b63);
            }
            walls[geometry].Add(new Solid{p=V(-2.72f*a,.51f,mid),s=V(.258f,1.061f,span)});
            b.Box(-2.77f*a,.516f,left*.5f,.066f,1.032f,left,0x566772);
            b.Box(-2.735f*a,1.062f,left*.5f,.068f,.054f,left,0x8a9596);
            b.Box(-2.745f*a,.086f,left*.5f,.069f,.172f,left,0x25303a);
            b.Box(-2.771f*a,1.92f,1.41f,.041f,1.18f,1.409f,0x253138);
            b.Box(-2.746f*a,1.856f,1.41f,.011f,.013f,1.141f,0x909b9b);
            if(variant==3){
                // Locked electrical cabinet and two recessed pulls.
                b.Box(-2.755f*a,1.249f,10.55f,.157f,2.475f,1.63f,0x364650);
                for(int s=-1;s<=1;s+=2){
                    b.Box(-2.662f*a,1.249f,10.55f+s*.401f,.037f,2.362f,.777f,0x65737a);
                    b.Box(-2.628f*a,1.264f,10.55f+s*.097f,.06f,.198f,.039f,0x18242b);
                    for(int j=0;j<9;j++)b.Box(-2.638f*a,.29f+j*.047f,10.55f+s*.401f,.045f,.019f,.49f,0x2b373e);
                }
            }
        }

        void ShutDoor(int a,int variant){
            var b=build;
            Block(2.906f*a,1.233f,9.52f,.106f,2.466f,2.009f,0x384751);
            for(int j=-1;j<=1;j+=2){
                float z=9.52f+j*.48f;
                b.Box(2.837f*a,1.239f,z,.073f,2.401f,.942f,0x63747b);
                b.Box(2.787f*a,1.782f,z,.046f,.871f,.661f,0x303a41);
                b.Box(2.759f*a,1.785f,z,.012f,.798f,.589f,0x101920);
                b.Box(2.795f*a,.16f,z,.021f,.217f,.902f,0x425158);
                b.Box(2.766f*a,1.04f,9.52f+j*.11f,.075f,.233f,.055f,0xb3b7ae);
                b.Box(2.719f*a,1.078f,9.52f+j*.17f,.042f,.035f,.173f,0x929b9a);
                b.Box(2.70f*a,1.5f,9.52f,.012f,.082f,1.09f,0xb9b2a1,0,j*32);
            }
        }

        void RainMaterials(){
            rainGlass=Keep(new Material(Resources.Load<Shader>("Exam/RainGlass")){name="外窗 / 暴雨"});
            var wet=Keep(new Material(Resources.Load<Shader>("Exam/WetStone")){name="走廊 / 湿水磨石"});
            foreach(string p in new[]{"_MainTex","_NormalTex","_ORM"})
                if(floorFinish.HasProperty(p))wet.SetTexture(p,floorFinish.GetTexture(p));
            floorFinish=wet;
            reflection=cam.gameObject.AddComponent<HallReflection>();reflection.stone=wet;
        }
        void ResetWeather(){
            lastBolt=-20;nextBolt=5.8f+(data.seed%20)*.1f;clapAt=-1;flashSky=0;
        }
        float Weather(){
            if(t>=nextBolt){
                lastBolt=nextBolt;
                nextBolt+=13.3f+(ExamRules.Draw(here,data.seed,271+(int)t)%108)*.1f;
                clapAt=lastBolt+1.09f+(data.seed%7)*.1f;
            }
            if(clapAt>=0&&t>=clapAt){
                clapAt=-1;
                Play("Storm",.46f,.92f+.02f*(here%7),-.18f*Find(here).side);
            }
            float x=t-lastBolt;
            flashSky=data.steady?0:Ease(x/.078f)*Mathf.Exp(-Mathf.Max(0,x-.077f)*4.35f);
            rainGlass.SetFloat("_Surge",flashSky);
            floorFinish.SetFloat("_Surge",flashSky);
            return flashSky;
        }
    }
}
