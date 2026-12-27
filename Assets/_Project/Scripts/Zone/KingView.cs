using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace DongHwa.Zone
{
    // The torso uses authored pixel poses. Both hands grip a continuous
    // shaft so the point follows the actual strike between the eight views.
    sealed class KingView : IDisposable
    {
        public enum Act { Idle, Walk, ThrustWindup, Thrust, SweepWindup, Sweep, Call, Recover, Stagger, Death,
            RiftWindup, Rift }
        enum Part { UpperArm, Bracer, Shoulder, BrokenShoulder, Hand, Shaft, Blade, Butt, Ribbon }

        const float Ppu = 64;
        const int Views = 5, Clips = 10, Parts = 9, Layers = 12;
        const float Segment = 38 / Ppu;
        const float Spearhead = 62 / Ppu;
        const float GripSpace = .37f;
        // Same beat as KingBattle.Fall. The last fifth and the lingering ash
        // share a baked sequence after the spear leaves both hands.
        const float FallSeconds = 1.45f, OnFloor = .8f, AshFps = 16f;
        readonly SpriteRenderer body;
        readonly SortingGroup group;
        readonly int[] count = new int[Clips], first = new int[Clips];
        readonly Cell[] cells;
        readonly Sprite[] sprites;
        readonly SpriteRenderer[] layers = new SpriteRenderer[Layers];
        readonly Texture2D atlas;
        readonly int stride, gear;
        int mirror = 1;
        int depth;
        bool havePose, enraged, afterCall;
        float staggerBend, deathEntry, deathStart;
        Act lastAct;
        Vector2 grip, point, entryGrip, entryPoint;
        KingCrown crown;
        Vector2 diadem;
        float crownAngle;

        readonly struct Cell
        {
            public readonly Rect rect;
            public readonly Vector2 pivot, left, right, hold;

            public Cell(BinaryReader reader, int height)
            {
                int x = reader.ReadUInt16(), y = reader.ReadUInt16();
                int w = reader.ReadUInt16(), h = reader.ReadUInt16();
                rect = new Rect(x, height - y - h, w, h);
                pivot = new Vector2((float)reader.ReadUInt16()/w, (float)reader.ReadUInt16()/h);
                left = ReadJoint(reader);
                right = ReadJoint(reader);
                hold = ReadJoint(reader);
            }

            static Vector2 ReadJoint(BinaryReader reader) =>
                new Vector2(reader.ReadInt16()/Ppu, reader.ReadInt16()/Ppu);
        }

        public KingView(SpriteRenderer original)
        {
            body = original;
            atlas = Resources.Load<Texture2D>("King");
            var data = Resources.Load<TextAsset>("KingFrames");
            if (!atlas || !data) throw InvalidSheet();
            using var reader = new BinaryReader(new MemoryStream(data.bytes));
            if (reader.ReadInt32() != 0x3130474b) throw InvalidSheet();
            int total = reader.ReadUInt16();
            if (reader.ReadByte() != Views || reader.ReadByte() != Clips) throw InvalidSheet();
            for (int i = 0; i < Clips; i++)
            {
                first[i] = stride;
                count[i] = reader.ReadByte();
                stride += count[i];
            }
            gear = stride * Views;
            if (gear + Parts >= total) throw InvalidSheet();
            cells = new Cell[total];
            sprites = new Sprite[total];
            for (int i = 0; i < total; i++)
            {
                var cell = new Cell(reader, atlas.height);
                if (cell.rect.yMin < 0 || cell.rect.xMax > atlas.width) throw InvalidSheet();
                cells[i] = cell;
            }
            body.transform.localScale = Vector3.one;
            body.transform.localPosition = Vector3.zero;
            group = body.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID = body.sortingLayerID;
            // One depth against other characters. Individual elements can
            // still pass behind the torso and over a cuff within that group.
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = new GameObject("King joint " + i).AddComponent<SpriteRenderer>();
                layer.transform.SetParent(body.transform, false);
                layer.sortingLayerID = body.sortingLayerID;
                layer.enabled = false;
                layers[i] = layer;
            }
        }

        static Exception InvalidSheet() => new InvalidDataException("Rebuild King and KingFrames with Tools/BakeKing.ps1");

        Sprite Image(int index)
        {
            if (sprites[index]) return sprites[index];
            var c = cells[index];
            var sprite = Sprite.Create(atlas, c.rect, c.pivot, Ppu, 0, SpriteMeshType.FullRect);
            sprite.name = "King_" + index;
            return sprites[index] = sprite;
        }

        void Layer(int index, Part part, Vector2 at, Vector2 axis, int order, float length = 1, bool flip = false)
        {
            var r = layers[index];
            r.enabled = body.enabled;
            r.sprite = Image(gear + (int)part);
            r.flipX = flip;
            r.flipY = axis.x < 0;
            r.sortingOrder = depth + order;
            if (r.sharedMaterial != body.sharedMaterial) r.sharedMaterial = body.sharedMaterial;
            r.color = body.color;
            r.transform.localPosition = at;
            r.transform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg);
            r.transform.localScale = new Vector3(length,1,1);
        }

        static Vector2 Turn(Vector2 v, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
            return new Vector2(x*v.x - y*v.y, y*v.x + x*v.y);
        }

        static float Ease(float a,float b,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        Vector2 Local(Vector2 v) => new Vector2(v.x*mirror,v.y);

        void Arm(int firstLayer, int side, Vector2 shoulder, Vector2 hand, Vector2 shaft, bool far)
        {
            // The elbow bends outward on its own side and straightens as
            // the wrists separate. Foreshortening affects the arm, never the hand.
            Vector2 reach = hand - shoulder;
            float bend = Mathf.Sqrt(Mathf.Max(0, Segment*Segment - reach.sqrMagnitude*.25f));
            Vector2 elbow = (shoulder+hand)*.5f + Vector2.Perpendicular(reach.normalized)*(side*bend*.83f);
            elbow.y = Mathf.Min(elbow.y,Mathf.Max(shoulder.y,hand.y)-.08f);
            Vector2 upper = elbow - shoulder, lower = hand - elbow;
            int start = far ? -8 : 1;
            Layer(firstLayer, Part.UpperArm, shoulder, upper, start, upper.magnitude / Segment);
            Layer(firstLayer+1, Part.Bracer, elbow, lower, start+1, lower.magnitude / Segment);
            Layer(firstLayer+2, enraged ? Part.BrokenShoulder : Part.Shoulder, shoulder, Vector2.right, start+2, 1, side < 0);
            Layer(firstLayer+3, Part.Hand, hand, shaft, 10);
        }

        // Interpolate on the arc around the wrist. A straight lerp passes
        // the point through the hand when returning from the back of a sweep.
        Vector2 Arc(Vector2 from, Vector2 to, float blend)
        {
            Vector2 a = from - grip, b = to - grip;
            float turn = Vector2.SignedAngle(a,b);
            return grip + Turn(a.normalized,turn*blend)*Mathf.Lerp(a.magnitude,b.magnitude,blend);
        }

        // The shaft can slide through the gloves. Pull the grip towards a
        // fully extended wrist without moving the tip off the telegraph.
        void Support(Vector2 shoulder, float offset)
        {
            Vector2 hand = grip + (point - grip).normalized * offset;
            Vector2 reach = hand - shoulder;
            float excess = reach.magnitude - 1.36f;
            if (excess > 0) grip -= reach.normalized * excess;
        }

        public Vector2 Tip => (Vector2)body.transform.position + point;

        public void BodyOffset(Vector2 offset) => body.transform.localPosition = offset;

        public void DrawCrown(float age,bool flashes)
        {
            crown ??= new KingCrown(body);
            crown.Draw(diadem,crownAngle,mirror,age,flashes);
        }

        public void Draw(Act act, Vector2 aim, float progress, bool phaseTwo, Vector2? tipWorld = null,
            float openingLift = 1, float sweepRadius = KingTell.SweepRadius)
        {
            enraged = phaseTwo;
            if (aim.sqrMagnitude < .00001f) aim = Vector2.down;
            else aim.Normalize();
            if (Mathf.Abs(aim.x) > .16f) mirror = aim.x < 0 ? -1 : 1;
            int dir = 2 + Mathf.RoundToInt(Mathf.Atan2(aim.y,Mathf.Abs(aim.x))*4/Mathf.PI);
            group.sortingOrder = depth = body.sortingOrder;
            body.flipX = mirror < 0;
            if (act != lastAct || !havePose)
            {
                entryPoint = point;
                entryGrip = grip;
                afterCall = act == Act.Recover && lastAct == Act.Call;
                if (act == Act.Death)
                {
                    // A fatal blow on a bent knee must not raise him back to standing.
                    deathEntry = lastAct == Act.Stagger ? .34f * staggerBend : 0;
                    deathStart = Time.time - progress * FallSeconds;
                }
                lastAct = act;
            }
            if (afterCall || (act == Act.Call && progress >= 1))
            {
                // The howl has already returned the spear to rest. Breathe
                // while the pack attacks instead of recoiling from a thrust.
                act = Act.Idle;
                progress = Time.time * .82f;
            }
            int clip = (int)act;
            float t = clip < 2 ? Mathf.Repeat(progress,1) : Mathf.Clamp01(progress);
            // The slam lifts the spear using the howl's open shoulders,
            // then drives it into the ground on the thrust's planted foot.
            float pose=t;
            if (act==Act.RiftWindup)
            {
                bool high=t<.8f;
                clip=(int)(high ? Act.Call : Act.ThrustWindup);
                pose=high ? .63f*Ease(0,.80f,t) : Ease(.80f,1,t);
            }
            else if (act==Act.Rift)
            {
                clip=(int)Act.Thrust;
                pose=.46f*Ease(0,.48f,t);
            }
            int frame = Mathf.Min(count[clip]-1,(int)(count[clip]*pose));
            if (act == Act.Stagger)
                staggerBend = Ease(0,.24f,t)*Ease(1,.70f,t);
            if (act == Act.Death)
            {
                if (t >= OnFloor)
                {
                    float elapsed = Mathf.Max(t * FallSeconds, Time.time - deathStart);
                    int ash = (int)((elapsed - OnFloor * FallSeconds) * AshFps);
                    body.sprite = Image(Mathf.Min(cells.Length - 1, gear + Parts + ash));
                    diadem=Local(KingCrown.Fall(1.16f+ash/AshFps,Vector2.zero,ref crownAngle));
                    havePose = true;
                    foreach (var layer in layers) layer.enabled = false;
                    return;
                }
                if (t < .35f) t = Mathf.Lerp(deathEntry,.35f,t/.35f);
                frame = Mathf.RoundToInt((count[clip]-1) * t / OnFloor);
            }
            int index = dir*stride + first[clip] + frame;
            body.sprite = Image(index);
            Cell cell = cells[index];
            if (phaseTwo)
            {
                float sample=(float)frame/(count[clip]-(clip<2 ? 0 : 1));
                diadem=Local(KingCrown.Socket((cell.left+cell.right)*.5f,dir,(Act)clip,sample,out crownAngle));
            }
            Vector2 idle = Local(cell.hold);
            Vector2 rest = idle + new Vector2(mirror*(.86f+.25f*Mathf.Abs(aim.x)),.17f+.32f*aim.y).normalized*2.18f;
            if (phaseTwo) rest += Vector2.down*.42f;
            grip = idle;
            point = rest;
            float release = 0;
            float call = 0;
            switch (act)
            {
                case Act.ThrustWindup:
                case Act.Thrust:
                {
                    float load = act == Act.Thrust ? 1 : Ease(0,.76f,t);
                    float drive = act == Act.Thrust ? Ease(0,.82f,t) : 0;
                    // Hold at the waist and cant the pole to the side for
                    // axial thrusts. A northward tip can be only inches from
                    // the shoulder in screen space, despite a long ground reach.
                    float north = Ease(.68f,.94f,aim.y);
                    float south = Ease(.73f,.99f,-aim.y);
                    float reach = Mathf.Abs(aim.x)*(.36f*drive-.07f);
                    reach -= .32f*Ease(.35f,.62f,-aim.y);
                    reach += .81f*south;
                    reach = Mathf.Lerp(reach,-.16f,Ease(.14f,.62f,aim.y));
                    reach = Mathf.Lerp(reach,.39f,north);
                    float raise = .91f + .13f*(1-drive) - .21f*Ease(.34f,.85f,aim.y);
                    grip = Vector2.Lerp(idle,new Vector2(mirror*reach,raise),load);
                    point = Arc(rest,aim*1.65f,load);
                    break;
                }
                case Act.SweepWindup:
                case Act.Sweep:
                {
                    float load = act == Act.Sweep ? 1 : Ease(0,.74f,t);
                    var ray = Turn(aim,80 - (act == Act.Sweep ? 160*t : 0));
                    Vector2 guard = new Vector2(ray.x*.52f+mirror*.12f,1.04f+ray.y*.43f);
                    if (ray.y > .48f)
                    {
                        float lateral = Mathf.Lerp(1.21f,.37f,Ease(.31f,.90f,aim.y));
                        guard.x = Mathf.Lerp(guard.x,mirror*lateral,Ease(.48f,.95f,ray.y));
                    }
                    grip = Vector2.Lerp(idle,guard,load);
                    point = Arc(rest,ray*sweepRadius,load);
                    break;
                }
                case Act.Walk:
                    // The forward hand checks the weight one half step before the spear tip.
                    grip+=Vector2.up*(.043f*Mathf.Sin(t*2*Mathf.PI));
                    point=rest+Vector2.up*(.115f*Mathf.Sin(t*2*Mathf.PI-.78f));
                    break;
                case Act.Idle:
                    if (openingLift < 1)
                    {
                        float tLift = Ease(0,1,openingLift);
                        grip += Vector2.down*(.29f*(1-tLift));
                        point = Arc(new Vector2(mirror*2.04f,.02f),rest,tLift);
                    }
                    break;
                case Act.Call:
                    call = Ease(0,.43f,t)*Ease(1,.64f,t);
                    grip = Vector2.Lerp(idle,new Vector2(1.07f*mirror,2.01f),call);
                    point = Arc(rest,grip+new Vector2(.25f*mirror,1.93f),call);
                    break;
                case Act.RiftWindup:
                case Act.Rift:
                {
                    float lift=act==Act.Rift ? 1 : Ease(0,.59f,t);
                    float plant=act==Act.Rift ? 1 : Ease(.78f,1,t);
                    Vector2 high=new Vector2(.62f*mirror,2.13f);
                    Vector2 low=new Vector2(.49f*mirror,1.06f);
                    grip=Vector2.Lerp(Vector2.Lerp(idle,high,lift),low,plant);
                    Vector2 poised=high+new Vector2(.34f*mirror,1.73f);
                    point=plant<=0 ? Arc(rest,poised,lift) : Arc(poised,new Vector2(.18f*mirror,.03f),plant);
                    break;
                }
                case Act.Recover:
                case Act.Stagger:
                case Act.Death:
                {
                    bool down = act != Act.Recover;
                    float settle = Ease(0,down ? .29f : .82f,t);
                    release = act == Act.Death ? Ease(.35f,.76f,t) : 0;
                    Vector2 ready = down ? idle+Vector2.down*.46f : idle;
                    grip = Vector2.Lerp(havePose ? entryGrip : idle,ready,settle);
                    Vector2 low = new Vector2(mirror*1.92f,.025f);
                    point = Arc(havePose ? entryPoint : rest, down ? low : rest,settle);
                    if (act == Act.Stagger)
                    {
                        float up = Ease(.70f,1,t);
                        grip = Vector2.Lerp(grip,idle,up);
                        point = Vector2.Lerp(point,rest,up);
                    }
                    if (release > 0)
                    {
                        grip = Vector2.Lerp(grip,new Vector2(.24f*mirror,-.20f),release);
                        point = Vector2.Lerp(point,new Vector2(2.34f*mirror,-.28f),release);
                    }
                    break;
                }
            }
            if (tipWorld.HasValue)
                point = tipWorld.Value - (Vector2)body.transform.position;
            if (act is Act.Thrust or Act.ThrustWindup or Act.Sweep or Act.SweepWindup or Act.Recover or Act.RiftWindup or Act.Rift)
            {
                float offset = Mathf.Min(GripSpace,(point - grip).magnitude * .28f);
                Support(Local(cell.left), -offset);
                Support(Local(cell.right), offset);
            }
            havePose = true;
            Vector2 axis = (point - grip).normalized;
            if (axis.sqrMagnitude < .1f) axis = aim;
            float span = (point-grip).magnitude;
            float spacing = Mathf.Min(GripSpace,span*.28f);
            Vector2 rear = grip - axis*spacing, fore = grip + axis*spacing;
            if (call > 0) rear = Vector2.Lerp(rear,new Vector2(-1.26f*mirror,2.38f),call);
            if (release > 0)
            {
                rear = Vector2.Lerp(rear,new Vector2(-.25f*mirror,.07f),release);
                fore = Vector2.Lerp(fore,new Vector2(.91f*mirror,.11f),release);
            }
            Arm(0, -mirror, Local(cell.left), rear, axis, false);
            Arm(4, mirror, Local(cell.right), fore, axis, dir >= 1 || release > .6f);
            // Keep spearhead and counterweight proportions intact. Project
            // the head shorter only when it is aimed directly into the camera.
            float pole = Mathf.Lerp(1.10f,.57f,Ease(.3f,.82f,-axis.y));
            Vector2 butt = grip - axis*pole;
            float scale = Mathf.Min(1,span*.66f/Spearhead);
            float length = span + pole - .78f*scale;
            Layer(8, Part.Shaft, butt, axis, 5, length/3);
            Layer(9, Part.Blade, point, axis, 6, scale);
            Layer(10, Part.Butt, butt, -axis, 6);
            Layer(11, Part.Ribbon, point-axis*(.88f*scale), axis, 7, .8f);
            if (axis.y > .66f) layers[11].flipY = mirror < 0;
        }

        public void Dispose()
        {
            crown?.Dispose();
            foreach (var r in layers) if (r) UnityEngine.Object.Destroy(r.gameObject);
            foreach (var s in sprites) if (s) UnityEngine.Object.Destroy(s);
            if (group) UnityEngine.Object.Destroy(group);
        }
    }
}
