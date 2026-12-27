using System.Collections.Generic;
using UnityEngine;
using DongHwa.Common;

namespace DongHwa.Zone
{
    public partial class Player
    {
        public int BladeStyle {get; private set;}
        public string BladeName => BladeStyle==1?"한손검":BladeStyle==2?"쌍검":"대검";
        int bloodCount;
        public string PairBonus
        {
            get
            {
                string result="";
                foreach(var id in acquired)
                    if(DongHwa.Zone.Relics.Partner(id) is RelicId mate && id<mate && HasRelic(mate))
                        result+=DongHwa.Zone.Relics.LinkEffect(id)+"   ";
                return result;
            }
        }
        bool bladeLocked;
        internal void CommitBlade(int style)
        {
            ChooseBlade(style);
            bladeLocked=true;
        }

        public void ChooseBlade(int style)
        {
            if(bladeLocked || !Crimson || style<0 || style>2 || Field!=null || BladeStyle==style) return;
            SetBlade(style);
        }

        void SetBlade(int style)
        {
            BladeStyle=style;
            string path=style==1?"Rapier/":style==2?"Twins/":"";
            combat?.SwitchBlade(path,crimsonSheet,loweredSheet,combatLayout);
            Fx.ChangeSteel(path);
        }

        public void OnWolfSlain(Enemy enemy)
        {
            if(Dead) return;
            if(HasRelic(RelicId.Napkin) && ++bloodCount>=10)
            {
                bloodCount=0;
                Heal(HasRelic(RelicId.Heart)?8:4);
                Fx.Mend(transform.position);
            }
            if(dashRefund && State==ActionState.Impact && castPattern==RSkillKind.Dash && dashTargets.Contains(enemy))
            {
                dashRefund=false;
                bonusDash=true;
                Timers()[0].ReadyAt=Time.time;
                GameSound.Play("Deal",.22f,1.3f);
            }
        }
        bool dashRefund,bonusDash;
        internal float TargetFactor(Enemy enemy) => HasRelic(RelicId.Crown) &&
            (enemy.King || enemy.Role==PackRole.Elite || enemy.Role==PackRole.Commander) ? 1.15f : 1;

        // Echoes can land after a swap. The blow belongs to the form that cast it.
        bool? echoForm;
        internal bool KillingForm => echoForm ?? Transformed;
        readonly List<(float due,ChargePattern cut,float damage,float bladeArc,Temper? seal,bool chord,bool crimson)> echoes=new();
        void Echo(ChargePattern cut,float damage,float delay,float bladeArc=0,Temper? seal=null,bool chord=false) =>
            echoes.Add((Time.time+delay,cut,damage,bladeArc,seal,chord,Crimson));

        void FinishArt(ChargePattern cut,float power,bool landed)
        {
            if(!WoodsCombat) return;
            AnswerCast(cut,landed);
            var origin=cut.Origin;
            var axis=cut.Aim;
            var kind=cut.Kind;
            float damage=power*cut.Damage;
            ChargePattern Pulse(Vector2 center,float radius) =>
                new ChargePattern(center,axis,RSkillKind.Ring,radius,0);
            if(Forged(Temper.Coronation))
            {
                Echo(cut,damage*.52f,.36f,seal:Temper.Coronation);
                ArtEvents++;
            }
            if(HasRelic(RelicId.Mirror)) Echo(cut,damage*(HasRelic(RelicId.Briar)?.55f:.35f),.62f);
            if(landed && HasRelic(RelicId.Briar)) Echo(Pulse(contactPoint,2.15f),power*.65f,.19f);
            if(castLevel==0) return;
            switch(kind)
            {
                case RSkillKind.Ring:
                    if(castLevel>=2)
                        foreach(var e in Enemy.Alive)
                        {
                            Vector2 p=e.transform.position;
                            if(!e.King && (origin-p).magnitude<cut.Length+1.3f && Field.Clear(origin,p))
                                e.Recoil((origin-p).normalized,9,.18f);
                        }
                    Echo(Pulse(origin,cut.Length*.86f),damage*.39f,.33f);
                    if(castLevel==3) Echo(Pulse(origin,cut.Length*1.16f),damage*.48f,.56f);
                    break;
                case RSkillKind.Dash:
                    Echo(cut,damage*.4f,.34f);
                    if(castLevel==3) Echo(cut,damage*.42f,.54f);
                    break;
                case RSkillKind.Strike:
                    for(int i=0;i<castLevel;i++)
                    {
                        Vector2 point=origin+axis*cut.Length*(.66f+i*.23f);
                        if(Field.Clear(origin,point) && Field.Stand(point,.12f))
                            Echo(Pulse(point,cut.HalfWidth*1.14f),damage*.36f,.33f+.14f*i);
                    }
                    break;
                case RSkillKind.Fork:
                    foreach(var ray in new[]{cut.First,cut.Second})
                    {
                        var start=origin+ray*(cut.Length*.52f);
                        if(!Field.Clear(origin,start)) continue;
                        Echo(new ChargePattern(start,ray,RSkillKind.Strike,cut.Length*.74f,cut.HalfWidth),damage*.33f,.33f);
                        if(castLevel>=2)
                            Echo(new ChargePattern(start,(axis*1.9f-ray).normalized,RSkillKind.Strike,cut.Length*.72f,cut.HalfWidth),damage*.26f,.49f);
                    }
                    if(castLevel==3 && Field.Clear(origin,origin+axis*cut.Length))
                        Echo(Pulse(origin+axis*cut.Length,2.2f),damage*.55f,.67f);
                    break;
            }
        }
        Vector2 contactPoint;
        internal void RecordContact(Vector2 point) => contactPoint=point;
        void TickEchoes()
        {
            TickSong();
            TickAnswers();
            for(int i=echoes.Count-1;i>=0;i--)
            {
                var pulse=echoes[i];
                if(pulse.due>Time.time) continue;
                echoes.RemoveAt(i);
                if(Field==null || Dead || finishing) continue;
                var cut=pulse.cut;
                if(pulse.chord && pulse.seal is Temper art)Fx.ChordTrace(cut,Field,art,BladeStyle);
                else
                {
                    if(pulse.seal is Temper mark)Fx.SealTrace(cut,Field,mark);
                    else if(pulse.bladeArc==0 && seals!=0)Fx.Etch(cut,Field,BladeStyle,false);
                    if(pulse.bladeArc>0) Fx.Reap(cut.Origin,cut.Aim,cut.Length,pulse.bladeArc,false,Field);
                    else if(pulse.seal is not (Temper.Moonbeam or Temper.Blitz)) Fx.CastTrace(cut,Field,pulse.seal);
                }
                GameSound.Play("Air",.16f,1.4f);
                for(int j=Enemy.Alive.Count-1;j>=0;j--)
                {
                    var e=Enemy.Alive[j];
                    if(e.Field!=Field) continue;
                    Vector2 target=e.transform.position;
                    if(pulse.bladeArc>0)
                    {
                        if(!DaggerCombo.InReach(0,cut.Origin,cut.Origin,cut.Aim,target,cut.Length,pulse.bladeArc) ||
                            !Field.Clear(cut.Origin,target)) continue;
                    }
                    else if(!cut.Contains(target,Field)) continue;
                    var push=cut.Push(e.transform.position);
                    if(pulse.bladeArc>0) Fx.WoodsContact(target,cut.Aim,push,0,2,0);
                    else Fx.SlamImpact(target,push,1);
                    float blade=pulse.bladeArc>0 && BladeStyle==2 ? BladeContact(e,push,false,1) : 1;
                    echoForm=pulse.crimson;
                    try { e.TakeHit(pulse.damage*TargetFactor(e)*blade,push); }
                    finally { echoForm=null; }
                }
            }
        }
    }
}
