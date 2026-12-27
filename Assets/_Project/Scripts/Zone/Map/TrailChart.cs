using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    // A drawing of the known graph only. A cursor is a bookmark, never a destination.
    sealed class TrailChart
    {
        readonly ZoneRun run;
        readonly RectTransform sheet;
        readonly Canvas canvas;
        readonly TrialMap map;
        readonly Pin[] pins;
        readonly RectTransform focus;
        readonly Text region,room,note;
        readonly RunHudArt paths;
        Vector2 last;
        int selected;
        float repeat;
        int held=-1;

        sealed class Pin
        {
            internal readonly RectTransform root;
            internal readonly Image rim,core,gem,loot;
            internal readonly RawImage emblem;
            internal Pin(Transform parent)
            {
                root=Node(parent,"Place",0,0,40,40);
                rim=Diamond(root,0,0,23,Gold);
                core=Diamond(root,0,0,20,Ink);
                gem=Diamond(root,0,0,8,Jade);
                emblem=VelvetInk.Print(root,VelvetInk.Pins,0,0,0,37);
                loot=Diamond(root,14,14,9,Gold);
                Diamond(loot.transform,0,0,5,Paper).rectTransform.localRotation=Quaternion.identity;
            }

            public void Set(Vector2 place,float scale,TrialMap.Node node,int icon,bool here,bool drops)
            {
                root.gameObject.SetActive(true);
                root.anchoredPosition=place;
                root.localScale=Vector3.one*scale;
                bool plain=icon<0 && !here;
                rim.color=here?Paper:node.Cleared?Jade:Gold;
                core.color=here?Blood:new Color32(8,22,24,255);
                rim.rectTransform.sizeDelta=Vector2.one*(plain?14:here?27:24);
                core.rectTransform.sizeDelta=rim.rectTransform.sizeDelta-Vector2.one*3;
                gem.enabled=here || plain && node.Seen;
                gem.color=here?Paper:Jade;
                gem.rectTransform.sizeDelta=Vector2.one*(here?9:5);
                emblem.enabled=!here && icon>=0;
                if(emblem.enabled)
                {
                    emblem.uvRect=VelvetInk.Cell(icon,3,3);
                    emblem.color=node.SiteUsed?new Color(.90f,.91f,.94f):Color.white;
                }
                loot.gameObject.SetActive(drops);
            }
        }

        static Image Diamond(Transform parent,float x,float y,float width,Color color)
        {
            var mark=Box(parent,"Lozenge",x,y,width,width,color);
            mark.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            return mark;
        }

        public TrailChart(ZoneRun run,RectTransform atlas,Text region,Text room,Text note)
        {
            this.run=run;
            this.region=region;
            this.room=room;
            this.note=note;
            map=run.Map;
            canvas=atlas.GetComponentInParent<Canvas>();
            sheet=Node(atlas,"Trail chart",0,20,538,448);
            paths=new RunHudArt(sheet,"Thread",270,224,2);
            pins=new Pin[map.Rooms.Count];
            for(int i=0;i<pins.Length;i++)pins[i]=new Pin(sheet);
            focus=Node(sheet,"Bookmark",0,0,50,50);
            foreach(int dx in new[]{-1,1}) foreach(int dy in new[]{-1,1})
            {
                Box(focus,"Bracket",dx*19,dy*22,8,2,Paper);
                Box(focus,"Bracket",dx*22,dy*19,2,8,Paper);
            }
        }

        public void Dispose()=>paths.Dispose();

        static int Icon(TrialMap.Node n)
        {
            if(n.Seen && n.SiteFound && n.Site!=ForestSite.None)
                return n.Site switch {ForestSite.Forge=>3,ForestSite.Cottage=>0,ForestSite.Abattoir=>1,_=>2};
            return PassageView.Symbol(n) switch
            {
                PassageView.Mark.Shop=>4,PassageView.Mark.Commander=>5,
                PassageView.Mark.Cache=>6,PassageView.Mark.Elite=>7,_=>-1
            };
        }

        public void Open()
        {
            var lo=map.Rooms[run.RoomIndex].Cell;
            var hi=lo;
            for(int i=0;i<pins.Length;i++) if(map.OnMap(i))
            {
                lo=Vector2Int.Min(lo,map.Rooms[i].Cell);
                hi=Vector2Int.Max(hi,map.Rooms[i].Cell);
            }
            // Round down to even pixels. Long trails shrink uniformly without shifting hidden branches into view.
            var span=hi-lo;
            int step=2*Mathf.FloorToInt(Mathf.Min(45,Mathf.Min(237f/Mathf.Max(1,span.x),194f/Mathf.Max(1,span.y))));
            float scale=Mathf.Min(1.28f,step/51f);
            focus.localScale=Vector3.one*scale;
            Vector2Int Place(int i)=>(map.Rooms[i].Cell*2-lo-hi)*(step/2);
            paths.Clear();
            for(int i=0;i<pins.Length;i++)
            {
                if(!map.OnMap(i)){pins[i].root.gameObject.SetActive(false);continue;}
                var node=map.Rooms[i];
                var p=Place(i);
                pins[i].Set(p,scale,node,i==map.Boss?8:Icon(node),i==run.RoomIndex,node.Seen&&run.Unclaimed(i)>0);
                if(!node.Seen)continue;
                for(int d=0;d<4;d++)
                {
                    int id=node.Doors[d];
                    if(id<0 || (id<i && map.Rooms[id].Seen)) continue;
                    var delta=TrialMap.Axis[d];
                    bool walked=node.Walked(d);
                    for(int k=0;k<=step;k+=2)
                    {
                        if(!walked && k%10>=6)continue;
                        var q=new Vector2Int(135,112)+(p+delta*k)/2;
                        paths.Fill(q.x,q.y,delta.x==0?2:1,delta.y==0?2:1,walked?new Color32(97,172,155,255):new Color32(227,176,97,255));
                    }
                }
            }
            paths.Apply();
            focus.localScale=Vector3.one*scale;
            last=Mouse.current?.position.ReadValue()??Vector2.zero;
            held=-1;
            Select(run.RoomIndex);
        }

        void Select(int i)
        {
            selected=i;
            var n=map.Rooms[i];
            focus.anchoredPosition=pins[i].root.anchoredPosition;
            region.text=n.Seen?n.RegionName:"갈림길 너머";
            var icon=i==map.Boss?8:Icon(n);
            room.text=icon switch {
                0=>"할머니의 집",1=>"핏빛 도축장",2=>"잊힌 공동묘지",3=>"숨은 대장간",
                4=>"검은 로브의 상점",5=>"지휘관",6=>"보급처",7=>"정예 무리",8=>"왕의 방",
                _=>n.Seen ? WoodsEncounter.For(n)?.Title ?? "숲길" : "미탐험"
            };
            note.text=!n.Seen?"아직 가보지 않은 길":
                (i==run.RoomIndex?"현재 위치":n.Cleared?"전투 완료":"전투 중")+
                (n.SiteFound?(n.SiteUsed?"   ·   사용함":"   ·   미사용"):"")+
                (run.Unclaimed(i)>0?"\n이 방의 전리품   "+run.Unclaimed(i):"");
        }

        public void Read()
        {
            var key=Keyboard.current;
            var pad=Gamepad.current;
            int d=key?.upArrowKey.isPressed==true||pad?.dpad.up.isPressed==true?0:
                key?.rightArrowKey.isPressed==true||pad?.dpad.right.isPressed==true?1:
                key?.downArrowKey.isPressed==true||pad?.dpad.down.isPressed==true?2:
                key?.leftArrowKey.isPressed==true||pad?.dpad.left.isPressed==true?3:-1;
            if(d>=0 && (held!=d || Time.unscaledTime>=repeat))
            {
                int id=map.Rooms[selected].Doors[d];
                if(id>=0 && (map.Rooms[selected].Seen || map.Rooms[id].Seen))Select(id);
                repeat=Time.unscaledTime+(held==d?.17f:.36f);
            }
            held=d;
            if(Mouse.current==null)return;
            var p=Mouse.current.position.ReadValue();
            if((last-p).sqrMagnitude<4 && !Mouse.current.leftButton.wasPressedThisFrame)return;
            last=p;
            if(d>=0)return;
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            for(int i=0;i<pins.Length;i++)
            {
                var target=pins[i].root;
                if(i!=selected && target.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(target,p,cam))
                { Select(i); break; }
            }
        }
    }
}
