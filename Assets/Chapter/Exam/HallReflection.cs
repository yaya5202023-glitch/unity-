using UnityEngine;
namespace Weijing.AfterClass
{
    [RequireComponent(typeof(Camera))]
    public sealed class HallReflection : MonoBehaviour
    {
        public Material stone;
        public bool hold;
        bool hasFrame;
        Camera source,mirror;
        RenderTexture map;
        int previousFrame=-1;
        void OnPreCull(){
            if(!stone||Time.frameCount==previousFrame)return;
            previousFrame=Time.frameCount;
            if(!source)source=GetComponent<Camera>();
            if(!mirror){
                var g=new GameObject("水面 / 半分辨率反射");
                g.transform.SetParent(transform.parent,false);
                mirror=g.AddComponent<Camera>();mirror.enabled=false;
            }
            int w=Mathf.Clamp(source.pixelWidth/2,192,960);
            int h=Mathf.Clamp(Mathf.RoundToInt(w/source.aspect),96,720);
            if(!map||map.width!=w||map.height!=h){
                Release();
                map=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){
                    name="雨后 / 反射",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                map.Create();
            }
            // The world clock stops in menus and while reading a note.
            if(hold&&hasFrame&&map.IsCreated())return;
            mirror.CopyFrom(source);mirror.enabled=false;
            mirror.allowMSAA=false;mirror.allowHDR=false;
            mirror.cullingMask=1;
            mirror.targetTexture=map;mirror.depthTextureMode=DepthTextureMode.None;
            mirror.farClipPlane=32;
            var p=source.transform.position;
            mirror.transform.position=new Vector3(p.x,-p.y,p.z);
            mirror.transform.rotation=Quaternion.LookRotation(Vector3.Reflect(source.transform.forward,Vector3.up),Vector3.Reflect(source.transform.up,Vector3.up));
            var flip=Matrix4x4.Scale(new Vector3(1,-1,1));
            var view=source.worldToCameraMatrix*flip;
            mirror.worldToCameraMatrix=view;
            var n=view.MultiplyVector(Vector3.up).normalized;
            var contact=view.MultiplyPoint(Vector3.up*.024f);
            mirror.ResetProjectionMatrix();
            mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(contact,n)));
            bool invert=GL.invertCulling;
            stone.SetTexture("_Mirror",Texture2D.blackTexture);
            try{
                GL.invertCulling=!invert;
                mirror.Render();hasFrame=true;
            }finally{
                GL.invertCulling=invert;
                stone.SetTexture("_Mirror",map);
            }
        }
        void Release(){
            hasFrame=false;
            if(mirror)mirror.targetTexture=null;
            if(map){map.Release();Destroy(map);map=null;}
        }
        void OnDisable(){Release();}
        void OnDestroy(){if(mirror)Destroy(mirror.gameObject);}
    }
}
