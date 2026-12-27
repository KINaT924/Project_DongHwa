using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DongHwa.Zone
{
    // Rows 0–4 are full-body commander poses. The next three are fitted
    // to the muzzle, shoulders and back of each WolfMotion frame.
    sealed class PackView : IDisposable
    {
        const int Width = 128, Height = 112, Frames = 20, LeaderViews = 5;
        readonly PackRole role;
        readonly SpriteRenderer body, gear, beacon, ripple, pointer;
        readonly Texture2D atlas,ranger;
        readonly bool integrated;
        readonly Sprite[] fullBody;
        readonly Sprite[] cells;
        readonly SortingGroup group;
        readonly Sprite mark, single, pair;
        readonly int trimRow;

        public PackView(PackRole role, SpriteRenderer actor, Sprite[] fullBody=null)
        {
            this.role = role;
            this.fullBody=fullBody;
            body = actor;
            integrated=body.sprite && (body.sprite.texture.name=="BriarBeasts" || HuntAtlas.Native(body.sprite.texture.name));
            atlas = Resources.Load<Texture2D>("PackLeaders");
            if (!atlas || atlas.width != Width * Frames || atlas.height != Height * 8)
                throw new InvalidOperationException("Regenerate PackLeaders.png with Tools/BakePackLeaders.ps1.");
            if (role != PackRole.Flanker)
            {
                pointer = Layer("Next lunge",body.transform.parent,-5899);
                single = Sprite.Create(atlas, Cell(5,role == PackRole.Brute ? 17 : 19),
                    Vector2.one * .5f, 72, 0, SpriteMeshType.FullRect);
                if (role == PackRole.Elite)
                    pair = Sprite.Create(atlas, Cell(5,18), Vector2.one * .5f, 72, 0, SpriteMeshType.FullRect);
            }
            if (role == PackRole.Archer)
            {
                if(fullBody==null) ranger=Resources.Load<Texture2D>("BriarArchers");
                cells = new Sprite[LeaderViews * Frames];
                return;
            }
            if (role == PackRole.Commander)
            {
                cells = new Sprite[LeaderViews * Frames];
                mark = Sprite.Create(atlas, Cell(5,16), Vector2.one * .5f, 84, 0, SpriteMeshType.FullRect);
                beacon = Layer("Reinforcement mark",body.transform.parent,-5890);
                ripple = Layer("Horn call",body.transform.parent,-5889);
                beacon.sprite = ripple.sprite = mark;
                return;
            }

            cells = new Sprite[16];
            trimRow = role switch { PackRole.Flanker => 5, PackRole.Brute => 6, _ => 7 };
            group = actor.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID = body.sortingLayerID;
            gear = Layer(role + " gear",body.transform,1);
            gear.sortingLayerID = body.sortingLayerID;
        }

        SpriteRenderer Layer(string name, Transform parent, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent,false);
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        Rect Cell(int row, int col) =>
            new Rect(Width*col, atlas.height - (row+1)*Height, Width, Height);

        Sprite Image(int row, int frame)
        {
            bool leader = role == PackRole.Commander || role == PackRole.Archer;
            int index = leader ? frame + row*Frames : frame;
            if (!cells[index])
            {
                var pivot = new Vector2(.5f, 12f/Height);
                var sprite = Sprite.Create(ranger?ranger:atlas, ranger?
                    new Rect(frame*Width,ranger.height-(row+1)*Height,Width,Height):Cell(row,frame), pivot, leader ? 44 : 32, 0, SpriteMeshType.FullRect);
                sprite.name = $"{role}_{row}_{frame:00}";
                cells[index] = sprite;
            }
            return cells[index];
        }

        public void Pose(int frame, Vector2 look, bool falling)
        {
            if (role == PackRole.Commander || role == PackRole.Archer)
            {
                if (!falling && Mathf.Abs(look.x) > .10f) body.flipX = look.x < 0;
                int row = 2 + Mathf.RoundToInt(Mathf.Atan2(look.y, Mathf.Abs(look.x)) * 4 / Mathf.PI);
                body.sprite = fullBody!=null ? fullBody[frame] : Image(row, frame);
                return;
            }
            group.sortingOrder = body.sortingOrder;
            if(integrated) { gear.enabled=false; return; }
            gear.sortingOrder = body.sortingOrder + 1;
            gear.enabled = body.enabled;
            gear.sprite = Image(trimRow, frame);
            gear.flipX = body.flipX;
            gear.color = body.color;
            if (gear.sharedMaterial != body.sharedMaterial) gear.sharedMaterial = body.sharedMaterial;
        }

        // Two points before a returning strike, one after the turn. Keep the
        // indicator inside the painted reach, including at the room boundary.
        public void Warning(bool active, bool doubles, Vector2 aim, float reach, float load)
        {
            if (!pointer) return;
            pointer.enabled = active;
            if (!active) return;
            pointer.sprite = doubles ? pair : single;
            pointer.transform.right = aim;
            pointer.transform.localPosition = aim * (reach * (.48f + .10f*load));
            float width = Mathf.Min(1, reach * .65f);
            pointer.transform.localScale = new Vector3(width, .92f + .12f*load, 1);
            pointer.color = new Color(1, 1, 1, .56f + .44f*load);
        }

        public void Call(bool calling, float time, Vector2 location, bool canReinforce)
        {
            ripple.enabled = calling;
            beacon.enabled = calling && canReinforce;
            if (!calling) return;
            beacon.transform.position = location;
            float beat = Mathf.Repeat(time*3, 1);
            float breadth = Mathf.Lerp(1.7f, .85f, time);
            beacon.transform.localScale = new Vector3(breadth, breadth*.59f, 1);
            beacon.color = new Color(1, 1, 1, .62f+.38f*time);
            ripple.transform.localScale = new Vector3(1.6f + 2*beat, .82f + beat, 1);
            ripple.color = new Color(1, .91f, .76f, 1-beat);
        }

        public void Dispose()
        {
            foreach (var s in cells) if (s) UnityEngine.Object.Destroy(s);
            if (mark) UnityEngine.Object.Destroy(mark);
            if (single) UnityEngine.Object.Destroy(single);
            if (pair) UnityEngine.Object.Destroy(pair);
        }
    }
}
