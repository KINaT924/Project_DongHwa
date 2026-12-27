using UnityEngine;

namespace DongHwa.Zone
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class CampObstacle : MonoBehaviour
    {
        public CampKind kind;
        [Tooltip("배율 1 기준 발밑 충돌 크기. 그림의 위쪽은 통과할 수 있습니다.")]
        public Vector2 footprint = Vector2.one;
        Vector2 Size => new(Mathf.Max(.01f,Mathf.Abs(footprint.x*transform.lossyScale.x)),
                            Mathf.Max(.01f,Mathf.Abs(footprint.y*transform.lossyScale.y)));

        internal CampProp CreateProp() => new(kind,transform.position.x,transform.position.y,Size.x,Size.y);

        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(1,.8f,.25f);
            Gizmos.DrawWireCube(transform.position,Size);
        }
    }
}
