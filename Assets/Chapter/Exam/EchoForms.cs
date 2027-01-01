using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        readonly Mesh[] paperBodies=new Mesh[4];
        Mesh looseSheet,boundBook;

        // Four readable silhouettes use the same paper material and red weak spot.
        // Bake them once for the nine pooled enemies.
        void BuildEncounterMeshes(Mesh spiral,Mesh book){
            var b=build;
            boundBook=book;
            paperBodies[Encounter.Patrol]=spiral;
            b.Box(0,.004f,0,.294f,.007f,.412f,Paper);
            b.Box(-.109f,.008f,0,.003f,.002f,.362f,0xa34a42);
            b.Box(0,.009f,.154f,.152f,.002f,.016f,Trim);
            for(int j=0;j<10;j++){
                float width=j%3==1?.133f:.198f;
                b.Box(-.085f+.5f*width,.009f,.113f-j*.03f,width,.002f,.003f,0x757875);
            }
            b.Box(.091f,.010f,-.157f,.045f,.004f,.027f,Red);
            b.Box(.108f,.021f,-.178f,.075f,.006f,.051f,0xe5e4d8,0,31);
            looseSheet=Bake("答题卡 / 右下角折起");
            // A rigid hand of answer books inside the clock dial.
            for(int k=-2;k<=2;k++){
                b.At(V(k*.125f,.04f-.033f*k*k,.105f+.02f*Mathf.Abs(k)),Quaternion.Euler(0,0,-k*19));
                b.Box(0,0,0,.25f,.676f,.046f,0x24383c);
                b.Box(0,0,-.028f,.233f,.65f,.018f,0xe8e8d8);
                b.Box(0,.263f,-.039f,.171f,.021f,.006f,Red);
                for(int j=0;j<8;j++)
                    b.Box(0,.197f-.061f*j,-.039f,.16f,.009f,.005f,Trim);
            }
            paperBodies[Encounter.Watch]=Bake("监考 / 五册名簿");
            // Sharply folded wings, red binding, long dark edge.
            for(int side=-1;side<=1;side+=2){
                for(int k=0;k<4;k++){
                    b.At(V(side*(.256f-.031f*k),.099f-.092f*k,.052f+.044f*k),
                         Quaternion.Euler(-14+k*12,-side*26,side*(25+8*k)));
                    b.Box(0,0,0,.457f,.157f,.027f,k==0?0x24344b:Paper);
                    b.Box(0,0,-.017f,.407f,.103f,.009f,k==0?0xa83a32:0xe5dcca);
                    b.Box(0,.018f,-.024f,.321f,.012f,.004f,k==0?Paper:Trim);
                }
            }
            paperBodies[Encounter.Book]=Bake("折脊 / 合页");
            // Vertical ribbons retain the narrow outline of a torn test paper.
            for(int k=-3;k<=3;k++){
                float length=.91f-.071f*Mathf.Abs(k)+(k%2==0?.22f:0);
                b.At(V(.111f*k,.4f-.5f*length,.076f+.012f*k*k),Quaternion.Euler(6*k,9*k,4*k));
                b.Box(0,0,0,.106f,length,.012f,Paper);
                b.Box(0,.5f*length-.05f,-.009f,.105f,.043f,.006f,Red);
                for(int j=0;j<7;j++)
                    b.Box(0,.5f*length-.131f-j*.079f,-.011f,.069f,.007f,.005f,Trim);
            }
            paperBodies[Encounter.Page]=Bake("背诵 / 撕开的长条");
        }
    }
}
