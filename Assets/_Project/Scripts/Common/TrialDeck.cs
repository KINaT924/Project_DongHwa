using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Common
{
    // The numbers index the six faces in the table atlas, in reading order.
    public enum StoryId { RedHood, Jack, Cinderella, Alice, HanselGretel, PiedPiper }

    public sealed class TrialDeck
    {
        public const int Cards = 6, Required = 3;
        readonly StoryId[] deck = new StoryId[Cards];
        readonly bool[] used = new bool[Cards];
        readonly List<StoryId> order = new(Required);
        public IReadOnlyList<StoryId> Order => order;
        public bool Complete => order.Count == Required;
        public static string Title(StoryId id) => id switch {
            StoryId.RedHood => "빨간 망토", StoryId.Jack => "잭과 콩나무",
            StoryId.Cinderella => "신데렐라", StoryId.Alice => "앨리스",
            StoryId.HanselGretel => "헨젤과 그레텔", StoryId.PiedPiper => "피리 부는 사나이",
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        public TrialDeck(System.Random rng, bool redHoodFirst)
        {
            for(int i=0; i<Cards; i++) deck[i]=(StoryId)i;
            int first=redHoodFirst ? 1 : 0;
            for(int i=Cards-1;i>first;i--)
            {
                int j=rng.Next(first,i+1);
                (deck[i],deck[j])=(deck[j],deck[i]);
            }
        }

        // A concealed spot draws the next card. No invisible preferred seat.
        public bool Available(int index) => !Complete && (uint)index<Cards && !used[index];
        public bool Draw(int index)
        {
            if (!Available(index)) return false;
            used[index]=true;
            order.Add(deck[order.Count]);
            return true;
        }
    }

    public enum TrialResult { NextStory, FinalTrial, DemoClear, DungeonClear, Defeat }

    // The card order survives Run scene loads only for the lifetime of this attempt.
    public sealed class TrialJourney
    {
        public static TrialJourney Current { get; private set; }
        public IReadOnlyList<StoryId> Order { get; }
        public int Chapter { get; private set; }
        public bool Final => Chapter == Order.Count;
        public StoryId Story => Order[Math.Min(Chapter, Order.Count-1)];
        public bool Demo { get; }
        public TrialResult? Outcome { get; private set; }
        public int Seed { get; }
        internal bool Gamepad { get; set; }
        public TrialJourney(TrialDeck deck,bool demo,int seed)
        {
            if(!deck.Complete) throw new ArgumentException("Choose three stories before entering.");
            Order = new List<StoryId>(deck.Order).AsReadOnly();
            Seed=seed;
            Demo=demo;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => Current=null;
        public static void Begin(TrialDeck deck,bool demo,int seed) => Current=new TrialJourney(deck,demo,seed);
        public static TrialJourney ForRun()
        {
            if(Current!=null && !Current.Outcome.HasValue) return Current;
            var rng=new System.Random();
            var demo=new TrialDeck(rng,true);
            for(int i=0;i<TrialDeck.Required;i++) demo.Draw(i);
            Begin(demo,true,rng.Next());
            return Current;
        }
        public TrialResult Finish(bool won)
        {
            if(Outcome.HasValue) return Outcome.Value;
            if(!won) Outcome=TrialResult.Defeat;
            else if(Demo) Outcome=TrialResult.DemoClear;
            else if(Final) Outcome=TrialResult.DungeonClear;
            else { Chapter++; return Final ? TrialResult.FinalTrial : TrialResult.NextStory; }
            return Outcome.Value;
        }
    }
}
