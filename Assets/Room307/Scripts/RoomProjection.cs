using UnityEngine;
using UnityEngine.Rendering;
namespace Weijing.Room307
{
    // Local classroom demonstration. The trace shows two previous periods at small angles.
    public sealed class RoomProjection
    {
        readonly float[] lengths = {.64f,1f,1.44f};
        int selected=1;
        readonly GameObject panel;
        readonly Mesh sheet;
        readonly Material material;
        public bool on{get;private set;}
        float phase, drop;
        float Period { get { return 2f*Mathf.PI*Mathf.Sqrt(lengths[selected]/9.81f); } }
        public string Caption {get;private set;}
        public RoomProjection(Transform room,Shader shader)
        {
            panel=new GameObject("Screen • Simple pendulum");
            panel.transform.SetParent(room,false);
            panel.transform.localPosition=new Vector3(0,2.65f,5.065f);
            sheet=new Mesh {name="Projector sheet"};
            sheet.vertices=new[]{new Vector3(-1.71f,-1.52f,0),new Vector3(1.71f,-1.52f,0),
                new Vector3(1.71f,0,0),new Vector3(-1.71f,0,0)};
            sheet.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
            sheet.triangles=new[]{0,2,1,0,3,2};
            sheet.RecalculateBounds();
            panel.AddComponent<MeshFilter>().sharedMesh=sheet;
            var renderer=panel.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            material=new Material(shader);
            renderer.sharedMaterial=material;
            panel.SetActive(false);
            Refresh();
        }
        void Refresh(){
            Caption="单摆实验　　摆长 "+lengths[selected].ToString("F2")+" m　　周期约 "+Period.ToString("F2")+" s　　L 换摆长　·　P 收幕";
            material.SetFloat("_Length",lengths[selected]);
        }
        public void Toggle(){on=!on;}
        public void NextLength(){selected=(selected+1)%lengths.Length;Refresh();}
        public void Tick(float dt)
        {
            if(!on && drop<=0)return;
            drop=Mathf.MoveTowards(drop,on?1:0,dt*.82f);
            panel.SetActive(drop>0f);
            phase=Mathf.Repeat(phase+dt*(2f*Mathf.PI/Period),2f*Mathf.PI);
            material.SetFloat("_Drop",Mathf.SmoothStep(0,1,drop));
            material.SetFloat("_Angle",phase);
        }
        public void Dispose(){Object.Destroy(panel);Object.Destroy(sheet);Object.Destroy(material);}
    }
}
