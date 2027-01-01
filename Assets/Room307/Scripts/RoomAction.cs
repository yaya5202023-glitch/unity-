using UnityEngine;
using UnityEngine.Events;
namespace Weijing.Room307
{
    public sealed class RoomAction:MonoBehaviour
    {
        public string id,kind,caption;
        [Min(.1f)] public float reach=1.65f;
        [Tooltip("接入自己的对话、剧情或物品事件")] public UnityEvent onUse=new UnityEvent();
        public Vector3 Focus {
            get {
                if(kind=="hinge")return transform.parent.TransformPoint(.64f,1.28f,0f);
                return transform.position+(kind=="seat"?Vector3.up*.26f:Vector3.zero);
            }
        }
    }
}
