using System;
using System.Collections.Generic;
using UnityEngine;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        const int WorldMask=1;
        sealed class Bay {
            public long id=-1;
            public int side,kind;
            public Transform root,clock,cache,box,swarm,plaque;
            public TextMesh number,top,inside,notice,arrow,motto;
            public MeshFilter returned;
            public GameObject[] shells;
            public MaterialPropertyBlock lightBlock;
            public MeshRenderer activeShell;
            public ExamRules.Circuit circuit;
            public int lightBand;
            public float lastLevel,lastStorm;
            public Light[] spots;
            public Light window,backup,boardLamp;
            public Transform spirit,slip;
            public int witness,token,visitor,tint=-1;
        }
        readonly Bay[] bays=new Bay[13];
        readonly Mesh[] layouts=new Mesh[8];
        struct Solid {public Vector3 p,s;public float spin;}
        readonly List<Solid>[] walls=new List<Solid>[8];
        Mesh clockMesh,deskCache,clipBox,drifting;
        int geometry;
        static int Kind(long index){
            // All spawns and collisions follow the same side. Preserve the two tutorial doors.
            if(index<4)return index==0?0:(int)index*2+1;
            int turn=(int)(ExamRules.Draw(index/4,153,910)%4);
            int variant=(turn+(int)(index%4))%4;
            int side=(int)(ExamRules.Draw(index/3,923,911)&1u);
            int breakAt=(int)(ExamRules.Draw(index/3,923,912)%3);
            return 2*variant+(index%3==breakAt?1-side:side);
        }
        Bay Find(long id)=>bays[(int)(id%bays.Length)];
        static void SolidAt(Transform node,Vector3 p,Vector3 size,float yaw=0){
            if(yaw!=0){node=Child("桌沿",node,p);node.localRotation=Quaternion.Euler(0,yaw,0);p=Vector3.zero;}
            var box=node.gameObject.AddComponent<BoxCollider>();box.center=p;box.size=size;
        }
        void Block(float x,float y,float z,float w,float h,float d,int color,float flag=0,float spin=0){
            build.Box(x,y,z,w,h,d,color,flag,0,spin);
            walls[geometry].Add(new Solid{p=V(x,y,z),s=V(w,h,d),spin=spin});
        }
        TextMesh Type(Transform parent,string message,float h,int color,Vector3 pos,float yaw=0,int size=72){
            var node=Child("题字",parent,pos);node.localRotation=Quaternion.Euler(0,yaw,0);
            var label=node.gameObject.AddComponent<TextMesh>();
            label.font=font;label.fontSize=size;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
            label.characterSize=10*h/size;label.color=ExamMesh.Paint(color);label.text=message;
            var rend=label.GetComponent<MeshRenderer>();rend.sharedMaterial=letters;
            rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rend.receiveShadows=false;
            return label;
        }
        const int White=0xe9e7da,Base=0xa5afa6,Trim=0x53645e,Sign=0x163732,Paper=0xfffdf2,Red=0xbe3d27;
        void Fluorescent(float x,float z,bool broken=false,float y=3.51f){
            build.Box(x,y,z,1.63f,.094f,.373f,0x8a9388);
            build.Box(x,y-.055f,z,1.53f,.028f,.321f,0x444b43);
            for(int side=-1;side<=1;side+=2)
                build.Box(x,y-.077f,z+side*.084f,1.442f,.035f,.117f,broken?0x74786b:0xffffdb,broken?0:4);
        }
        void Desk(float x,float y,float z,float angle,bool flipped,bool solid,int order){
            var b=build;var r=Quaternion.Euler(0,angle,flipped?180:0);
            b.At(V(x,y,z),r);
            b.Box(0,.753f,0,1.05f,.058f,.61f,0xded8c6,6);
            b.Box(0,.765f,-.307f,1.04f,.019f,.004f,0x6c543d);
            b.Box(0,.716f,0,1.05f,.023f,.61f,0x9a998b);
            b.Box(0,.612f,-.023f,.935f,.158f,.491f,Base);
            b.Box(0,.617f,.226f,.873f,.116f,.017f,0x3b4543);
            if(order%2==0){
                b.Box(.19f,.578f,.232f,.346f,.027f,.066f,0xbeb7a2,0,0,-5);
                b.Box(.18f,.601f,.227f,.31f,.016f,.049f,0x596776,0,0,-3);
            }
            for(int s=-1;s<=1;s+=2){
                b.Box(.475f*s,.45f,0,.021f,.046f,.434f,Trim);
                b.Box(.476f*s,.513f,.209f,.022f,.064f,.018f,Trim);
                b.Box(.496f*s,.481f,.21f,.047f,.019f,.018f,Trim);
            }
            for(int u=-1;u<=1;u+=2){
                for(int v=-1;v<=1;v+=2)b.Box(.432f*u,.323f,.201f*v,.039f,.63f,.038f,Trim);
                b.Box(.432f*u,.025f,0,.065f,.048f,.567f,Trim);
            }
            int rot=(order%5-2)*5;
            b.Box(.035f,.7855f,0,.297f,.005f,.420f,Paper,8,0,rot);
            DeskDetails(b,order,flipped);
            if(!flipped&&solid){
                b.Box(0,.451f,.531f,.456f,.057f,.357f,0xc3c5b6);
                b.Block(0,.755f,.693f,.48f,.225f,.04f,.024f,0x85948f);
                for(int u=-1;u<=1;u+=2){
                    b.Tube(V(.173f*u,.732f,.667f),V(.173f*u,.732f,.721f),.009f,.009f,0x495051,8);
                    b.Box(.188f*u,.152f,.549f,.022f,.024f,.301f,Trim);
                    for(int leg=0;leg<2;leg++)b.Box(.181f*u,.016f,.416f+.264f*leg,.049f,.032f,.05f,0x242829);
                }
                for(int u=-1;u<=1;u+=2){
                    b.Box(.181f*u,.416f,.68f,.035f,.823f,.035f,Trim);
                    b.Box(.181f*u,.221f,.416f,.035f,.44f,.035f,Trim);
                }
                // Contact tips sit directly on the textured floor.
                for(int l=-1;l<=1;l+=2)for(int t=-1;t<=1;t+=2)
                    b.Box(.432f*l,.021f,.207f*t,.062f,.042f,.067f,0x34393d);
                walls[geometry].Add(new Solid{p=V(x,.432f+y,z)+r*V(0,0,.157f),s=V(1.032f,.865f,.978f),spin=angle});
            }
            b.Reset();
        }
        void Hall(int k){
            geometry=k;walls[k]=new List<Solid>();
            var b=build;int a=k%2==0?1:-1,variant=k/2;
            Block(3.58f*a,-.095f,6,12.92f,.19f,12,0xc7c9b9,1);
            Block(3.58f*a,3.665f,6,12.92f,.21f,12,0x858e92,2);
            Block(9.97f*a,1.8f,6,.15f,3.6f,12,White,3);
            Block(6.37f*a,1.8f,.087f,7.16f,3.6f,.167f,White,3);
            Block(6.37f*a,1.8f,11.912f,7.16f,3.6f,.167f,White,3);
            GlazedBay(a,variant);Services(a,variant);
            // Two passages separated by an interior observation window.
            for(int j=0;j<2;j++){
                float z=j==0?.73f:11.27f;
                Block(2.89f*a,1.78f,z,.18f,3.56f,1.46f,White,3);
                b.Box(2.786f*a,.53f,z,.037f,1.06f,1.46f,Base);
                b.Box(2.754f*a,.083f,z,.064f,.163f,1.46f,Trim);
                z=j==0?2.48f:9.52f;
                Block(2.89f*a,3.058f,z,.18f,1.004f,2.04f,White);
                b.Box(2.87f*a,2.533f,z,.285f,.1f,2.159f,Trim);
                for(int e=-1;e<2;e+=2){
                    float rear=z+e*1.02f;
                    b.Box(2.88f*a,1.267f,rear,.287f,2.53f,.103f,Trim);
                    b.Box(2.728f*a,1.267f,rear,.02f,2.53f,.071f,0xc1c9af);
                }
                b.Box(2.883f*a,.009f,z,.31f,.018f,2,Trim);
            }
            Block(2.89f*a,.591f,6,.18f,1.182f,5,Base);
            Block(2.89f*a,3.046f,6,.18f,1.03f,5,White,3);
            b.Box(2.862f*a,1.166f,6,.334f,.089f,5.07f,Trim);
            b.Box(2.876f*a,2.542f,6,.27f,.084f,5.18f,Trim);
            b.Box(2.748f*a,.083f,6,.087f,.163f,5,Trim);
            for(int r=0;r<5;r++)Block(2.89f*a,1.848f,3.56f+1.22f*r,.11f,1.34f,.061f,Trim);
            for(int r=0;r<3;r++){
                Fluorescent(0,2+4*r,r!=1||variant==1||variant==3,3.29f);
                Fluorescent(4.71f*a,2+4*r);Fluorescent(7.93f*a,2+4*r,variant==3&&r==0);
            }
            for(int rail=0;rail<20;rail++){
                float z=.026f+rail*.6f;
                b.Box(3.56f*a,3.547f,z,12.85f,.022f,.015f,0x56616c);
            }
            for(int rail=-4;rail<=16;rail++)
                b.Box(rail*.6f*a,3.547f,6,.013f,.022f,12,0x56616c);
            for(int edge=-1;edge<=1;edge+=2){
                float x=2.565f*edge;
                Block(x,1.773f, .273f,.47f,3.546f,.536f,0xe1e2d4,3);
                b.Box(x,.54f,.273f,.489f,1.08f,.555f,Base);
                b.Box(x,.09f,.273f,.52f,.18f,.581f,Trim);
                b.Box(x,1.058f,.273f,.508f,.047f,.567f,Trim);
                b.Box(2.365f*edge,.005f,6,.046f,.009f,12,0xa1a397);
                b.Box(2.267f*edge,.005f,6,.019f,.009f,12,0x9fa295);
                b.Box(2.47f*edge,3.411f,6,.126f,.117f,12,Base);
            }
            b.Box(0,3.421f,.28f,5.54f,.294f,.539f,0x8b969d);
            // Projecting hall sign and covered window opposite the entrance.
            b.Box(1.858f*a,2.802f,1.195f,1.84f,.462f,.119f,0x24333c);
            for(int j=-1;j<2;j+=2){
                b.Box(1.858f*a,2.806f+j*.199f,1.130f,1.774f,.012f,.012f,0xbfcac9);
                b.Box((1.858f+j*.884f)*a,2.806f,1.130f,.012f,.407f,.012f,0xbfcac9);
                b.Box((1.858f+j*.64f)*a,3.255f,1.195f,.027f,.478f,.024f,0x63737b);
            }
            b.Box(1.858f*a,2.61f,1.118f,1.82f,.035f,.042f,0x889da5);
            b.Box(2.668f*a,2.762f,1.195f,.14f,.229f,.44f,0x50635a);
            if(variant==1||variant==3)ShutDoor(a,variant);
            // The folded leaves sit against the jamb instead of occupying the playable lane.
            for(int leaf=-1;leaf<=1;leaf+=2){
                float z=2.48f+leaf*1.48f;
                b.Box(3.036f*a,1.214f,z,.089f,2.417f,.85f,0x455057);
                b.Box(3.092f*a,1.712f,z,.018f,.773f,.553f,0x28373f);
                b.Box(3.104f*a,1.714f,z,.01f,.666f,.459f,0x536169);
                b.Box(3.122f*a,1.03f,z-leaf*.29f,.083f,.033f,.195f,0xcad0cd);
            }
            // Hooded blackboard light above the clock and the return desk.
            b.Box(8.64f*a,3.059f,2.61f,.252f,.104f,3.23f,0x4c565d);
            b.Box(8.649f*a,2.996f,2.61f,.151f,.035f,3.107f,0xeae9dc,4);
            for(int i=-1;i<=1;i+=2){
                b.Box(8.64f*a,3.326f,2.61f+1.299f*i,.038f,.483f,.037f,0x626f74);
                b.Box(8.64f*a,3.052f,2.61f+1.59f*i,.267f,.138f,.058f,0x414950);
            }
            // Red clock is visible through the first doorway from the corridor.
            b.Box(9.832f*a,1.743f,3.10f,.099f,2.19f,4.83f,Trim);
            b.Box(9.76f*a,1.748f,3.10f,.06f,2.05f,4.61f,0x22483e);
            b.Box(9.682f*a,.725f,3.1f,.188f,.071f,4.85f,0xc5c4ac);
            for(int j=0;j<3;j++)b.Box(9.61f*a,.786f,2.76f+.31f*j,.041f,.052f,.197f,White);
            for(int row=0;row<4;row++)for(int col=0;col<3;col++){
                int o=row*3+col;float shift=variant==0?.056f:variant==2?.29f:.15f;
                float x=(4.12f+col*1.968f+shift*Mathf.Sin(o*5))*a;
                float z=4.38f+1.77f*row+shift*Mathf.Sin(o*8);
                float spin=Mathf.Sin(9*o+variant)*(variant==0?6:24);
                if((variant==2&&col==1)||(variant==3&&o%3==2))Desk(x,3.531f,z,spin,true,false,o);
                else Desk(x,0,z,spin,false,true,o);
                if(variant==1&&o%4==2)Desk(x,3.514f,z,-spin,true,false,o);
            }
            if(variant==3)Desk(-1.39f*a,3.532f,7.5f,21,true,false,1);
            if(variant==2)Desk(1.61f*a,0,5.75f,23,false,true,2);
            if(variant==1)Desk(-1.71f*a,0,9.26f,-24,false,true,3);
            // One side table holds letters and recovered objects.
            Block(a*8.79f,.789f,1.12f,1.13f,.08f,.641f,0x938a77,6);
            for(int side=-1;side<=1;side+=2)b.Box(a*8.79f+.49f*side,.371f,1.12f,.059f,.75f,.49f,Trim);
            // Shallow timber platform. Physics, the planks and footfalls use
            // the same dimensions on the left and right variants of the room.
            float front=Encounter.WoodFront,back=Encounter.WoodBack;
            float length=Encounter.WoodRight-Encounter.WoodLeft;
            float midX=a*(Encounter.WoodLeft+Encounter.WoodRight)*.5f;
            Block(midX,.005f,(front+back)*.5f,length,.01f,back-front,0x352e27);
            float depth=(back-front)/8;
            for(int board=0;board<8;board++){
                float rowZ=front+depth*(board+.5f);
                float cut=1.25f+board*1.17f%3.91f;
                b.Box(a*(Encounter.WoodLeft+cut*.5f),.013f,rowZ,cut-.006f,.008f,depth-.006f,0x766153,6);
                b.Box(a*(Encounter.WoodRight-(length-cut)*.5f),.013f,rowZ,length-cut-.006f,.008f,depth-.006f,0x766153,6);
                for(int edge=-1;edge<=1;edge+=2)
                    b.Box(a*(Encounter.WoodLeft+cut+.038f*edge),.017f,rowZ,.012f,.002f,.012f,0x463e37);
            }
            b.Box(midX,.013f,back-.012f,length,.013f,.023f,0x807264);
            // Supplies on the front podium are assigned from the run seed.
            Block(a*5.31f,.442f,1.02f,1.44f,.884f,.592f,Base);
            b.Box(a*5.31f,.91f,1.02f,1.55f,.067f,.681f,White);
            for(int j=0;j<5+variant*2;j++){
                float z=1.72f+((j*4.289f+variant*1.405f)%9.46f);
                float x=(j%3==0?-1:1)*a*(1.16f+.86f*Mathf.Cos(j*4.7f+variant));
                b.At(V(x,.007f+j*.0004f,z),Quaternion.Euler(0,j*41+17*variant,0));
                b.Box(0,0,0,.297f,.003f,.42f,Paper,8);
                b.Reset();
            }
            // Broken exam rows passing overhead, sagging conduits and taped candidate lists.
            for(int j=0;j<3;j++){
                float posX=-1.92f*a+j*.054f*a;
                b.Box(posX,3.44f,6,.028f,.031f,12,0x404e46);
                if(variant==1||variant==2){
                    Vector3 old=V(posX,3.44f,3.2f);
                    for(int h=1;h<=12;h++){
                        float u=h/12f;
                        var next=V(posX+.12f*Mathf.Sin(3.14159f*u),3.44f-(.72f-.16f*j)*Mathf.Sin(3.14159f*u),3.2f+u*3.31f);
                        b.Rail(old,next,.017f,.018f,0x1b2423);old=next;
                    }
                }
            }
            for(int j=0;j<4;j++){
                float z=4.158f+j*.31f,x=2.793f*a;
                b.Box(x,.782f,z,.014f,.399f,.28f,Paper);
                b.Box(x-a*.01f,.92f,z,.013f,.028f,.214f,Trim);
                b.Box(x-a*.01f,.987f,z,.017f,.052f,.073f,0xc4b48e);
                for(int i=0;i<7;i++)b.Box(x-a*.01f,.858f-.028f*i,z,.011f,.007f,.195f,0x858980);
            }
            for(int j=0;j<3;j++){
                float x=4.54f+j*1.859f;
                b.Box(a*x,1.604f,11.801f,1.416f,1.309f,.084f,0x5d7568);
                for(int h=0;h<4;h++){
                    var mid=V(a*x+(h%2-.5f)*.517f,1.362f+(h/2)*.521f,11.75f);
                    b.At(mid,Quaternion.Euler(0,0,h*2-5));
                    b.Box(0,0,0,.312f,.428f,.006f,Paper,8);
                    b.Box(-.106f,.207f,-.007f,.043f,.045f,.006f,0xc8bb9c);
                    b.Reset();
                }
            }
            // Switch plates, service conduit and the classroom PA.
            b.Box(a*9.814f,2.746f,6.14f,.157f,.413f,.573f,0x5b686b);
            b.Box(a*9.725f,2.746f,6.14f,.025f,.348f,.504f,0x303a41);
            for(int row=0;row<13;row++)b.Box(a*9.697f,2.591f+row*.026f,6.14f,.026f,.012f,.464f,0x81908e);
            b.Box(a*9.844f,3.198f,6.14f,.031f,.55f,.034f,0x8b9797);
            b.Box(a*9.843f,1.141f,6.26f,.061f,.176f,.383f,0xcfd2c8);
            for(int s=-1;s<=1;s++){
                b.Box(a*9.805f,1.14f,6.26f+s*.106f,.018f,.119f,.088f,0x7f8d88);
                b.Box(a*9.791f,1.138f,6.26f+s*.106f,.018f,.11f,.079f,0xe5e7db,0,0,0,-7);
            }
            b.Box(a*9.858f,.076f,6,.079f,.152f,11.71f,Trim);
            b.Box(a*9.816f,.156f,6,.027f,.017f,11.71f,0x808d8a);
            for(int rail=-1;rail<=1;rail+=2){
                b.Box(a*9.716f,1.748f,3.1f+2.31f*rail,.081f,2.143f,.052f,0x778582);
                b.Box(a*9.716f,1.748f+1.027f*rail,3.1f,.071f,.044f,4.65f,0x778582);
            }
            float boardEdge=a==1?1.13f:4.935f;
            for(int tag=0;tag<3;tag++){
                b.Box(a*9.71f,2.3f-tag*.33f,boardEdge,.013f,.29f,.203f,0xdad8ca,0,0,0);
                for(int line=0;line<5;line++)b.Box(a*9.699f,2.37f-tag*.33f-.032f*line,boardEdge,.008f,.008f,.148f,0x6b6e6b);
            }
            // Wall-mounted exam regulations with printed lines.
            for(int k2=0;k2<3;k2++){
                float z=7.35f+.826f*k2;
                b.Box(9.84f*a,1.842f,z,.061f,1.043f,.709f,Trim);
                b.Box(9.802f*a,1.842f,z,.017f,.997f,.666f,0xd1d4c7);
                b.Box(9.79f*a,2.212f,z,.012f,.057f,.383f,0x813b34);
                for(int h=0;h<12;h++)b.Box(9.788f*a,2.103f-h*.057f,z,.009f,.012f,h%5==3?.412f:.522f,0x6a7570);
            }
            // Rear service trunk, expansion joints and an abandoned stack of answer books.
            for(int n=0;n<2;n++){
                float h=.39f+n*.058f;
                b.Box(9.842f*a,h,6,.061f,.039f,11.57f,0x6e7e81);
                for(int u=0;u<6;u++)b.Box(9.802f*a,h,.61f+u*2.05f,.04f,.062f,.048f,Trim);
            }
            for(int h=0;h<5;h++)b.Box(5.95f*a,.961f+h*.029f,1,.318f,.026f,.388f,h%2==0?0xc9c1b3:0x858e8d,0,0,h*6-8);
            DressRoom(a,variant);
            layouts[k]=PrepareInterior(Bake("考场 "+k+" / 12 m"));
        }
        void MakeRooms(){
            body.gameObject.layer=2;
            for(int k=0;k<8;k++)Hall(k);
            var b=build;
            b.Tube(V(0,0,-.017f),V(0,0,.033f),.457f,.457f,0x411e18,40);
            b.Ring(0,0,-.052f,.473f,.423f,.098f,0x483332,64);
            b.Ring(0,0,-.098f,.451f,.435f,.011f,0xbf4933,64,4);
            b.Tube(V(0,0,-.074f),V(0,0,-.026f),.415f,.415f,0xd3c7b0,64,1,5);
            for(int j=0;j<12;j++){
                float rad=j*.523599f;
                b.Box(Mathf.Sin(rad)*.337f,Mathf.Cos(rad)*.337f,-.083f,.024f,.068f,.012f,0x46231e,0,0,0,-j*30);
            }
            b.Box(0,-.151f,-.098f,.023f,.302f,.016f,Red);
            b.Box(.028f,-.109f,-.104f,.035f,.229f,.021f,0x231a19,0,0,0,15);
            b.Ring(0,0,-.115f,.061f,.013f,.018f,0xb93c2d,20,4);
            for(int j=0;j<60;j++){
                if(j%5==0)continue;
                float rad=j*.104719755f;
                b.Box(Mathf.Sin(rad)*.371f,Mathf.Cos(rad)*.371f,-.082f,.007f,.026f,.006f,0x453832,0,0,0,-j*6);
            }
            clockMesh=Bake("停在五点半的钟");
            b.Block(0,.125f,0,.63f,.24f,.364f,.034f,0x27473e);
            b.Box(0,.247f,0,.632f,.047f,.367f,0x4e685a);
            for(int j=-1;j<=1;j+=2)b.Box(.215f*j,.194f,.192f,.044f,.147f,.041f,0xabc3aa);
            b.Box(0,.266f,0,.38f,.031f,.052f,0x85c2bb);
            b.Box(0,.119f,.19f,.21f,.031f,.019f,0x60fbd5,4);
            clipBox=Bake("备用弹匣");
            b.Tube(V(0,0,0),V(0,.147f,0),.039f,.039f,0x7cb7bb,20);
            b.Tube(V(0,.147f,0),V(0,.154f,0),.039f,.034f,0xe5e4dd,20);
            b.Tube(V(0,.014f,0),V(0,.028f,0),.04f,.04f,0x17485e,20);
            b.Tube(V(0,.089f,0),V(0,.113f,0),.04f,.04f,0xf6f5e7,20);
            b.Ring(0,.064f,-.039f,.012f,.007f,.003f,0x244559,20);
            b.Box(0,.156f,.003f,.011f,.004f,.027f,Trim);
            deskCache=Bake("薄荷汽水");
            for(int j=0;j<12;j++){
                float angle=j*2.4f;
                b.At(V(Mathf.Cos(angle)*.68f,j*.119f-.44f,Mathf.Sin(angle)*1.03f),Quaternion.Euler(j*67,j*13,17*j));
                b.Box(0,0,0,.26f,.006f,.363f,Paper);
                b.Box(0,0,.088f,.169f,.009f,.019f,Red);
                for(int i=0;i<4;i++)b.Box(0,0,.037f-.034f*i,.172f,.009f,.005f,Trim);
            }
            drifting=Bake("没落下的试卷");
            for(int i=0;i<bays.Length;i++){
                var item=bays[i]=new Bay();
                var node=item.root=Child("待排考场",transform);
                item.shells=new GameObject[8];FitLights(item);
                item.plaque=Child("悬牌",node);
                item.motto=Type(node,"",.188f,0x77878b,V(0,2.737f,11.736f));
                item.number=Type(item.plaque,"",.202f,0xffffdf,Vector3.zero);
                item.top=Type(node,"",.40f,0xa2afb8,Vector3.zero);
                item.inside=Type(node,"",.256f,0xf3ebbe,Vector3.zero);
                item.arrow=Type(node,"",.155f,0xb23b24,Vector3.zero);
                item.notice=Type(node,"",.107f,0xbec4bf,Vector3.zero);
                item.clock=Part(node,"停摆",clockMesh,white);
                item.cache=Part(node,"备用",clipBox,pageInk);
                item.box=Part(node,"饮料",deskCache,pageInk);
                item.swarm=Part(node,"错页",drifting,pageInk);
                node.gameObject.SetActive(false);
            }
            b.Box(0,1.798f,-.132f,5.79f,3.61f,.264f,White,3);
            b.Box(0,1.296f,.016f,1.82f,2.593f,.097f,Trim);
            b.Box(0,1.26f,.077f,1.64f,2.52f,.059f,Base);
            b.Box(0,1.883f,.118f,1.39f,.528f,.031f,0x2c443d);
            var end=Part(bays[0].root,"天台入口",Bake("入口"),white);
            SolidAt(end,V(0,1.78f,0),V(5.79f,3.58f,.239f));
            Type(end,"天  台     /     4 F",.171f,Paper,V(0,1.883f,.14f),180);
            entrance=end.gameObject;
        }
        GameObject entrance;
        void Populate(Bay bay,long id){
            bay.id=id;bay.kind=Kind(id);bay.side=bay.kind%2==0?1:-1;int s=bay.side;
            var r=bay.root;
            r.position=V(0,0,Z(id));r.name="第 "+(2701+id)+" 考场";r.gameObject.SetActive(true);
            for(int k=0;k<8;k++)if(bay.shells[k])bay.shells[k].SetActive(k==bay.kind);
            if(!bay.shells[bay.kind]){
                Transform scene=Part(r,"建筑与桌椅",layouts[bay.kind],white);bay.shells[bay.kind]=scene.gameObject;FitShell(bay,scene);
                foreach(var c in walls[bay.kind])SolidAt(scene,c.p,c.s,c.spin);
            }
            BindShell(bay);
            bay.boardLamp.transform.localPosition=V(8.63f*s,2.88f,2.61f);
            bay.boardLamp.transform.localRotation=Quaternion.LookRotation(V(.48f*s,-.82f,-.14f));
            bay.window.transform.localPosition=V(-2.47f*s,2.18f,6.27f);
            bay.window.transform.localRotation=Quaternion.LookRotation(V(.88f*s,-.7f,.12f));
            if(bay==bays[0])entrance.SetActive(id==0);
            for(int k=0;k<3;k++)bay.spots[k].transform.localPosition=V((k==1?6.57f:5.38f)*s,3.31f,2+4*k);
            bay.plaque.localPosition=V(1.85f*s,2.805f,1.116f);
            bay.number.text=(2701+id)+"  考场";
            void Set(TextMesh m,string label,Vector3 at,float angle){
                m.text=label;m.transform.localPosition=at;m.transform.localRotation=Quaternion.Euler(0,angle,0);
            }
            bay.motto.transform.localPosition=V(6.39f*s,2.737f,11.736f);
            Set(bay.top,(2701+id).ToString(),V(-2.732f*s,2.075f,1.41f),-s*90);
            Set(bay.notice,"请 保 持 安 静",V(-2.732f*s,1.552f,1.41f),-s*90);
            Set(bay.arrow,"",V(2.674f*s,1.687f,1.01f),s*90);
            Set(bay.inside,"",V(9.704f*s,1.72f,2.62f+s*1.31f),s*90);
            bay.clock.localPosition=V(9.631f*s,2.026f,2.62f);bay.clock.localRotation=Quaternion.Euler(0,90*s,0);
            bay.cache.localPosition=V(5.05f*s,.947f,1.04f);bay.box.localPosition=V(5.65f*s,.951f,1.16f);
            bay.swarm.localPosition=V(s*(bay.kind<2?7.1f:1.72f),1.54f,7.33f);
            bay.swarm.gameObject.SetActive(id%3!=0||id==0);
            PlaceMemories(bay);
            RefreshBay(bay);
        }
        void RefreshBay(Bay b){
            bool struck=data.broken.Contains(b.id);
            b.clock.gameObject.SetActive(!struck);
            b.cache.gameObject.SetActive(ExamRules.Ammo(b.id,data.seed)&&!data.taken.Contains(b.id));
            b.box.gameObject.SetActive(ExamRules.Drink(b.id,data.seed)&&!data.drinks.Contains(b.id));
            b.arrow.text=struck?"已 停 考":"正 在 考 试";
            b.arrow.color=ExamMesh.Paint(struck?0x84a597:0xc37369);
            b.inside.text=struck?"缺 考 一 人":"考 试 时 间\n15:30 — 17:30";
            RefreshMemories(b);
        }
        void Stream(){
            long start=Math.Max(0L,here-6);
            for(long j=start;j<start+bays.Length;j++){
                var b=Find(j);if(b.id!=j)Populate(b,j);
            }
            SpawnTargets();
        }
        void AnimateRooms(){
            for(long i=Math.Max(0,here-3);i<=here+3;i++){
                var b=Find(i);float period=t+(float)(i%47);
                var p=b.swarm.localPosition;p.y=1.445f+.154f*Mathf.Sin(period*.8f);b.swarm.localPosition=p;
                b.swarm.localRotation=Quaternion.Euler(0,period*11,Mathf.Sin(period)*7);
            }
        }
    }
}