using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    // Only the two selected pages can enter memory. No lookups while swinging.
    internal sealed class InscribedStroke
    {
        public readonly Temper Art;
        readonly int first,count;
        readonly Texture2D[] sheets;
        readonly byte[] layout;
        readonly Sprite[] frames;
        internal readonly byte[] Trace;

        internal InscribedStroke(Temper art)
        {
            Art=art;
            string file="Gloam/Stroke"+(int)art;
            var asset=Resources.Load<TextAsset>(file+"Layout");
            if(!asset)return;
            layout=asset.bytes;
            first=System.BitConverter.ToInt32(layout,0);
            count=System.BitConverter.ToInt32(layout,4);
            if(first<0 || count<=0 || first+count>96 || layout.Length!=8+count*16*8+8*96*8)return;
            sheets=new[]{Resources.Load<Texture2D>(file),Resources.Load<Texture2D>(file+"Down")};
            if(!sheets[0] || !sheets[1])return;
            frames=new Sprite[16*count];
            Trace=new byte[96*8*8];
            System.Buffer.BlockCopy(layout,8+frames.Length*8,Trace,0,Trace.Length);
        }
        internal Sprite At(int row,int frame,bool down)
        {
            int step=frame-first;
            if(frames==null || (uint)step>=count || (uint)row>=8)return null;
            int id=((down?8:0)+row)*count+step;
            if(frames[id])return frames[id];
            int offset=8+id*8;
            var sheet=sheets[down?1:0];
            int x=layout[offset]+layout[offset+1]*256;
            int top=layout[offset+2]+layout[offset+3]*256;
            int w=layout[offset+4],h=layout[offset+5];
            var pivot=new Vector2((float)layout[offset+6]/w,(float)layout[offset+7]/h);
            return frames[id]=Sprite.Create(sheet,new Rect(x,sheet.height-top-h,w,h),pivot,
                StrideView.HoodPpu,0,SpriteMeshType.FullRect);
        }
        public void Dispose()
        {
            if(frames==null)return;
            foreach(var s in frames)if(s)Object.Destroy(s);
        }
    }

    public partial class Player
    {
        readonly InscribedStroke[] poses=new InscribedStroke[12];
        InscribedStroke strikePose;
        public Temper? ActiveSeal=>Crimson && (HeavyStep!=0 || chargedSkill) ? strikePose?.Art : null;
        void SelectStroke(bool skill)
        {
            strikePose=null;
            if(WoodsCombat && Crimson && seals!=0)
            {
                Temper? choice=skill ? castPattern is RSkillKind.Fork or RSkillKind.Strike ?
                    Temper.Coronation : null : (BladeStyle,heavyStep) switch
                {
                    (0,1)=>Temper.Shatter,
                    (0,2)=>Temper.Headsman,
                    (0,3)=>Temper.Fault,
                    (1,1)=>counter && Forged(Temper.Rosethorn)?Temper.Rosethorn:Temper.Phantom,
                    (1,2)=>Temper.Blitz,
                    (1,3)=>Temper.Moonbeam,
                    (2,1)=>crossCut && Forged(Temper.Shade)?Temper.Shade:Temper.Feast,
                    (2,2)=>Temper.Plague,
                    (2,3)=>Temper.Cyclone,
                    _=>null
                };
                if(choice.HasValue)strikePose=poses[(int)choice.Value];
            }
            Fx?.Inscription(strikePose?.Trace);
        }

        Sprite DrawnBlade(int row,int frame)
        {
            if(ActiveSeal.HasValue)
            {
                var novel=strikePose.At(row,frame,HoodDown);
                if(novel)return novel;
            }
            return combat.Crimson(row,frame,HoodDown);
        }

        void ReleaseStrokes()
        {
            strikePose=null;
            Fx?.Inscription(null);
            for(int i=0;i<poses.Length;i++)
            {
                poses[i]?.Dispose();
                poses[i]=null;
            }
        }
    }

    sealed partial class CombatFx
    {
        byte[] inscribed;
        internal void Inscription(byte[] trace)
        {
            inscribed=trace;
            lastFrame=-1;
        }

        byte[] SampleTrace(int at)
        {
            if(inscribed!=null)
            {
                int i=at&~7;
                if((inscribed[i+4]|inscribed[i+5]|inscribed[i+6]|inscribed[i+7])!=0)return inscribed;
            }
            return bladeTrace;
        }
    }
}
