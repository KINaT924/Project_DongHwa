using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    public enum Woodland { Verge, HuntingGround, Heart }
    public enum RoomKind { Passage, Glade, Hunt, Fork, Ambush, Armor, Elite, Cache, Rally, Camp, Shop, Crossing, Patrol, Shrine, Vanguard, Crown }

    // Door directions run clockwise, starting at the north door.
    public sealed class TrialMap
    {
        public static readonly Vector2Int[] Axis={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
        public sealed class Node
        {
            public readonly Vector2Int Cell;
            public readonly RoomKind Kind;
            public ForestSite Site {get;internal set;}
            public bool SiteUsed {get;internal set;}
            public bool SiteFound {get;internal set;}
            public readonly int Landscape, Variant;
            internal int Squad;
            public int Ordinal { get; internal set; }
            public int Depth { get; internal set; }
            public Woodland Region => Depth<3 ? Woodland.Verge : Depth<8 ? Woodland.HuntingGround : Woodland.Heart;
            public string RegionName => Region switch
            {
                Woodland.Verge=>"숲 외곽", Woodland.HuntingGround=>"사냥터", _=>"붉은 심층"
            };
            public readonly int[] Doors={-1,-1,-1,-1};
            public bool Cleared { get; internal set; }
            public bool Seen { get; internal set; }
            internal int travelled;
            public bool Walked(int direction)=>(travelled&(1<<direction))!=0;
            public int ScentDoor { get; internal set; } = -1;
            public int BurrowExit { get; internal set; } = -1;
            public bool BurrowFound { get; internal set; }
            // All approaches to the six possible endpoints share the same clue.
            // A unique clue on Vanguard would reveal the crown a room too early.
            internal bool RiverBend {get;set;}
            public bool FinalApproach { get; internal set; }
            public bool HasCommander => Kind==RoomKind.Camp || (Kind==RoomKind.Ambush && Depth<8) ||
                (Kind==RoomKind.Armor && Depth>=8);
            public Vector2? Drop { get; internal set; }
            public bool Quiet => Kind==RoomKind.Cache && Depth>=8 && Ordinal==1 && DeadEnd;
            public bool DeadEnd => Array.FindAll(Doors,id=>id>=0).Length==1 && Depth>0;
            internal Node(Vector2Int cell,int depth,int landscape,RoomKind kind = RoomKind.Passage,int variant=0)
            { Cell=cell; Depth=depth; Landscape=landscape; Kind=kind; Variant=variant; }
        }
        readonly List<Node> nodes=new();
        public IReadOnlyList<Node> Rooms=>nodes;
        public bool OnMap(int id)
        {
            var node=nodes[id];
            if(node.Seen) return true;
            foreach(int parent in node.Doors)
                if(parent>=0 && nodes[parent].Seen) return true;
            return false;
        }
        internal void Cross(int from,int direction)
        {
            int to=nodes[from].Doors[direction];
            if(to<0)return;
            nodes[from].travelled|=1<<direction;
            nodes[to].travelled|=1<<((direction+2)%4);
        }

        public int Boss { get; private set; }
        public int Camp { get; private set; } = -1;
        public int Shop { get; private set; } = -1;

        public TrialMap(int seed, bool redHood = true)
        {
            if (redHood) { BuildWoods(new System.Random(seed),seed); return; }
            BuildPrototype(seed);
        }

        // The deep forest has six interchangeable terminal paths. Roll one crown,
        // two relic sites and three supply sites without changing the trail symbols.
        void BuildWoods(System.Random rng,int seed)
        {
            nodes.Add(new Node(Vector2Int.zero,0,0,RoomKind.Glade));
            void Connect(int a, int dir, int b)
            {
                nodes[a].Doors[dir] = b;
                nodes[b].Doors[(dir+2)%4] = a;
            }
            var counts=new Dictionary<RoomKind,int>();
            int Add(int from,int dir,RoomKind kind)
            {
                var parent=nodes[from];
                int art=(parent.Landscape+rng.Next(1,3))%3;
                int index=nodes.Count;
                nodes.Add(new Node(parent.Cell+Axis[dir],parent.Depth+1,art,kind,unchecked(seed*31+index*157)&int.MaxValue));
                counts.TryGetValue(kind,out int number);
                nodes[index].Ordinal=number;
                nodes[index].Squad=unchecked(seed*97+number);
                counts[kind]=number+1;
                Connect(from,dir,index);
                return index;
            }
            int hunt=Add(0,0,RoomKind.Hunt);
            int fork=Add(hunt,0,RoomKind.Fork);
            int easy=rng.Next(2)==0?1:3, hard=4-easy;
            int plain=Add(fork,easy,RoomKind.Armor);
            var nearSmiths=new List<int>{plain};
            plain=Add(plain,0,RoomKind.Ambush);
            plain=Add(plain,0,RoomKind.Patrol);
            nearSmiths.Add(plain);
            int rally=Add(plain,hard,RoomKind.Rally);
            nodes[rally].Site=ForestSite.Abattoir;
            int risk=Add(fork,hard,RoomKind.Elite);
            nearSmiths.Add(risk);
            int cut=risk=Add(risk,0,RoomKind.Ambush);
            nearSmiths.Add(risk);
            risk=Add(risk,hard,RoomKind.Cache);
            nodes[risk].Site=ForestSite.Cottage;
            MarkTrail(fork,hard,0,hard);
            risk=Add(risk,0,RoomKind.Armor);
            // This branch is reachable from either end. Depth counts the
            // shortest path, even when the longer trail was visited first.
            int back=Add(rally,hard,RoomKind.Patrol);
            Connect(risk,easy,back);
            Connect(cut,0,back);

            Camp=Add(rally,0,RoomKind.Camp);
            Shop=Add(Camp,rng.Next(2)==0?1:3,RoomKind.Shop);
            int crossing=Add(Camp,0,RoomKind.Crossing);
            nodes[crossing].Site=ForestSite.Churchyard;
            int crown=rng.Next(6);
            // A supply symbol must give no clue about which other leaf has the king.
            int shrine=(crown+1+rng.Next(5))%6;
            int elite=rng.Next(4);
            if(elite>=Math.Min(shrine,crown)) elite++;
            if(elite>=Math.Max(shrine,crown)) elite++;
            void Leaf(int hub,int direction,int last,int number)
            {
                var guard=number==crown ? RoomKind.Vanguard : rng.Next(2)==0 ? RoomKind.Patrol : RoomKind.Ambush;
                var path=Add(hub,direction,guard);
                nodes[path].FinalApproach=true;
                int end=Add(path,last,number==crown ? RoomKind.Crown :
                    number==shrine ? RoomKind.Shrine : number==elite ? RoomKind.Elite : RoomKind.Cache);
                if(number==crown) Boss=end;
            }
            int north=Add(crossing,0,RoomKind.Patrol);
            var farSmiths=new List<int>{north};
            int ridge=Add(north,0,RoomKind.Hunt);
            for(int side=1;side<=3;side+=2)
            {
                int num=side==1?0:3;
                int trail=Add(crossing,side,rng.Next(2)==0?RoomKind.Patrol:RoomKind.Ambush);
                farSmiths.Add(trail);
                int bend=Add(trail,side,RoomKind.Armor);
                int post=Add(bend,side,RoomKind.Hunt);
                if(side==((seed&1)==0 ? 1 : 3)) MarkTrail(crossing,side,side,side);
                // Fold one of the two ridges back toward the river. Its loop
                // depends only on the seed, never on the identity of the king.
                bool spur=side==((seed&4)==0?1:3);
                int turn=rng.Next(2)==0?side:0;
                Leaf(spur?bend:post,0,spur?side:turn,num);
                Leaf(post,2,rng.Next(2)==0?side:2,num+1);
                Leaf(ridge,side,rng.Next(2)==0?0:side,num+2);
                int ford=Add(trail,0,RoomKind.Ambush);
                nodes[ford].RiverBend=true;
                Connect(ford,0,nodes[ridge].Doors[side]);
                if(spur)Connect(ford,side,nodes[bend].Doors[0]);
                if(rng.Next(2)==0) Connect(ford,4-side,north);
            }
            // Independent draws preserve the routes and keep the forges unrelated to the crown.
            var smiths=new System.Random(seed ^ 0x43A6B);
            nodes[nearSmiths[smiths.Next(nearSmiths.Count)]].Site=ForestSite.Forge;
            nodes[farSmiths[smiths.Next(farSmiths.Count)]].Site=ForestSite.Forge;
            // The approach to a northern tip can be reached by either ford.
            var pending=new Queue<int>();
            var marked=new HashSet<int>{0};
            pending.Enqueue(0);
            while(pending.Count>0)
            {
                var from=nodes[pending.Dequeue()];
                foreach(int to in from.Doors)
                {
                    if(to<0 || !marked.Add(to)) continue;
                    nodes[to].Depth=from.Depth+1;
                    pending.Enqueue(to);
                }
            }
        }

        // Independent of the crown draw. Neither trail enters a boss approach.
        void MarkTrail(int origin,params int[] directions)
        {
            int current=origin;
            foreach(int dir in directions)
            {
                nodes[current].ScentDoor=dir;
                current=nodes[current].Doors[dir];
            }
            nodes[current].BurrowExit=origin;
        }

        void BuildPrototype(int seed)
        {
            var rng=new System.Random(seed);
            nodes.Add(new Node(Vector2Int.zero,0,0));
            int Add(int from,int direction)
            {
                Node source=nodes[from];
                int index=nodes.Count;
                var child=new Node(source.Cell+Axis[direction],source.Depth+1,(source.Landscape+rng.Next(1,3))%3);
                child.Doors[(direction+2)%4]=from;
                source.Doors[direction]=index;
                nodes.Add(child);
                return index;
            }

            // Two concealed trails beyond a shared first encounter. Both can
            // lead to the boss. The other trail can be explored for recovery.
            int fork=Add(0,0);
            int left=Add(fork,3),right=Add(fork,1);
            int Grow(int start,int side)
            {
                int current=start;
                int turn=rng.Next(3);
                for(int i=0;i<3;i++)current=Add(current,i==turn?side:0);
                if(rng.Next(2)==1)current=Add(current,0);
                return current;
            }
            int a=Grow(left,3), b=Grow(right,1);
            Boss=rng.Next(2)==0?a:b;
            // An optional central spur. Never connect directly through a wall.
            if(rng.Next(2)==1)Add(fork,0);
        }
    }
}
