using UnityEngine;
namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        // Keep the centre lane clear and the furniture count tied to the room layout.
        void Services(int a,int kind){
            var b=build;
            for(int i=0;i<2;i++){
                float x=(2.06f+i*.148f)*a;
                b.Tube(V(x,3.273f,0),V(x,3.273f,12),.052f,.052f,i==0?0x693738:0x48545a,10);
                for(int z=1;z<12;z+=3){
                    b.Tube(V(x,3.273f,z-.043f),V(x,3.273f,z+.043f),.066f,.066f,0x374149,10);
                    b.Box(x,3.412f,z,.022f,.26f,.028f,0x5a6368);
                }
            }
            b.Box(-1.313f*a,3.383f,6,.49f,.217f,12,0x4b535b);
            for(int j=0;j<6;j++){
                b.Box(-1.313f*a,3.38f,.75f+j*2,.524f,.241f,.043f,0x68727a);
                if((j+kind)%3==1){
                    b.Box(-1.315f*a,3.257f,.484f+j*2,.426f,.031f,.38f,0x23313b);
                    for(int v=0;v<10;v++)b.Box(-1.495f*a+.04f*a*v,3.235f,.484f+j*2,.014f,.029f,.367f,0x596369);
                }
            }
            // Green glass exit strip, suspension cables and an embossed white arrow.
            float exitX=-1.31f*a;
            b.Box(exitX,2.91f,10.91f,.888f,.271f,.069f,0x283437);
            b.Box(exitX,2.91f,10.871f,.81f,.205f,.012f,0x335549);
            for(int j=-1;j<=1;j+=2){
                b.Box(exitX+.306f*j,3.165f,10.91f,.013f,.296f,.014f,0x535c60);
                b.Box(exitX+.117f*j,2.91f,10.861f,.117f,.02f,.011f,0xcee9de,0,0,0,34*j);
            }
            b.Box(exitX,2.902f,10.858f,.02f,.125f,.01f,0xc6dcd3);
            if(kind==0||kind==2){
                // Fallen stacking chair. Its back, side and floor are tangent.
                float x=-2.031f*a,z=kind==0?8.96f:4.05f;
                b.At(V(x,.256f,z),Quaternion.Euler(0,-18*a,-89*a));
                b.Box(0,0,0,.463f,.048f,.432f,0x875f42,6);
                b.Box(0,.351f,.198f,.473f,.217f,.047f,0x795842,6);
                for(int i=-1;i<=1;i+=2){
                    b.Box(i*.205f,-.211f,-.163f,.034f,.422f,.033f,0x61717c);
                    b.Box(i*.205f,.014f,.162f,.034f,.837f,.033f,0x61717c);
                    b.Box(i*.205f,-.418f,-.163f,.041f,.052f,.043f,0x151c22);
                    b.Box(i*.205f,-.391f,.162f,.041f,.052f,.043f,0x151c22);
                    b.Box(i*.205f,-.284f,0,.026f,.026f,.344f,0x63707a);
                }
                b.Reset();
                walls[geometry].Add(new Solid{p=V(x,.254f,z),s=V(.904f,.51f,.472f),spin=-18*a});
            }
            if(kind==1||kind==3){
                float x=1.981f*a,z=kind==1?6.72f:4.61f;
                Block(x,.392f,z,.576f,.784f,.574f,0x45535b);
                b.Box(x,.811f,z,.661f,.061f,.657f,0x737c7d,6);
                for(int i=0;i<7;i++){
                    b.At(V(x,.862f+.039f*i,z),Quaternion.Euler(0,11*i-31,0));
                    b.Box(0,0,0,.328f,.038f,.439f,i%2==0?0x37404a:0x7f4837);
                    b.Box(.009f,0,0,.318f,.028f,.432f,0xc7bfa7);b.Reset();
                }
            }
        }
    }
}
