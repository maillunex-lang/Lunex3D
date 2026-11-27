using System;
using System.Collections.Generic;
using System.Linq;

namespace Lunex.AL06
{
    public sealed class CombatSimulation
    {
        readonly SortedDictionary<(long,long),Action> queue = new();
        readonly List<CombatEvent> log = new();
        readonly CombatRandom random;
        long sequence, order, casts;
        public readonly CombatRules Rules;
        public readonly Dictionary<int,CombatantState> Units = new();
        public readonly Dictionary<int,SkillDefinition> Skills;
        public Func<Point2,Point2,bool> Traversable = (_,__)=>true;
        public long Now { get; private set; }
        public IReadOnlyList<CombatEvent> Events => log;
        public uint RandomState => random.State;
        public CombatSimulation(CombatRules rules,uint seed)
        {
            Rules=rules; random=new CombatRandom(seed); Skills=rules.skills.ToDictionary(x=>x.id);
            Schedule(1000,Recover);
        }
        public void Schedule(long time,Action action) => queue.Add((Math.Max(Now,time),++order),action);
        public void Advance(long timestamp)
        {
            if(timestamp<Now) throw new ArgumentOutOfRangeException(nameof(timestamp));
            while(queue.Count>0)
            {
                var next=queue.First();
                if(next.Key.Item1>timestamp) break;
                queue.Remove(next.Key);
                Now=next.Key.Item1;
                next.Value();
            }
            Now=timestamp;
            foreach(var unit in Units.Values) unit.Shields.RemoveAll(shield=>shield.Expires<=Now || shield.Amount<=0);
        }
        void Recover()
        {
            foreach(var unit in Units.Values.OrderBy(x=>x.Id))
            {
                if(!unit.Alive) continue;
                if(unit.HpRegen>0 && unit.Hp<unit.MaxHp) BuffSystem.PublishHp(this,unit,unit.Hp+unit.HpRegen);
                if(Now%10000==0) unit.Sp=Math.Min(unit.MaxSp,unit.Sp+10);
                if(Now%5000==0 && unit.SpiritRegen>0) unit.Spirit=Math.Min(unit.MaxSpirit,unit.Spirit+unit.SpiritRegen);
            }
            Schedule(Now+1000,Recover);
        }
        public void Emit(CombatEventKind kind,int actor,int target=0,SkillDefinition skill=null,
            EffectDefinition effect=null,double amount=0,long due=0,long cast=0,string detail="",int skillId=0)
            => log.Add(new CombatEvent(Now,++sequence,kind,actor,target,skill?.id??skillId,skill?.actionId??0,effect?.id??0,amount,due,cast,detail));
        public double Draw(string label,int actor,int target,SkillDefinition skill,EffectDefinition effect,long cast)
        {
            double result=random.Next();
            Emit(CombatEventKind.Rng,actor,target,skill,effect,result,cast:cast,detail:label);
            return result;
        }
        public long NewCast() => ++casts;
        public bool Submit(int actor,int skill,int target,Point2? ground=null) => SkillExecutor.Begin(this,actor,skill,target,ground);
        public bool Basic(int id,int target)
        {
            if(!Units.TryGetValue(id,out var a)) return false;
            int initial=Rules.skills.First(s=>s.classId==a.ClassId && s.phase==1 && s.rank==a.Rank).id;
            return Submit(id,initial,target);
        }
        public void ApplyDamage(int actor,CombatantState target,DamageResult damage,SkillDefinition skill=null,EffectDefinition effect=null,long cast=0)
        {
            if(!target.Alive || !damage.Hit) return;
            double amount=damage.Amount;
            double applied=amount>0?BuffSystem.Absorb(target,amount,Now):amount;
            double previous=target.Hp;
            BuffSystem.PublishHp(this,target, target.Hp-applied<1 && applied>0?0:target.Hp-applied);
            Emit(CombatEventKind.DamageApplied,actor,target.Id,skill,effect,amount,cast:cast,
                detail:FormattableString.Invariant($"hpDelta={previous-target.Hp:R};block={damage.Block};crit={damage.Crit}"));
            if(!target.Alive)
            {
                target.Generation++; target.Shields.Clear(); target.ControlUntil.Clear();
                Emit(CombatEventKind.Death,actor,target.Id,skill,effect,cast:cast);
            }
        }
        public void Revive(int id)
        {
            var unit=Units[id];
            if(unit.Alive) return;
            unit.Generation++; unit.Hp=unit.MaxHp; unit.Mp=unit.MaxMp;
            unit.BusyUntil=unit.StiffUntil=Now; unit.LastBasic=0;
            Emit(CombatEventKind.Revived,id);
        }
    }

    public static class TargetResolver
    {
        public static bool Enemy(CombatantState caster,CombatantState target) => target!=null && target.Alive && target.Team!=caster.Team;
        public static IEnumerable<CombatantState> Resolve(CombatSimulation sim,CombatantState a,CombatantState b,
            Point2 point,Point2 forward, EffectDefinition effect)
        {
            if(effect.shape==1)
            {
                if(Enemy(a,b)) yield return b;
                yield break;
            }
            Point2 center=effect.shape==2?point:a.Position;
            var candidates=sim.Units.Values.Where(unit=>Enemy(a,unit))
                .OrderBy(unit=>(unit.Position-center).Length).ThenBy(unit=>unit.Id);
            int count=0;
            foreach(var unit in candidates)
            {
                Point2 offset=unit.Position-center;
                double length=offset.Length, along=forward.Dot(offset);
                if(length<effect.minimum) continue;
                bool inside=effect.shape switch
                {
                    2 or 5 => length<=effect.distance,
                    3 => length<=effect.distance && (length<.00001 || along/length>=Math.Cos(effect.angle*Math.PI/360)),
                    4 => along>=0 && along<=effect.distance && Math.Abs(forward.X*offset.Y-forward.Y*offset.X)<=effect.angle*.5,
                    _ => false
                };
                if(!inside) continue;
                yield return unit;
                if(++count>=effect.limit && effect.limit>0) yield break;
            }
        }
    }
}
