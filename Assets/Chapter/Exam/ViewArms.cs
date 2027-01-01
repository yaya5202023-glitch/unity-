using UnityEngine;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        sealed class Model{
            public Transform root,stock,bolt,slide,mag,arm,flame,charm;
            public float optic,length;
        }
        readonly Model[] models=new Model[2];
        const int Gun=0x30373a,Dark=0x13191d,Edge=0x566164,Gray=0x87918f,Grip=0x1c2328,
            Gold=0xc09d57,WhiteGold=0xe3dabf,Mark=0xe38036,Glove=0xd8cce5,Pearl=0xf6eaff,Rose=0xe02b80;
        void MakeArmory(){
            LoadRifle();LoadGloves();
            var b=build;
            for(int i=0;i<2;i++){
                bool pump=i==1;
                var m=models[i]=new Model{root=Child(pump?"退潮  /  S06":"留白  /  K28",view),optic=pump?.054f:.087f,length=pump?.713f:.649f};
                Transform Finish(string label,Vector3 at=default)=>Part(m.root,label,Bake(label),weaponPaint,at,30);
                bool imported=!pump&&detailedRifle;
                if(imported)MountRifle(m);
                else{
                int casing=pump?0x544841:0x3d494d;
                // Receiver, recoil pad, charging handle channel and raised rail.
                b.Block(0,-.018f,-.077f,.063f,.089f,.197f,.013f,Dark);
                b.Block(0,-.022f,-.067f,.068f,.08f,.159f,.012f,Grip,1);
                b.Block(0,0,.117f,.072f,.076f,.274f,.012f,casing);
                b.Block(0,-.043f,.118f,.065f,.052f,.217f,.008f,Dark);
                b.Block(0,.001f,-.015f,.077f,.086f,.028f,.008f,Gun);
                b.Block(0,.006f,-.031f,.065f,.067f,.009f,.007f,Dark);
                b.Block(0,.004f,-.038f,.045f,.051f,.006f,.004f,Edge);
                b.Block(0,.004f,-.042f,.039f,.044f,.004f,.004f,Grip);
                for(int j=0;j<6;j++)b.Box(0,.015f-j*.005f,-.045f,.029f,.0023f,.004f,Gun);
                b.Block(0,-.013f,.255f,.069f,.065f,.044f,.008f,Dark);
                for(int s=-1;s<=1;s+=2){
                    b.Box(s*.0368f,.008f,.134f,.004f,.029f,.141f,Dark);
                    b.Box(s*.039f,.016f,.117f,.003f,.01f,.096f,0x697376);
                    b.Box(s*.0372f,-.016f,.174f,.003f,.004f,.135f,pump?Gold:WhiteGold);
                    b.Box(s*.038f,-.026f,.144f,.003f,.005f,.03f,Mark);
                    for(int j=0;j<4;j++){
                        float z=.012f+j*.074f;
                        b.Tube(V(.034f*s,-.012f,z),V(.039f*s,-.012f,z),.005f,.005f,Edge,10);
                        b.Tube(V(.038f*s,-.012f,z),V(.040f*s,-.012f,z),.0028f,.0028f,Dark,6);
                    }
                    for(int j=0;j<9;j++)b.Box(.0378f*s,.012f,.011f+.005f*j,.003f,.03f,.0024f,Dark,0,16);
                }
                b.Block(0,.038f,.144f,.045f,.013f,.302f,.003f,Grip);
                for(int j=0;j<24;j++)b.Block(0,.046f,.005f+j*.012f,.051f,.008f,.006f,.0026f,Gun);
                b.Box(0,-.094f,.049f,.049f,.117f,.056f,Dark,1,-13);
                b.Box(0,-.099f,.105f,.017f,.012f,.077f,Grip);
                b.Box(0,-.077f,.139f,.016f,.048f,.012f,Gun);
                b.Box(0,-.081f,.098f,.012f,.034f,.011f,Edge,0,-19);
                b.Tube(V(0,.004f,.26f),V(0,.004f,m.length),pump?.018f:.014f,pump?.018f:.014f,Gun,24);
                b.Tube(V(0,.004f,m.length-.08f),V(0,.004f,m.length),.022f,.022f,Dark,20);
                for(int j=0;j<4;j++)b.Tube(V(0,.004f,m.length-.016f-j*.012f),V(0,.004f,m.length-.011f-j*.012f),.023f,.023f,Edge,20);
                if(!pump){
                    b.Block(0,.001f,.379f,.073f,.079f,.233f,.014f,0x485457);
                    b.Block(0,-.003f,.511f,.058f,.063f,.034f,.008f,Dark);
                    for(int j=0;j<17;j++)b.Block(0,.042f,.296f+j*.012f,.049f,.007f,.006f,.002f,Gun);
                    for(int j=0;j<7;j++){
                        for(int s=-1;s<=1;s+=2){
                            b.Box(s*.0368f,.011f,.285f+j*.03f,.003f,.012f,.021f,Dark);
                            b.Box(s*.034f,.028f,.285f+j*.03f,.009f,.006f,.017f,Grip,0,0,0,-s*45);
                        }
                    }
                    b.Block(0,-.052f,.19f,.073f,.034f,.096f,.006f,Gun);
                    b.Block(0,-.069f,.191f,.077f,.024f,.098f,.003f,Grip);
                    // Hollow reflex sight with a brass inner rim. Optical axis matches the shot ray.
                    b.Block(0,.053f,.122f,.069f,.017f,.092f,.004f,Dark);
                    b.Block(0,.057f,.119f,.062f,.018f,.084f,.003f,Edge);
                    b.Ring(0,m.optic,.142f,.038f,.031f,.046f,Dark,36);
                    b.Ring(0,m.optic,.116f,.0395f,.0305f,.01f,Gun,36);
                    b.Ring(0,m.optic,.1108f,.035f,.0327f,.0017f,Gold,36);
                    b.Ring(0,m.optic,.109f,.033f,.0302f,.003f,Grip,36);
                    b.Ring(0,m.optic,.165f,.037f,.032f,.009f,Edge,36);
                    for(int s=-1;s<=1;s+=2){
                        b.Block(.033f*s,.076f,.136f,.012f,.032f,.044f,.003f,Gun);
                        b.Tube(V(.038f*s,.082f,.138f),V(.045f*s,.082f,.138f),.012f,.012f,Dark,18);
                        b.Tube(V(.045f*s,.082f,.138f),V(.046f*s,.082f,.138f),.008f,.008f,Gray,16);
                        b.Box(s*.022f,.056f,.075f,.009f,.002f,.004f,0xb2ffdf,4);
                    }
                    b.Box(0,.124f,.136f,.026f,.006f,.026f,Dark);
                    b.Box(0,.124f,.116f,.008f,.002f,.003f,0xe7ac4e,4);
                }else{
                    b.Tube(V(0,-.031f,.229f),V(0,-.031f,.651f),.016f,.016f,Edge,18);
                    b.Tube(V(0,-.031f,.548f),V(0,-.031f,.673f),.018f,.018f,Dark,18);
                    b.Block(0,-.015f,.598f,.042f,.066f,.016f,.006f,Dark);
                    b.Block(0,.031f,.503f,.017f,.012f,.426f,.002f,Gun);
                    for(int j=0;j<9;j++)b.Box(0,.023f,.315f+j*.045f,.013f,.017f,.012f,Grip);
                    b.Box(0,.042f,.671f,.009f,.022f,.018f,Dark);
                    b.Tube(V(0,.054f,.648f),V(0,.054f,.683f),.0033f,.0033f,0xff672d,12,1,4);
                    for(int s=-1;s<=1;s+=2){
                        b.Block(.015f*s,.056f,.074f,.013f,.025f,.027f,.003f,Grip);
                        b.Box(.012f*s,.054f,.06f,.003f,.004f,.002f,0x9cffe2,4);
                    }
                    for(int j=0;j<4;j++){
                        float z=.076f+j*.038f;
                        b.Tube(V(-.051f,-.045f,z),V(-.051f,.017f,z),.014f,.014f,0x9b3c24,18);
                        b.Tube(V(-.051f,.01f,z),V(-.051f,.027f,z),.0146f,.0146f,Gold,18);
                        b.Tube(V(-.051f,.027f,z),V(-.051f,.028f,z),.007f,.007f,Dark,14);
                        b.Box(-.064f,-.012f,z,.005f,.024f,.026f,Dark);
                    }
                }
                if(!pump){
                    b.Tube(V(-.037f,.02f,.228f),V(-.054f,.02f,.228f),.005f,.005f,Gold,12);
                    b.Ring(-.054f,.016f,.228f,.008f,.0052f,.003f,Gold,16);
                }
                m.stock=Finish("枪身与瞄具");
                }
                if(!pump){
                    b.Rail(V(0,0,0),V(-.007f,-.031f,0),.0024f,.0024f,0xbb3822);
                    b.Rail(V(-.007f,-.031f,0),V(0,0,.005f),.0017f,.0017f,Mark);
                    b.Ring(-.007f,-.032f,0,.004f,.002f,.002f,Gold,12);
                    // The folded crane from the first chapter, tethered to the receiver.
                    var hip=V(-.009f,-.048f,0);var back=V(-.01f,-.035f,0);
                    var head=V(-.031f,-.03f,-.011f);var tail=V(.018f,-.033f,.013f);
                    for(int u=-1;u<=1;u+=2){
                        var wing=V(-.012f-u*.013f,-.019f,u*.032f);
                        var inner=V(-.01f,-.043f,u*.006f);
                        b.Fold(hip,back,head,WhiteGold,0xd2b17b);
                        b.Fold(hip,tail,back,WhiteGold,0xe0ceab);
                        b.Fold(hip,wing,inner,0xbda88a,0xe6ce99);
                        b.Fold(back,inner,wing,0xfff6d7,0xe8ceb0);
                        b.Fold(inner,hip,tail,0xd3c1a4,0xffe5bc);
                    }
                    b.Fold(head,V(-.035f,-.039f,-.013f),V(-.026f,-.034f,-.01f),Gold,WhiteGold);
                    m.charm=Finish("九月的纸鹤",imported?V(-.040f,.007f,.233f):V(-.054f,.013f,.228f));
                }
                if(!imported){
                b.Block(0,.004f,.118f,.078f,.021f,.083f,.003f,0x92988e);
                b.Tube(V(.031f,.003f,.118f),V(.071f,.003f,.118f),.006f,.006f,Edge,12);
                b.Block(.068f,.002f,.115f,.016f,.018f,.032f,.003f,Dark);
                m.bolt=Finish("复进");
                if(!pump){
                    b.Box(0,-.121f,.203f,.055f,.15f,.078f,Grip,0,-9);
                    for(int j=0;j<4;j++)b.Box(0,-.101f,.162f+.019f*j,.058f,.129f,.006f,Gun,0,-9);
                    b.Block(0,-.194f,.216f,.067f,.016f,.089f,.004f,Dark);
                    b.Box(0,-.158f,.21f,.059f,.016f,.081f,Gold,0,-9);
                }else{
                    b.Tube(V(0,-.09f,.118f),V(0,-.09f,.198f),.014f,.014f,0x993124,18);
                    b.Tube(V(0,-.09f,.109f),V(0,-.09f,.129f),.0147f,.0147f,Gold,18);
                }
                m.mag=Finish(pump?"入膛":"弹匣");m.mag.gameObject.SetActive(!pump);
                }
                if(pump){
                    b.Block(0,-.036f,.396f,.078f,.071f,.174f,.016f,0x633f2c);
                    for(int j=0;j<13;j++)b.Block(0,-.036f,.328f+j*.011f,.082f,.074f,.006f,.016f,0x36261e);
                }
                m.slide=Finish("护木");
                FitGloves(m,pump,imported);
                if(!pump){
                    // A tiny physical bead fixed to the far lens, never drawn on the HUD.
                    float lens=imported?.195f:.164f;
                    b.Tube(V(0,m.optic,lens),V(0,m.optic,lens+.0007f),.00079f,.00079f,0xe2542e,12,1,4);
                    Finish("镜面刻点");
                }
                b.Tube(V(0,0,0),V(0,0,.178f),.036f,.001f,0xffb33d,8,1,4);
                for(int j=0;j<7;j++){float r=j*2.71f;b.Tube(Vector3.zero,V(.068f*Mathf.Cos(r),.071f*Mathf.Sin(r),.088f),.019f,.001f,0xff9527,6,1,4);}
                m.flame=Finish("膛焰",V(0,.004f,m.length));m.flame.gameObject.SetActive(false);
            }
        }
    }
}