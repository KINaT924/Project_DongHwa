using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Common
{
    // OS font instances are session resources. Rebind them after scene loading
    // in both the editor and the player. Keep any font assigned as an asset.
    [ExecuteAlways]
    public sealed class SceneText : Text
    {
        [SerializeField] bool useDisplay;

        public bool UseDisplay
        {
            get => useDisplay;
            set
            {
                useDisplay = value;
                BindFont();
            }
        }

        protected override void OnEnable()
        {
            if (!font) BindFont();
            base.OnEnable();
        }

        void BindFont()
        {
            var face = useDisplay ? KoreanFont.Display : KoreanFont.Get(fontSize);
            if (face) face.hideFlags |= HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            font = face;
        }
    }
}
