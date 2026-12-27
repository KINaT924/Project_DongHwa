using UnityEngine;
using static DongHwa.Zone.RunHudArt;

namespace DongHwa.Zone
{
    // 지도는 방문한 방과 그 방에 직접 연결된 통로만 보여 준다.
    // 한 장을 갱신해 방을 오갈 때 UI 오브젝트가 늘지 않는다.
    internal sealed class TrialMinimap
    {
        const int Step = 32, Margin = 26, Size = 10*Step+2*Margin;
        static readonly Color32 Patina = new(90,172,175,255), Ice = new(199,249,230,255);
        static readonly Color32 Dark = new(21,43,51,255), Unknown = new(63,39,47,255);
        static readonly Color32 Velvet = new(20,13,26,255), Shadow = new(11,8,17,255);
        static readonly Color32 Scarlet = new(250,62,46,255), Brass = new(159,90,43,255);
        public int PanelSize { get; private set; }
        Vector2Int center;
        readonly RunHudArt art;
        public CanvasGroup Visibility { get; }

        public TrialMinimap(Transform parent)
        {
            art = new RunHudArt(parent,"Trial map",Size,Size);
            var panel = art.Rect;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-17,-12);
            Visibility = panel.gameObject.AddComponent<CanvasGroup>();
            var hud = parent.GetComponent<RunHud>();
            if (hud) hud.Map = this;
            Hide();
        }

        public void Expand(TrialMap map,int room,Transform parent,ZoneRun forest)
        {
            Draw(map,room,forest);
            art.Rect.SetParent(parent,false);
            art.Rect.anchorMin=art.Rect.anchorMax=art.Rect.pivot=Vector2.one*.5f;
            float scale=Mathf.Min(2.4f,484f/PanelSize);
            art.Rect.localScale=Vector3.one*scale;
            art.Rect.anchoredPosition=Vector2.up*16-Vector2.one*((Size-PanelSize)*.5f*scale);
            Visibility.alpha=1;
        }

        public void Hide() => art.Rect.gameObject.SetActive(false);
        public void Dispose() => art.Dispose();

        Vector2Int At(TrialMap.Node n) => center+n.Cell*Step;

        // 미발견 방은 지도 크기와 중심 계산에서도 제외한다.
        // 첫 갈림길까지는 작게 두고, 발견한 길이 길어질 때만 테두리를 확장한다.
        void Fit(TrialMap map,int room)
        {
            Vector2Int min = map.Rooms[room].Cell, max = min;
            for(int i=0;i<map.Rooms.Count;i++)
            {
                if(!map.OnMap(i)) continue;
                var node=map.Rooms[i];
                min.x = Mathf.Min(min.x,node.Cell.x);
                min.y = Mathf.Min(min.y,node.Cell.y);
                max.x = Mathf.Max(max.x,node.Cell.x);
                max.y = Mathf.Max(max.y,node.Cell.y);
            }
            int span = Mathf.Max(max.x-min.x,max.y-min.y);
            PanelSize = Mathf.Min(Size,Step*Mathf.Max(2,span)+2*Margin);
            // Keep the source grid sharp while fitting the longest trail in the corner.
            art.Rect.localScale=Vector3.one*Mathf.Min(1,212f/PanelSize);
            int mid = Size-PanelSize/2;
            center = new Vector2Int(mid,mid)-(min+max)*(Step/2);
        }

        void Plate(int edge, int bevel, Color32 tint)
        {
            int start = Size-PanelSize;
            for (int y=start+edge; y<Size-edge; y++)
            {
                int inset = edge+Mathf.Max(0,bevel+edge-Mathf.Min(y-start,Size-1-y));
                art.Fill(start+inset,y,PanelSize-inset*2,1,tint);
            }
        }

        void Frame()
        {
            art.Clear();
            Plate(0,12,Shadow);
            Plate(2,11,Copper);
            Plate(3,11,Gold);
            Plate(4,10,Shadow);
            Plate(6,9,Velvet);
            int start = Size-PanelSize, mid = Size-PanelSize/2;
            for (int i=0; i<4; i++)
            {
                int sx = i%2==0 ? 1 : -1, sy = i<2 ? 1 : -1;
                int x = sx>0 ? start : Size-1, y = sy>0 ? start : Size-1;
                for (int k=15;k<39;k++)
                {
                    var shade = k<23 ? Ivory : k<30 ? Gold : Copper;
                    art.Pixel(x+sx*k,y+sy*4,shade);
                    art.Pixel(x+sx*4,y+sy*k,shade);
                }
                art.Gem(x+sx*9,y+sy*9,5,Ink);
                art.Gem(x+sx*9,y+sy*9,4,Gold);
                art.Gem(x+sx*9,y+sy*9,2,Enamel);
                art.Pixel(x+sx*9,y+sy*9,Ivory);
            }
            for (int i=0; i<2; i++)
            {
                int y = i==0 ? start+5 : Size-6;
                art.Fill(mid-21,y,43,1,Copper);
                art.Fill(mid-12,y,25,1,Gold);
                art.Gem(mid,y,5,Ink);
                art.Gem(mid,y,4,Gold);
                art.Gem(mid,y,3,Enamel);
                art.Gem(mid,y,2,Ruby);
                art.Pixel(mid-1,y+1,Ivory);
            }
        }

        void Passage(Vector2Int from, Vector2Int to, Color32 tint, bool arrow)
        {
            Vector2Int p = (from+to)/2;
            Vector2Int direction = (to-from)/Step;
            Vector2Int side = new(-direction.y,direction.x);
            for (int i=-7; i<=7; i++)
            {
                var v = p+direction*i;
                art.Fill(v.x-3,v.y-3,7,7,Shadow);
            }
            if (!arrow)
            {
                for (int i=-7; i<=7; i++)
                {
                    var v = p+direction*i;
                    art.Fill(v.x-1,v.y-1,3,3,tint);
                }
                return;
            }
            // 현 위치의 열린 문은 선 대신 진행 방향을 표시한다.
            for (int i=-5; i<=5; i++)
            {
                var v = p+direction*(3-Mathf.Abs(i))+side*i;
                art.Fill(v.x-1,v.y-1,3,3,tint);
            }
        }

        void Room(Vector2Int p, bool current, bool cleared, bool king, PassageView.Mark mark)
        {
            int x = p.x, y = p.y;
            if (current)
            {
                art.Gem(x,y,15,Shadow);
                art.Gem(x,y,14,Gold);
                art.Gem(x,y,13,Ivory);
                art.Gem(x,y,11,Copper);
                art.Gem(x,y,10,Enamel);
                art.Gem(x,y,8,Ruby);
                art.Gem(x,y,4,Ivory);
                art.Gem(x-3,y+4,1,Ivory);
                return;
            }
            if (king)
            {
                // 색 구별이 어려워도 왕관 모양으로 보스 방을 알아본다.
                art.Fill(x-13,y-13,27,27,Shadow);
                art.Fill(x-12,y-12,25,25,Scarlet);
                art.Fill(x-10,y-10,21,21,Gold);
                art.Fill(x-9,y-9,19,19,Enamel);
                for (int i=-7;i<=7;i++)
                {
                    int k = Mathf.Abs(i);
                    int h = k==0 ? 11 : k==1 || k==7 ? 9 : k==2 || k==6 ? 7 : 4;
                    art.Fill(x+i,y-2,1,h,Ivory);
                }
                art.Fill(x-7,y-7,15,3,Gold);
                art.Gem(x,y+1,1,Ruby);
            }
            else if (PassageView.Seal(mark) is string[] rows)
            {
                art.Fill(x-13,y-13,27,27,Shadow);
                art.Fill(x-12,y-12,25,25,mark==PassageView.Mark.Shop ? Gold : mark==PassageView.Mark.Cache ? Patina : Scarlet);
                art.Fill(x-10,y-10,21,21,Velvet);
                for (int j=0;j<rows.Length;j++)
                for (int i=0;i<rows[j].Length;i++)
                {
                    char ch=rows[j][i];
                    if(ch=='.') continue;
                    Color32 c=ch switch { '*'=>Ivory,'+'=>Gold,'-'=>Copper,'x'=>Ice,_=>Scarlet };
                    art.Pixel(x+i-rows[j].Length/2, y+rows.Length/2-j,c);
                }
            }
            else if (cleared)
            {
                art.Fill(x-10,y-10,21,21,Shadow);
                art.Fill(x-9,y-9,19,19,Patina);
                art.Fill(x-7,y-7,15,15,Dark);
                for (int i=-5;i<=5;i++)
                {
                    int rise = Mathf.Abs(i+2)-3;
                    art.Fill(x+i-1,y+rise-1,3,3,Ice);
                }
            }
            else
            {
                art.Fill(x-12,y-12,25,25,Shadow);
                art.Fill(x-11,y-11,23,23,Gold);
                art.Fill(x-9,y-9,19,19,Unknown);
                art.Fill(x-3,y+4,7,3,Ivory);
                art.Fill(x-5,y+2,3,3,Ivory);
                art.Fill(x+2,y+1,3,4,Ivory);
                art.Fill(x,y-1,4,3,Ivory);
                art.Fill(x-1,y-2,3,3,Ivory);
                art.Fill(x-1,y-7,3,3,Ivory);
            }
        }

        public void Draw(TrialMap map,int room,ZoneRun forest=null)
        {
            art.Rect.gameObject.SetActive(true);
            Fit(map,room);
            Frame();
            for (int i=0; i<map.Rooms.Count; i++)
            {
                var node = map.Rooms[i];
                if (!node.Seen) continue;
                for(int direction=0;direction<4;direction++)
                {
                    int j=node.Doors[direction];
                    if (j<0 || (map.Rooms[j].Seen && (j==room || (i!=room && j<i)))) continue;
                    bool arrow = i==room && node.Cleared;
                    Color32 color = map.Rooms[j].Cleared ? Patina : j==map.Boss ? Scarlet : Ivory;
                    Passage(At(node),At(map.Rooms[j]),node.Walked(direction)?Patina:arrow?color:Brass,arrow);
                }
            }
            for (int i=0;i<map.Rooms.Count;i++)
            {
                var node = map.Rooms[i];
                if (!map.OnMap(i)) continue;
                var pos=At(node);
                Room(pos, i==room, node.Cleared, i==map.Boss,PassageView.Symbol(node));
                if(forest && node.Seen && node.SiteFound && node.Site==ForestSite.Forge)
                {
                    // Opposite the treasure pip so both remain legible.
                    int x=pos.x-10,y=pos.y+10;
                    var iron=node.SiteUsed?Patina:Gold;
                    art.Fill(x-7,y-6,15,13,Ink);
                    art.Fill(x-6,y+2,12,2,iron);
                    art.Fill(x-4,y,8,2,iron);
                    art.Fill(x-2,y-3,4,4,iron);
                    art.Fill(x-4,y-4,8,2,iron);
                }
                if(forest && node.Seen && forest.Unclaimed(i)>0)
                {
                    art.Gem(pos.x+9,pos.y+9,6,Ink);
                    art.Gem(pos.x+9,pos.y+9,5,Copper);
                    art.Gem(pos.x+9,pos.y+9,4,Gold);
                    art.Gem(pos.x+9,pos.y+9,2,Ivory);
                }
            }
            art.Apply();
        }
    }
}
