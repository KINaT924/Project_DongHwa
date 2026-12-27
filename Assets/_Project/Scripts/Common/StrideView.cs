using UnityEngine;

namespace DongHwa.Common
{
    // Pixel152 includes hands, boots and the carried weapon. A single renderer owns the full pose.
    public sealed class StrideView
    {
        public const int Directions = 8, Steps = 12;
        public const float HoodPpu = 64f, HeroPpu = HoodPpu * 1.3f;
        const int Size = 152, FallFrames = 14;
        const float Sector = 360f / Directions, Overlap = 3f;
        readonly SpriteRenderer body;
        readonly bool hood;
        readonly HeroineSprites sprites;
        Texture2D fallSheet;
        Sprite[] falls;
        float angle, phase;
        bool initialized;
        public int Row { get; private set; }
        public int StepIndex { get; private set; }
        public bool HoodDown { get; set; }

        public StrideView(SpriteRenderer renderer, bool hood = false)
        {
            body = renderer;
            this.hood = hood;
            sprites = Resources.Load<HeroineSprites>("HeroineSprites");
            if (!sprites) throw new System.InvalidOperationException("Missing Pixel152 sprite references.");
        }

        static float Angle(Vector2 look) => Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg;
        static int Nearest(float degrees) => Mathf.FloorToInt(Mathf.Repeat(degrees + Sector / 2, 360) / Sector) % Directions;

        public void Reset(Vector2 look)
        {
            angle = Angle(look);
            Row = Nearest(angle);
            phase = 0;
            initialized = true;
        }

        void Face(float degrees)
        {
            angle = Mathf.Repeat(degrees, 360);
            if (Mathf.Abs(Mathf.DeltaAngle(Row * Sector, angle)) > Sector / 2 + Overlap)
                Row = Nearest(angle);
        }

        public void ActionPose(Vector2 aim, float progress)
        {
            if (!initialized) Reset(aim);
            Face(Mathf.LerpAngle(angle, Angle(aim), progress));
        }

        public void Draw(Vector2 look, Vector2 displacement, float dt)
        {
            if (!initialized) Reset(look);
            if (look.sqrMagnitude > .0001f)
                Face(Mathf.MoveTowardsAngle(angle, Angle(look), 1080 * dt));
            body.flipX = false;
            StepIndex = Step(displacement);
            body.sprite = sprites.Pose(hood, HoodDown, Row, StepIndex);
        }

        // Direction changes retain the current footfall. A stopped actor uses the authored idle.
        int Step(Vector2 displacement)
        {
            float distance = displacement.magnitude;
            if (distance <= .0001f) return -1;
            phase = Mathf.Repeat(phase + distance / 1.3f, 1);
            return Mathf.Min(Steps - 1, Mathf.FloorToInt(phase * Steps));
        }

        public void DrawInjured(Vector2 displacement, float dt)
        {
            if (!initialized || Row != 2 || dt == 0) Reset(Vector2.up);
            body.sprite = sprites.Injured(Step(displacement));
        }

        public void DrawStagger(float seconds) => body.sprite = sprites.Stagger(seconds);
        public void DrawPush(float force) => body.sprite = sprites.Push(force);

        // The interior fall and the cleaned version played in reverse start from the
        // original north-facing poses. Only the hall needs these runtime slices.
        public void DrawCollapse(float progress, bool healed = false)
        {
            if (!fallSheet)
            {
                fallSheet = Resources.Load<Texture2D>("HeroCollapse152");
                if (!fallSheet || fallSheet.width != Size * FallFrames || fallSheet.height != Size * 2)
                    throw new System.InvalidOperationException("Rebuild HeroCollapse152 using Tools/BakeCollapse152.ps1.");
                falls = new Sprite[2 * FallFrames];
            }
            int column = Mathf.RoundToInt(Mathf.Clamp01(progress) * (FallFrames - 1));
            int index = column + (healed ? FallFrames : 0);
            if (!falls[index])
            {
<<<<<<< HEAD
                var rect = new Rect(column * Size, healed ? 0 : Size, Size, Size);
                var cell = Sprite.Create(fallSheet, rect, new Vector2(.5f, 16f / Size), HeroPpu, 0, SpriteMeshType.FullRect);
                cell.name = (healed ? "Rise152_" : "Fall152_") + column.ToString("00");
                falls[index] = cell;
=======
                int sign=i==0?1:-1;
                float x=sign*(spread+axis.x*stride*reach);
                float y=sign*(axis.y*stride*(3.8f-.8f*reverse)-forward.x*1.15f)
                    +Mathf.Max(0,sign*rise)*(3f-.75f*side);
                var boot=boots[i];
                boot.transform.localPosition=new Vector3(Mathf.Round(x*pixelScale),Mathf.Round(y*pixelScale),0)/ppu;
                // Pivot at the ankle. Keep the top of the moving leg under the skirt when strafing.
                float ankleOffset = (x-sign*spread)*pixelScale;
                float lean = Mathf.Clamp(Mathf.Atan2(ankleOffset,13f)*Mathf.Rad2Deg,-23,23);
                boot.transform.localRotation = Quaternion.Euler(0,0,lean);
                boot.sortingOrder=body.sortingOrder-(y>0 ? 2:1);
                boot.color=body.color;
                boot.sprite=shoe;
                boot.enabled=true;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            }
            body.sprite = falls[index];
        }

        public void Hide() => initialized = false;

        public void Dispose()
        {
            if (falls == null) return;
            foreach (var frame in falls) if (frame) Object.Destroy(frame);
        }
    }
}
