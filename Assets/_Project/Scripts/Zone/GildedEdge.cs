using DongHwa.Common;
using UnityEngine;
using static System.BitConverter;

namespace DongHwa.Zone
{
    // One loadout at a time. The first 48 bytes locate its four alternate
    // animations. All crops are measured from the same foot pivot as the body.
    internal sealed class GildedEdge
    {
        internal readonly int Key;
        readonly Texture2D sheet;
        readonly byte[] data;
        readonly Sprite[] cache;

        internal GildedEdge(int key)
        {
            Key=key;
            string path="BrambleSteel/Edge"+key.ToString("D3");
            sheet=Resources.Load<Texture2D>(path);
            var table=Resources.Load<TextAsset>(path);
            if(!table || !sheet)return;
            data=table.bytes;
            cache=new Sprite[(data.Length-48)/10];
        }

        internal Sprite Pose(int row,int step,int frame,Temper? seal,out Vector3 offset)
        {
            offset=Vector3.zero;
            if(cache==null)return null;
            int id=frame<0 ? step<0 ? row : 8+row*12+step : 104+row*96+frame;
            if(frame>=0 && seal.HasValue)
            {
                int h=((int)seal.Value%4)*12;
                int f=frame-ToInt32(data,h+4),count=ToInt32(data,h+8);
                if((uint)f<count)id=ToInt32(data,h)+row*count+f;
            }
            if((uint)id>=cache.Length)return null;
            int p=48+id*10;
            offset=new Vector3(-ToInt16(data,p+6),-ToInt16(data,p+8),0)/StrideView.HoodPpu;
            if(cache[id])return cache[id];
            int w=data[p+4],hgt=data[p+5];
            var cell=new Rect(ToUInt16(data,p),sheet.height-ToUInt16(data,p+2)-hgt,w,hgt);
            return cache[id]=Sprite.Create(sheet,cell,Vector2.zero,StrideView.HoodPpu,0,SpriteMeshType.FullRect);
        }

        internal void Dispose()
        {
            if(cache==null)return;
            foreach(var s in cache)if(s)Object.Destroy(s);
        }
    }

    public partial class Player
    {
        GildedEdge gilding;
        SpriteRenderer steel;
        void ReleaseEdge()
        {
            if(steel){steel.sprite=null;steel.enabled=false;}
            gilding?.Dispose();
            gilding=null;
        }
        void DrawEdge(int frame,int rollRow=-1)
        {
            bool rolling=rollRow>=0;
            if(Dead || Transforming || (!body.enabled && !rolling))return;
            if(seals==0 && (BladeStyle!=2 || frame>=0))return;
            int key=BladeStyle*100+(seals==0?0:Harmony>=0?20:10)+(HoodDown?1:0);
            if(gilding==null || gilding.Key!=key)
            {
                ReleaseEdge();
                gilding=new GildedEdge(key);
            }
            if(!steel)
            {
                steel=new GameObject("Tempered steel").AddComponent<SpriteRenderer>();
                steel.gameObject.layer=body.gameObject.layer;
                steel.sharedMaterial=body.sharedMaterial;
            }
            var anchor=rolling?campRollView.Torso:body;
            if(steel.transform.parent!=anchor.transform)steel.transform.SetParent(anchor.transform,false);
            steel.sprite=gilding.Pose(rolling?rollRow:hoodStride.Row,rolling?-1:hoodStride.StepIndex,frame,ActiveSeal,out var offset);
            // Coat uses the centre of rows 36..95, 50 pixels above the foot pivot.
            steel.transform.localPosition=rolling?offset-Vector3.up*(50f/StrideView.HoodPpu):offset;
            steel.sortingLayerID=body.sortingLayerID;
            steel.sortingOrder=anchor.sortingOrder+1;
            steel.color=body.color;
            steel.enabled=steel.sprite!=null;
        }
    }
}
