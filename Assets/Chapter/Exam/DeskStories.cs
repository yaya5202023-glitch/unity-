using UnityEngine;

namespace Weijing.AfterClass
{
    public sealed partial class ExamHall
    {
        // Authored directly into the eight reusable room meshes. All small
        // items stay within the existing desk or sill collision footprint.
        void DeskDetails(ExamMesh b,int order,bool inverted){
            int key=(order*5+geometry/2*3)%8;
            float x=-.306f;
            float tilt=-11+key*4;
            b.Box(x,.788f,-.093f,.009f,.011f,.169f,0x243441,0,0,tilt);
            b.Box(x+.067f*Mathf.Sin(tilt*Mathf.Deg2Rad),.789f,-.093f+.067f*Mathf.Cos(tilt*Mathf.Deg2Rad),
                .011f,.013f,.023f,0xc0b6a0,0,0,tilt);
            if(inverted)return;
            if(key==0||key==2||key==5){
                int layers=key==0?4:key==2?2:1;
                for(int j=0;j<layers;j++){
                    float y=.797f+.029f*j;
                    float spin=j*3.2f-5+key;
                    int cover=j%2==0?0x365267:0x8b5146;
                    b.Box(.352f,y,.032f,.215f,.028f,.293f,cover,0,0,spin);
                    b.Box(.35f,y,.032f,.218f,.021f,.289f,0xd0c7ae,0,0,spin);
                    b.Box(.321f,y+.0147f,.071f,.127f,.0018f,.031f,0xe8e1d6,0,0,spin);
                    if(j%2==0)b.Box(.284f,y,.187f,.029f,.002f,.054f,0xbba46b,0,0,-7);
                }
            }else if(key==1||key==6){
                // Canvas pencil case with a metal pull, an eraser and pencil shavings.
                b.Block(.349f,.806f,.036f,.094f,.049f,.221f,.019f,key==1?0x556875:0x885557);
                b.Box(.353f,.832f,.036f,.006f,.004f,.211f,0xbbafa3);
                b.Box(.366f,.833f,.113f,.031f,.006f,.012f,0xd4b690,0,0,24);
                b.Box(-.35f,.792f,.122f,.063f,.022f,.034f,0xe2ded3,0,0,14);
                b.Box(-.361f,.792f,.124f,.032f,.023f,.036f,0x34495d,0,0,14);
            }else if(key==3){
                b.Box(.305f,.785f,-.04f,.149f,.003f,.211f,0xe5d5b4,0,0,13);
                b.Box(.29f,.787f,-.118f,.112f,.002f,.009f,Red,0,0,13);
                b.Box(.315f,.791f,.011f,.053f,.004f,.084f,0x819697,0,0,-5);
            }
            if(order%3==1){
                b.Box(-.391f,.789f,.247f,.18f,.007f,.064f,0xe2d8c5);
                for(int j=0;j<5;j++)b.Box(-.443f+j*.017f,.794f,.25f,.009f,.002f,.018f,0x39444c);
            }
        }

        void DressRoom(int side,int variant){
            var b=build;
            // Chalk tray, felt eraser, two sticks and old wiped lines low on the board.
            b.Box(9.607f*side,.781f,3.83f,.074f,.056f,.178f,0x35504c);
            b.Box(9.607f*side,.767f,3.83f,.078f,.029f,.177f,0xb5ac91);
            for(int j=0;j<2;j++)b.Box(9.62f*side,.767f,3.39f+j*.136f,.012f,.012f,.099f,Paper,0,0,15-j*28);
            for(int j=0;j<12;j++){
                float z=1.2f+(j*1.377f)%3.78f;
                b.Box(9.728f*side,.95f+(j*.195f)%1.43f,z,.006f,.005f+.001f*(j%4),.167f+(j%4)*.144f,
                    0x395550,0,-8+13*Mathf.Sin(j*3.1f));
            }
            // Old attendance tray on the side table. Keep the middle free for a returned item.
            b.Box(8.79f*side,.832f,1.12f,.669f,.006f,.466f,0x425562);
            b.Box(8.78f*side,.837f,1.122f,.622f,.004f,.427f,0xbdb4a0);
            b.Box(8.52f*side,.843f,1.122f,.016f,.008f,.403f,0x685c4b);
            for(int n=0;n<=variant;n++){
                float x=9.235f*side;
                b.Box(x,.847f+n*.035f,1.094f,.205f,.035f,.291f,n%2==0?0x744446:0x385864,0,0,n*4);
                b.Box(x-.003f*side,.847f+n*.035f,1.094f,.206f,.027f,.287f,0xbeaf9a,0,0,n*4);
            }
            // Inspection marks and maintenance labels on the electrical panel.
            if(variant==3){
                for(int n=-1;n<=1;n+=2){
                    b.Box(-2.63f*side,1.88f,10.55f+n*.39f,.018f,.188f,.363f,0xb6b3a8);
                    b.Box(-2.616f*side,1.929f,10.55f+n*.39f,.012f,.049f,.292f,0x984239);
                    for(int j=0;j<3;j++)b.Box(-2.617f*side,1.88f-j*.025f,10.55f+n*.39f,.012f,.013f,.236f,0x222e36);
                }
            }
            // Files left with the invigilator. Keep both pickup positions clear.
            for(int j=0;j<3;j++){
                b.Box(4.733f*side,.967f+j*.037f,.92f,.197f,.036f,.264f,0x374456,0,0,-12+j*5);
                b.Box(4.728f*side,.967f+j*.037f,.92f,.201f,.025f,.26f,0xc5bda6,0,0,-12+j*5);
            }
        }

        readonly Mesh[] deposits=new Mesh[3];
        static readonly string[] InChalk={
            "下课以后，记得开窗。","请假条已收。","合照洗了两份。"
        };
        static readonly string[] Announcements={
            "离 交 卷 还 有 十 五 分 钟","请 将 姓 名 写 在 密 封 线 内","缺 考 的 同 学 请 举 手","铃 声 之 后 不 得 离 场",
            "座 位 表 上 没 有 我 的 名 字","请 把 昨 天 的 答 卷 交 上 来"
        };
        void MakeDeposits(){
            var b=build;
            var crest=V(0,.064f,0);var foot=V(0,.002f,0);
            var neck=V(-.085f,.104f,-.014f);var tail=V(.093f,.077f,.026f);
            for(int i=-1;i<=1;i+=2){
                var wing=V(.017f,.079f,.128f*i);
                b.Fold(foot,wing,crest,0xf0e6d6,0xb5b7c3);
                b.Fold(foot,wing,V(.041f,.028f,0),0xe4dbcf,0xcfbca0);
                var fold=V(0,.031f,.026f*i);
                b.Fold(foot,neck,fold,0xdbd1bf,0xe4d5c2);
                b.Fold(tail,foot,fold,0xe5d9c4,0xd1baa0);
            }
            b.Fold(neck,V(-.117f,.087f,-.014f),V(-.068f,.082f,-.012f),0xe6bc80,0xe6ce99);
            deposits[0]=Bake("归还 · 纸鹤");
            b.Tube(V(-.112f,.013f,-.038f),V(.091f,.013f,.041f),.012f,.011f,0x4c81ae,16);
            b.Tube(V(.049f,.013f,.025f),V(.106f,.013f,.046f),.013f,.013f,0x1c3863,16);
            b.Box(.068f,.027f,.033f,.071f,.005f,.005f,0xbabdb6,0,0,-21);
            deposits[1]=Bake("归还 · 蓝笔");
            b.Box(0,.004f,0,.259f,.007f,.18f,0xe2d8ca);
            b.Box(0,.009f,.01f,.234f,.005f,.137f,0x697e8d);
            for(int j=-2;j<=2;j++){
                float x=j*.042f;
                b.Box(x,.013f,-.026f,.036f,.005f,.051f,0xc1d0d6);
                b.Tube(V(x,.014f,.013f),V(x,.019f,.013f),.016f,.016f,0x343f49,12);
            }
            deposits[2]=Bake("归还 · 合照");
        }

        void MarkDesk(Bay b){
            bool done=b.witness>=0&&data.returnedAt.Contains(b.id);
            b.returned.gameObject.SetActive(done);
            if(done){
                b.returned.sharedMesh=deposits[b.witness];
                b.returned.transform.localPosition=V(8.79f*b.side,.841f,1.12f);
                b.returned.transform.localRotation=Quaternion.Euler(0,b.side*18,0);
            }
            string chalk=done?InChalk[b.witness]:Announcements[(int)(b.id%Announcements.Length)];
            if(b.motto.text!=chalk)b.motto.text=chalk;
            b.motto.color=ExamMesh.Paint(done?0xd1c2a6:0x77878b);
        }
    }
}
