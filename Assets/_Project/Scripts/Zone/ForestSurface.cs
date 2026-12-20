using UnityEngine;

namespace DongHwa.Zone
{
    // Share the same path and terrain data between Scene view and gameplay.
    [ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
    public sealed class ForestSurface : MonoBehaviour
    {
        Texture2D mask, banks;

        void OnEnable()
        {
            mask = WoodlandMask.Build();
            banks = ForestRoutes.Texture();
            mask.hideFlags = banks.hideFlags = HideFlags.HideAndDontSave;
            var renderer = GetComponent<SpriteRenderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetTexture("_Mask", mask);
            block.SetTexture("_Banks", banks);
            renderer.SetPropertyBlock(block);
        }

        void OnDisable()
        {
            if (TryGetComponent<SpriteRenderer>(out var renderer)) renderer.SetPropertyBlock(null);
            if (Application.IsPlaying(gameObject))
            {
                Destroy(mask);
                Destroy(banks);
            }
            else
            {
                DestroyImmediate(mask);
                DestroyImmediate(banks);
            }
        }
    }
}
