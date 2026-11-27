using System;
using System.Globalization;
using System.Linq;

namespace Lunex.AL06
{
    public static class SkillExecutor
    {
        public static bool Begin(CombatSimulation sim,int actor,int requested,int target,Point2? ground)
        {
            sim.Units.TryGetValue(actor,out var a);
            sim.Units.TryGetValue(target,out var b);
            sim.Skills.TryGetValue(requested,out var skill);
            bool Reject(string reason)
            {
                sim.Emit(CombatEventKind.CommandRejected,actor,target,skill,detail:reason);
                return false;
            }
            if(a==null || !a.Alive || skill==null || !a.Learned.Contains(requested) || skill.kind=="class_passive")
                return Reject("unavailable");
            if(target!=0 && !TargetResolver.Enemy(a,b)) return Reject("invalid target");
            bool composing=false, variant=false;
            double distance=b==null?0:(b.Position-a.Position).Length;
            if(skill.phase==1)
            {
                bool recent=a.LastBasic!=0 && (sim.Rules.comboResetMs<=0 || sim.Now-a.LastBasicAt<sim.Rules.comboResetMs);
                var change=recent?sim.Rules.transitions.FirstOrDefault(t=>t.previous==a.LastBasic && t.requested==requested):null;
                if(change!=null)
                {
                    if(sim.Now-a.LastBasicAt<change.window) return Reject("combo window");
                    skill=sim.Skills[change.result];
                    composing=true;
                }
                if(skill.id==requested && b!=null && distance>skill.clientRange && sim.Now-a.LastVariantAt>=5000)
                {
                    var choice=sim.Rules.variants.FirstOrDefault(t=>t.requested==requested);
                    if(choice!=null && a.Learned.Contains(choice.result)) { skill=sim.Skills[choice.result]; variant=true; }
                }
            }
            if(!a.Learned.Contains(skill.id)) return Reject("phase not learned");
            if(sim.Now<a.BusyUntil || (!composing && sim.Now<a.StiffUntil)) return Reject("casting or recovery");
            if(a.ControlUntil.TryGetValue(4,out long locked) && sim.Now<locked) return Reject("control");
            if(CooldownSystem.Remaining(a,skill.id,skill.groupId,sim.Now)>0) return Reject("cooldown");
            if(b!=null && skill.targetCode==5 && distance>skill.range) return Reject("out of range");
            if(b==null && skill.noTargetCode==1 && (!ground.HasValue || (ground.Value-a.Position).Length>skill.range))
                return Reject("ground point required");
            if(b==null && skill.noTargetCode==0 && skill.requireTarget) return Reject("target required");
            double amount=Cost(a,skill);
            if(!CanPay(a,skill.costType,amount)) return Reject("resource");
            var aim=b!=null && skill.targetCode==5 ? b.Position : ground ?? a.Position;
            Point2 forward=(aim-a.Position).Length>.00001?(aim-a.Position).Unit:a.Forward;
            a.Forward=forward;
            long start=sim.Now,end=start+Math.Max(1,skill.prep>0?skill.prep:sim.Rules.castStepMs),cast=sim.NewCast();
            int generation=a.Generation;
            a.BusyUntil=end+Math.Max(0,skill.channel);
            a.StiffUntil=start+skill.stiff;
            if(skill.phase>0) { a.LastBasic=skill.id; a.LastBasicAt=start; }
            if(variant) { a.LastVariantAt=start; sim.Emit(CombatEventKind.DistanceVariantSelected,actor,target,skill,cast:cast); }
            if(skill.cdAtStart) CooldownSystem.Start(a,skill,start);
            sim.Emit(CombatEventKind.CommandAccepted,actor,target,skill,cast:cast);
            if(composing) sim.Emit(CombatEventKind.PhaseChanged,actor,target,skill,cast:cast);
            sim.Emit(CombatEventKind.CastStarted,actor,target,skill,cast:cast);
            bool Live()=>a.Alive && a.Generation==generation;
            int targetGeneration=b?.Generation??0;
            sim.Schedule(end,()=>
            {
                if(!Live() || !CanPay(a,skill.costType,amount)) return;
                Spend(a,skill.costType,amount);
                if(amount>0) sim.Emit(CombatEventKind.ResourceSpent,actor,target,skill,amount:amount,cast:cast);
                if(!skill.cdAtStart) CooldownSystem.Start(a,skill,sim.Now);
                sim.Emit(CombatEventKind.CastEnded,actor,target,skill,cast:cast);
                void QueueEffects(string anchor)
                {
                    foreach(var e in skill.effects)
                    {
                        long due=sim.Now+Math.Max(0,e.delay);
                        sim.Emit(CombatEventKind.EffectScheduled,actor,target,skill,e,due:due,cast:cast,detail:anchor);
                        sim.Schedule(due,()=>
                        {
                            if(!Live()) return;
                            Resolve(sim,a,b,targetGeneration,aim,forward,skill,e,cast);
                        });
                    }
                }
                if(skill.channel<=0 || skill.interval<=0) QueueEffects(skill.prep>0?"prep_end":"cast_end");
                else
                {
                    int first=Math.Max(1,sim.Rules.initialChannelTickMs);
                    foreach(int tick in Enumerable.Range(0,skill.channel/skill.interval+1))
                    {
                        int offset=tick==0?Math.Min(first,skill.channel):tick*skill.interval;
                        sim.Schedule(end+offset,()=>
                        {
                            if(!Live()) return;
                            sim.Emit(CombatEventKind.ChannelTick,actor,target,skill,cast:cast);
                            QueueEffects("channel_tick");
                        });
                    }
                }
            });
            return true;
        }

        static void Resolve(CombatSimulation sim,CombatantState a,CombatantState b,int targetGeneration,Point2 aim,
            Point2 forward,SkillDefinition skill,EffectDefinition effect,long cast)
        {
            var direct=b!=null && b.Generation==targetGeneration && b.Alive?b:null;
            if(!effect.resolved)
            {
                sim.Emit(CombatEventKind.Unsupported,a.Id,b?.Id??0,skill,effect,cast:cast,detail:"unresolved slot");
                return;
            }
            if(effect.type==3)
            {
                double distance=Argument(effect,0);
                var dest=a.Position+forward*distance;
                if(sim.Traversable(a.Position,dest))
                {
                    a.Position=dest;
                    sim.Emit(CombatEventKind.Motion,a.Id,0,skill,effect,cast:cast);
                }
                sim.Emit(CombatEventKind.EffectResolved,a.Id,0,skill,effect,cast:cast);
                return;
            }
            if(direct!=null && effect.shape==1 && (direct.Position-a.Position).Length>skill.range) direct=null;
            var targets=TargetResolver.Resolve(sim,a,direct,direct?.Position??aim,forward,effect).ToArray();
            sim.Emit(CombatEventKind.ResolveEligibleTargets,a.Id,b?.Id??0,skill,effect,targets.Length,cast:cast);
            foreach(var unit in targets)
            {
                bool pvp=!a.Monster && !unit.Monster;
                var level=sim.Rules.levels.FirstOrDefault(x=>x.level==unit.Level);
                double coeff=level==null?50:pvp?level.pvp:level.pve;
                var damage=DamageResolver.Calculate(a,unit,effect,coeff,pvp,name=>sim.Draw(name,a.Id,unit.Id,skill,effect,cast));
                if(!damage.Hit) sim.Emit(CombatEventKind.Miss,a.Id,unit.Id,skill,effect,cast:cast);
                else
                {
                    if(effect.mode!="nodamage") sim.ApplyDamage(a.Id,unit,damage,skill,effect,cast);
                    if(unit.Alive && effect.operation==4 &&
                        sim.Draw("control",a.Id,unit.Id,skill,effect,cast)<Argument(effect,0)/100)
                    {
                        unit.ControlUntil[4]=Math.Max(unit.ControlUntil.TryGetValue(4,out long current)?current:0,
                            sim.Now+(long)Argument(effect,1));
                        sim.Emit(CombatEventKind.BuffApplied,a.Id,unit.Id,skill,effect,due:unit.ControlUntil[4],cast:cast);
                    }
                }
            }
            sim.Emit(CombatEventKind.EffectResolved,a.Id,b?.Id??0,skill,effect,targets.Length,cast:cast);
        }

        static double Argument(EffectDefinition effect,int index)
        {
            string[] parts=(effect.parameters??"").Split(',');
            return index<parts.Length && double.TryParse(parts[index],NumberStyles.Float,CultureInfo.InvariantCulture,out double n)?n:0;
        }
        static double Cost(CombatantState a,SkillDefinition s)=>s.costType switch
        {
            3=>a.Hp*s.cost/100, 4=>a.Mp*s.cost/100, 7=>a.MaxHp*s.cost/100, 8=>a.MaxMp*s.cost/100, _=>s.cost
        };
        static bool CanPay(CombatantState a,int type,double n)=>type switch
        {
            1 or 3 or 7=>a.Hp>n, 2 or 4 or 8=>a.Mp>=n, 5=>a.Sp>=n, 6=>a.Xp>=n, 9=>a.Spirit>=n, _=>n==0
        };
        static void Spend(CombatantState a,int type,double n)
        {
            switch(type)
            {
                case 1: case 3: case 7: a.Hp-=n; break;
                case 2: case 4: case 8: a.Mp-=n; break;
                case 5: a.Sp-=n; break;
                case 6: a.Xp-=n; break;
                case 9: a.Spirit-=n; break;
            }
        }
    }
}
