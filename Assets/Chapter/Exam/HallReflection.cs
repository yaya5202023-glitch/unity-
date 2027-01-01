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
        internal void Invalidate(){hasFrame=false;}
        // Wet stone is at y=0. A level or downward ray can still see it; reject
        // only when all corners point above the horizon, including camera roll.
        internal static bool CanSeeFloor(Camera camera){
            if(camera.transform.position.y<=.01f||camera.transform.forward.y<=0)return true;
            return camera.ViewportPointToRay(Vector3.zero).direction.y<=0||
                   camera.ViewportPointToRay(Vector3.right).direction.y<=0||
                   camera.ViewportPointToRay(Vector3.up).direction.y<=0||
                   camera.ViewportPointToRay(new Vector3(1,1,0)).direction.y<=0;
        }
        void OnPreCull(){
            if(!stone||Time.frameCount==previousFrame)return;
            if(!source)source=GetComponent<Camera>();
            if(source.pixelWidth==0||source.pixelHeight==0||!CanSeeFloor(source)){
                Invalidate();return;
            }
            previousFrame=Time.frameCount;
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
            }
            // A graphics device reset can release the backing store without changing dimensions.
            if(!map.IsCreated()){
                Invalidate();
                if(!map.Create()){stone.SetTexture("_Mirror",Texture2D.blackTexture);return;}
            }
            if(hold&&hasFrame)return;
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
            if(stone)stone.SetTexture("_Mirror",Texture2D.blackTexture);
            if(mirror)mirror.targetTexture=null;
            if(map){map.Release();Destroy(map);map=null;}
        }
        void OnDisable(){previousFrame=-1;Release();}
        void OnDestroy(){if(mirror)Destroy(mirror.gameObject);}
    }
}
