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
        CarryPage carry;
        public bool Sidestepping { get; private set; }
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
            Sidestepping=false;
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

        // The prologue, the collapse and the prototype stories still use
        // the original 152px cells. Only Run / HuntingCamp request a loadout.
        public void Draw(Vector2 look, Vector2 displacement, float dt, int equipment=-1)
        {
            if (!initialized) Reset(look);
            if (look.sqrMagnitude > .0001f)
                Face(Mathf.MoveTowardsAngle(angle, Angle(look), 1080 * dt));
            body.flipX = false;
            if(equipment<0)
            {
                StepIndex=Step(displacement);
                body.sprite=sprites.Pose(hood,HoodDown,Row,StepIndex);
                return;
            }
            float heading=Row*Sector*Mathf.Deg2Rad;
            Vector2 forward=new(Mathf.Cos(heading),Mathf.Sin(heading));
            float along=Vector2.Dot(displacement,forward);
            // Match the near boot of the three left-facing drawings.
            float across=(forward.y*displacement.x-forward.x*displacement.y)*(forward.x<-.01f?-1:1);
            if(displacement.sqrMagnitude>.00000001f)
            {
                float threshold=Sidestepping?.86f:1.16f;
                Sidestepping=Mathf.Abs(across)>threshold*Mathf.Abs(along);
            }
            StepIndex=Step(displacement,(Sidestepping?across:along)<0?-1:1);
            body.sprite=Page(equipment).Pose(Row,StepIndex,Sidestepping);
        }

        internal Sprite Layer(int equipment,int row,int layer)=>Page(equipment).Cell(200+3*row+layer);

        CarryPage Page(int equipment)
        {
            int page=hood?equipment+(HoodDown?30:0):0;
            if(carry==null || carry.Id!=page)
            {
                carry?.Dispose();
                carry=new CarryPage(page);
            }
            return carry;
        }

        // Direction changes retain the current footfall. A stopped actor uses the authored idle.
        int Step(Vector2 displacement,int sign=1)
        {
            float distance = displacement.magnitude;
            if (distance <= .0001f) return -1;
            phase = Mathf.Repeat(phase + sign*distance / 1.3f, 1);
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
                var rect = new Rect(column * Size, healed ? 0 : Size, Size, Size);
                var cell = Sprite.Create(fallSheet, rect, new Vector2(.5f, 16f / Size), HeroPpu, 0, SpriteMeshType.FullRect);
                cell.name = (healed ? "Rise152_" : "Fall152_") + column.ToString("00");
                falls[index] = cell;
            }
            body.sprite = falls[index];
        }

        public void Hide() => initialized = false;

        public void Dispose()
        {
            carry?.Dispose();
            carry=null;
            if (falls == null) return;
            foreach (var frame in falls) if (frame) Object.Destroy(frame);
        }
    }

    // One packed page per costume, weapon and forge level. Layout records
    // have the same native-pixel pivot and byte order as CombatFrames.
    sealed class CarryPage : System.IDisposable
    {
        public readonly int Id;
        readonly Texture2D sheet;
        readonly byte[] cells;
        readonly Sprite[] cache=new Sprite[8+8*24+8*3];

        public CarryPage(int id)
        {
            Id=id;
            string path="Carry/Gait"+id.ToString("D2");
            sheet=Resources.Load<Texture2D>(path);
            var layout=Resources.Load<TextAsset>(path);
            cells=layout?layout.bytes:null;
            if(!sheet || cells==null || cells.Length!=8*cache.Length)
                throw new System.InvalidOperationException("Rebuild "+path+" using BakeCombat.ps1 -Carry.");
        }

        public Sprite Pose(int row,int step,bool side)
        {
            int index=step<0?row:8+24*row+(side?12:0)+step;
            return Cell(index);
        }

        public Sprite Cell(int index)
        {
            if(cache[index])return cache[index];
            int i=8*index;
            int x=cells[i]+256*cells[i+1],y=cells[i+2]+256*cells[i+3],w=cells[i+4],h=cells[i+5];
            var pivot=new Vector2((float)cells[i+6]/w,(float)cells[i+7]/h);
            var cell=Sprite.Create(sheet,new Rect(x,sheet.height-y-h,w,h),pivot,
                Id==0?StrideView.HeroPpu:StrideView.HoodPpu,0,SpriteMeshType.FullRect);
            cell.name=sheet.name+"_"+index;
            return cache[index]=cell;
        }

        public void Dispose()
        {
            foreach(var cell in cache)
            {
                if(!cell)continue;
                if(Application.isPlaying)Object.Destroy(cell);
                else Object.DestroyImmediate(cell);
            }
        }
    }
}
