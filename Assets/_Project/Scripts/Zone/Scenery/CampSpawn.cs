using UnityEngine;

namespace DongHwa.Zone
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class CampSpawn : MonoBehaviour
    {
        [Tooltip("이 위치에 등장하는 적. 종류를 바꾸면 미리보기 그림과 크기가 함께 바뀝니다.")]
        public PackRole role;
    }
}
