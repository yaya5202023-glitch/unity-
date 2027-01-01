using UnityEngine;
namespace Weijing.Room307
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class RoomGrade : MonoBehaviour
    {
        public Shader filterShader;
        [Range(0,1)]public float cool=.72f;
        [Range(.4f,2)]public float exposure=1.05f;
        Material fx;
        [System.NonSerialized] public Texture focusMask;
        [System.NonSerialized] public bool title;
        [System.NonSerialized] public float titleClock,focalDistance;
        [System.NonSerialized] public float study;
        [System.NonSerialized] public bool fixedStudy,schoolFilm;
        void OnRenderImage(RenderTexture src,RenderTexture dst)
        {
            if(!filterShader||!filterShader.isSupported){Graphics.Blit(src,dst);return;}
            if(!fx)fx=new Material(filterShader){hideFlags=HideFlags.HideAndDontSave};
            fx.SetFloat("_Cool",cool);fx.SetFloat("_Exposure",exposure);
            fx.SetTexture("_Mask",focusMask?focusMask:Texture2D.blackTexture);
            bool film=schoolFilm&&fx.passCount>=3;
            fx.SetFloat("_SchoolFilm",film?1:0);
            fx.SetFloat("_Title",title?1:0);
            fx.SetFloat("_TitleTime",titleClock);
            fx.SetFloat("_FocusDistance",focalDistance);
            fx.SetFloat("_Highlight",focusMask?1:0);
            fx.SetFloat("_Study",study);
            fx.SetFloat("_Fixed",fixedStudy?1:0);
            // Resolve the out-of-focus background once at reduced resolution. Keeping
            // the kernel fixed in screen space prevents crawling over the window bars.
            if((study<=.001f&&!film)||fx.passCount<3){Graphics.Blit(src,dst,fx,0);return;}
            int divisor=src.height<720?2:4;
            int w=Mathf.Max(1,src.width/divisor),h=Mathf.Max(1,src.height/divisor);
            var half=RenderTexture.GetTemporary(w,h,0,src.format);
            var scratch=RenderTexture.GetTemporary(w,h,0,src.format);
            try{
                half.filterMode=scratch.filterMode=FilterMode.Bilinear;
                half.wrapMode=scratch.wrapMode=TextureWrapMode.Clamp;
                float radius=film?Mathf.Lerp(.00265f,.0041f,study):.00446f*study*(fixedStudy?.81f:1);
                fx.SetVector("_Spread",new Vector4(.25f/w,.25f/h,0,0));
                Graphics.Blit(src,half,fx,1);
                fx.SetVector("_Spread",new Vector4(radius*src.height/src.width,0,0,0));
                Graphics.Blit(half,scratch,fx,2);
                fx.SetVector("_Spread",new Vector4(0,radius,0,0));
                Graphics.Blit(scratch,half,fx,2);
                fx.SetTexture("_Soft",half);
                Graphics.Blit(src,dst,fx,0);
            }finally{
                fx.SetTexture("_Soft",null);
                RenderTexture.ReleaseTemporary(scratch);
                RenderTexture.ReleaseTemporary(half);
            }
        }
        void OnDisable(){if(fx){if(Application.isPlaying)Destroy(fx);else DestroyImmediate(fx);}}
    }
}
