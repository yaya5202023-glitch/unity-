using UnityEngine;
namespace Weijing.AfterClass
{
    // Called after the classroom grade on the world camera, before hands and UI.
    [RequireComponent(typeof(Camera))]
    public sealed class ExamAir : MonoBehaviour
    {
        public Material optics;
        void OnRenderImage(RenderTexture src,RenderTexture dst){
            if(!optics||!optics.shader.isSupported){Graphics.Blit(src,dst);return;}
            int w=Mathf.Max(16,src.width/5),h=Mathf.Max(9,src.height/5);
            var light=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            var fog=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            try{
                light.filterMode=fog.filterMode=FilterMode.Bilinear;
                Graphics.Blit(src,light,optics,0);
                optics.SetVector("_Stride",new Vector4(1f/w,0,0,0));Graphics.Blit(light,fog,optics,1);
                optics.SetVector("_Stride",new Vector4(0,1f/h,0,0));Graphics.Blit(fog,light,optics,1);
                optics.SetVector("_Stride",new Vector4(1.48f/w,0,0,0));Graphics.Blit(light,fog,optics,1);
                optics.SetVector("_Stride",new Vector4(0,1.48f/h,0,0));Graphics.Blit(fog,light,optics,1);
                optics.SetTexture("_SoftLight",light);Graphics.Blit(src,dst,optics,2);
            }finally{
                optics.SetTexture("_SoftLight",null);
                RenderTexture.ReleaseTemporary(light);RenderTexture.ReleaseTemporary(fog);
            }
        }
    }
}
