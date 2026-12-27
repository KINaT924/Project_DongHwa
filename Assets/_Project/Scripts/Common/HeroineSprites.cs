using UnityEngine;

namespace DongHwa.Common
{
    // Direct references to the sliced sprites in ScarfHeroine8Way/Pixel152.
    // Each costume starts with eight idle poses, then eight 12-frame rows.
    public sealed class HeroineSprites : ScriptableObject
    {
        [SerializeField] Sprite[] heroine, hoodUp, hoodDown;
        [SerializeField] Sprite injuredIdle;
        [SerializeField] Sprite[] injuredWalk, stagger, push;

        internal Sprite Pose(bool hood, bool lowered, int row, int step)
        {
            var set = !hood ? heroine : lowered ? hoodDown : hoodUp;
            return set[step < 0 ? row : StrideView.Directions + row * StrideView.Steps + step];
        }
        internal Sprite Injured(int step) => step < 0 ? injuredIdle : injuredWalk[step];
        internal Sprite Stagger(float time) => stagger[Mathf.Clamp(Mathf.FloorToInt(time * 14), 0, stagger.Length - 1)];
        internal Sprite Push(float force) => push[Mathf.RoundToInt(Mathf.Clamp01(force) * (push.Length - 1))];
    }
}
