using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    // Full-body art faces east. Keep the combat facing convention at the renderer boundary.
    internal static class HuntAtlas
    {
        static readonly string[] Names={"Gaunt","Silken","Ironjaw","Cervine","Hornwarden","Peltbow"};
        // Sole contact as a percentage down each cell, including the prone poses.
        static readonly int[,] Floor={
            {80,81,80,80,83,83,83,85,76,67,79,77,79,78,78,78},
            {83,83,83,83,85,86,86,79,81,73,83,82,85,83,83,81},
            {81,81,81,81,88,90,88,83,81,67,79,83,85,80,79,81},
            {82,81,82,83,86,88,88,84,80,74,83,83,82,82,82,84},
            {94,93,90,94,95,95,93,93,88,75,90,86,90,84,82,85},
            {90,92,90,90,90,90,91,91,88,79,87,88,86,86,88,88}
        };
        static readonly int[] Pose={0,4,4,6,8,9,10,11,6,7,9,10,12,13,14,15,1,2,3,5};
        static readonly int[] Horn={0,1,0,6,0,1,2,3,6,7,9,10,12,13,14,15,4,5,5,0};
        static readonly int[] Bow={0,1,4,5,0,1,2,3,6,6,6,5,12,13,14,15,0,0,0,0};
        // The additional action sheet is trimmed per pose, never scaled to
        // the bounding box of an individual frame. Ground contact is y=0.
        static void AppendCycle(int row,Sprite[] frames,List<Sprite> owned)
        {
            string name="Bramble"+Names[row];
            var file=Resources.Load<TextAsset>(name);
            var atlas=Resources.Load<Texture2D>(name);
            if(!file || !atlas || file.bytes.Length!=128)
                throw new System.InvalidOperationException("Missing pack art "+name);
            byte[] data=file.bytes;
            int Read(int at)=>System.BitConverter.ToUInt16(data,at);
            float ppu=row switch {0=>136,1=>144,2=>138,3=>138,4=>117,_=>115};
            for(int pose=0;pose<16;pose++)
            {
                int k=pose*8;
                int x=Read(k),top=Read(k+2),w=Read(k+4),h=Read(k+6);
                // The tip of the commander's gauntlet and the tip of his
                // fallen cloak overlap horizontally, but not vertically.
                if(row==4 && pose==13)w=630-x;
                float lift=pose==1?.105f:pose==3?.065f:0;
                var pivot=new Vector2(row==4 && pose==10?.414f:.50f,Mathf.Clamp01((6-lift*ppu)/h));
                var s=Sprite.Create(atlas,new Rect(x,atlas.height-top-h,w,h),pivot,ppu,0,SpriteMeshType.FullRect);
                if(row==4 && (pose==13 || pose==14))
                {
                    // Clip the opposite corner at the gutter between the two silhouettes.
                    float low=atlas.height-top-h;
                    float seam=atlas.height-1115-low;
                    if(pose==13)s.OverrideGeometry(new[]{new Vector2(0,0),new Vector2(w-45,0),new Vector2(w,seam+10),new Vector2(w,h),new Vector2(0,h)},
                        new ushort[]{0,1,2,0,2,3,0,3,4});
                    else s.OverrideGeometry(new[]{new Vector2(0,0),new Vector2(w,0),new Vector2(w,h),new Vector2(58,h),new Vector2(0,seam+5)},
                        new ushort[]{0,1,2,0,2,3,0,3,4});
                }
                s.name=$"Bramble_{row}_{pose:00}";
                frames[20+pose]=s;
                owned.Add(s);
            }
        }

        internal static bool Native(string texture) => System.Array.IndexOf(Names,texture)>=0;

        internal static Sprite[] Create(int row,List<Sprite> owned)
        {
            var sheet=Resources.Load<Texture2D>(Names[row]);
            int side=sheet.width/4;
            var indices=row==4?Horn:row==5?Bow:Pose;
            var frames=new Sprite[indices.Length+16];
            for(int i=0;i<indices.Length;i++)
            {
                int cell=indices[i];
                var source=new Rect(cell%4*side,(3-cell/4)*side,side,side);
                var pivot=new Vector2(.5f,1f-Floor[row,cell]*.01f);
                var s=Sprite.Create(sheet,source,pivot,side/(row==4?2.52f:row==5?2.61f:2.24f),0,SpriteMeshType.FullRect);
                s.name=$"Briar_{row}_{i:00}";
                owned.Add(s);
                frames[i]=s;
            }
            AppendCycle(row,frames,owned);
            return frames;
        }
    }
}
