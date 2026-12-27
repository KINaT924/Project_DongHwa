using UnityEngine;

namespace DongHwa.Zone
{
    // The table transform anchors the artwork and the approach path together.
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class CottageFurniture : MonoBehaviour
    {
        [Tooltip("왼쪽부터 대검, 한손검, 쌍검. 자식 Transform으로 위치와 크기를 조절합니다.")]
        public SpriteRenderer[] offerings = new SpriteRenderer[3];
        public SpriteRenderer[] candles = new SpriteRenderer[2];
        public Sprite closedEyes, discovery;
        internal bool IsComplete => closedEyes && discovery &&
            offerings?.Length==3 && System.Array.TrueForAll(offerings,x=>x && x.sprite) &&
            candles?.Length==2 && System.Array.TrueForAll(candles,x=>x && x.sprite);
        [Tooltip("모험가의 발이 이동할 수 있는 오두막 범위입니다.")]
        public Rect walkingArea = new(-4.45f,-4.9f,10.45f,6.45f);
        [Min(.1f)] public float standOff = 2.76f;
        [Min(.1f)] public float reach = 1.16f;
        [Min(.1f)] public float halfWidth = 2.32f;
        public Vector2 Front => new(transform.position.x,
            Mathf.Clamp(transform.position.y - standOff,walkingArea.yMin,walkingArea.yMax));

        internal bool IsNear(Vector2 feet) =>
            Mathf.Abs(feet.x-Front.x)<=halfWidth && feet.y>=Front.y-reach;
        internal int Closest(float x)
        {
            int selected=0;
            for (int i=1; i<offerings.Length; i++)
                if (Mathf.Abs(offerings[i].transform.position.x-x)<Mathf.Abs(offerings[selected].transform.position.x-x))
                    selected=i;
            return selected;
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.5f,1,.8f);
            Gizmos.DrawWireCube(walkingArea.center,walkingArea.size);
            Gizmos.color=new Color(1,.8f,.25f);
            Gizmos.DrawWireCube(Front-Vector2.up*(reach*.5f),new Vector2(halfWidth*2,reach));
        }
    }
}
