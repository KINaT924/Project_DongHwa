using UnityEngine;

namespace DongHwa.Zone
{
    public enum PackRank { Wolf, Commander, King }

    // Scene-owned. Eight headings share five views by reflecting east/west.
    sealed class PackArt : System.IDisposable
    {
        readonly Texture2D sheet = Resources.Load<Texture2D>("Werewolves");
        readonly Sprite[,] frames = new Sprite[10,20];
        readonly Sprite[] wolves;
        public PackArt(Sprite[] wolves) => this.wolves = wolves;

        public static float Scale(PackRank rank) => rank switch
        {
            PackRank.Wolf => .5f,         // half the previous quadruped scale
            PackRank.Commander => .65f,  // 130% of the hero
            _ => 1f                      // north idle, including the crown: 90px vs 45px at 32 PPU
        };

        public Sprite Frame(PackRank rank, int column, Vector2 look)
        {
            if (rank == PackRank.Wolf) return wolves[column];
            int elevation = Mathf.RoundToInt(Mathf.Atan2(look.y,Mathf.Abs(look.x))*4/Mathf.PI);
            int row = (rank == PackRank.King ? 7 : 2) + elevation;
            if (!frames[row,column])
            {
                var region = new Rect(column*96,(9-row)*112,96,112);
                frames[row,column] = Sprite.Create(sheet,region,new Vector2(.5f,12f/112),
                    32,0,SpriteMeshType.FullRect);
                frames[row,column].name = $"{rank}_{row}_{column}";
            }
            return frames[row,column];
        }

        public void Dispose()
        {
            foreach (var frame in frames) if (frame) Object.Destroy(frame);
        }
    }
}
