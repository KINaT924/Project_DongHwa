using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    // Optional art direction on top of the seeded layout. The map and room state stay procedural.
    [DisallowMultipleComponent]
    public sealed class ForestLayouts : MonoBehaviour
    {
        [Serializable]
        public sealed class Move
        {
            public CampKind kind;
            public int occurrence;
            public Vector2 offset;
        }

        [Serializable]
        public sealed class Room
        {
            public RoomKind kind;
            public Reach terrain;
            public ForestSite site;
            public Texture2D background;
            public List<Move> moves = new();
        }

        public List<Room> rooms = new();

        internal Room Find(CampField field) => rooms.Find(r => r != null &&
            r.kind == field.Kind && r.terrain == field.Terrain && r.site == field.Site);

        public static bool Movable(CampKind kind) => kind is CampKind.Tree or CampKind.Willow
            or CampKind.Rock or CampKind.Stump or CampKind.Marker or CampKind.Cairn;

        public void ApplyProps(CampField field)
        {
            if (field.Woods && !field.Royal && Find(field) is Room entry)
                field.ApplyMoves(entry.moves);
        }

        public void ApplyGround(CampField field, SpriteRenderer ground, CampScenery scenery)
        {
            if (field.Woods && Find(field) is Room entry && entry.background)
                scenery.ReplaceFloor(ground, entry.background);
        }
    }

    public sealed partial class CampField
    {
        bool layoutApplied;

        internal void ApplyMoves(List<ForestLayouts.Move> moves)
        {
            if (!prepared || layoutApplied) return;
            layoutApplied = true;
            for (int index = 0; index < props.Length; index++)
            {
                CampProp p = props[index];
                if (!ForestLayouts.Movable(p.Kind)) continue;
                int occurrence = 0;
                for (int j = 0; j < index; j++)
                    if (props[j].Kind == p.Kind) occurrence++;
                var move = moves.Find(m => m != null && m.kind == p.Kind && m.occurrence == occurrence);
                if (move == null || !(move.offset.sqrMagnitude > 0 && move.offset.sqrMagnitude <= 4)) continue;
                var point = p.Center + move.offset;
                var half = p.Size * .5f;
                // Both centre lanes, entry points, water, interactables and AI clearance are reserved.
                bool Near(Vector2 q, float gap) => Mathf.Abs(point.x-q.x) < half.x + gap &&
                    Mathf.Abs(point.y-q.y) < half.y + gap;
                if (Mathf.Abs(point.x) < half.x + 1.5f || Mathf.Abs(point.y) < half.y + 1.25f ||
                    Mathf.Abs(point.x) + half.x > PlayArea.xMax - 1.25f ||
                    Mathf.Abs(point.y) + half.y > PlayArea.yMax - 1.25f ||
                    Site != ForestSite.None && Near(SitePoint, 2.5f) ||
                    Objective != null && Near(Objective.Center, 2f) ||
                    Array.Exists(Exits, q => Near(q, 3f)) || Array.Exists(Snares, q => Near(q, 1.4f)) ||
                    Array.Exists(props, q => q != p &&
                        Mathf.Abs(point.x-q.Center.x) < half.x + q.Size.x*.5f + 1.2f &&
                        Mathf.Abs(point.y-q.Center.y) < half.y + q.Size.y*.5f + 1.2f)) continue;
                // Replace the footprint before scenery is built. The renderer and AI read the same point.
                props[index] = new CampProp(p.Kind, point.x, point.y, p.Size.x, p.Size.y);
                dirty = true;
            }
        }
    }

    public sealed partial class CampScenery
    {
        internal void ReplaceFloor(SpriteRenderer ground, Texture2D image)
        {
            var size = ground.sprite.bounds.size;
            var sprite = Sprite.Create(image, new Rect(0, 0, image.width, image.height),
                new Vector2(.5f, .5f), Ppu, 0, SpriteMeshType.FullRect);
            cuts.Add(sprite);
            ground.sprite = sprite;
            Vector3 scale = ground.transform.localScale;
            ground.transform.localScale = new Vector3(scale.x * size.x / sprite.bounds.size.x,
                scale.y * size.y / sprite.bounds.size.y, scale.z);
        }

#if UNITY_EDITOR
        // PreviewRenderUtility releases the hierarchy. Its transient Sprite.Create cuts are separate.
        internal void ReleaseLayoutPreview()
        {
            foreach (var sprite in cuts)
                if (sprite) UnityEngine.Object.DestroyImmediate(sprite);
            cuts.Clear();
        }
#endif
    }
}
