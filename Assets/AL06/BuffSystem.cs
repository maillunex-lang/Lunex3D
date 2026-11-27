using System;
using System.Linq;
namespace Lunex.AL06
{
    public static class BuffSystem
    {
        public const int ShieldId=1024260003;
        public static int[] GrantArcher(CombatSimulation sim,CombatantState unit,int stage)
        {
            if(unit.ClassId!=2 || stage<2007) return Array.Empty<int>();
            int[] ids=stage>=3007 ? new[]{1024260001,1024260002,1024260003,1024260004,1024260005} : new[]{1024260001,1024260002};
            return ids.Where(id=>SetLearned(sim,unit,id,true)).ToArray();
        }

        public static bool SetLearned(CombatSimulation sim,CombatantState unit,int id,bool on)
        {
            if (!(on ? unit.Learned.Add(id) : unit.Learned.Remove(id))) return false;
            sim.Emit(on?CombatEventKind.SkillGranted:CombatEventKind.SkillRemoved,unit.Id,skillId:id);
            int sign = on ? 1 : -1;
            if(id==1024260002) unit.DamageAdd+=sign*.1;
            if(id==1024260004) unit.DamageAdd+=sign*.05;
            if(id==1024260005)
            {
                unit.DamageAdd+=sign*.1;
                unit.DamageSub+=sign*.1;
                sim.Emit(on?CombatEventKind.AuraApplied:CombatEventKind.AuraRemoved,unit.Id,unit.Id,skillId:id);
            }
            return true;
        }

        public static void PublishHp(CombatSimulation sim,CombatantState unit,double hp)
        {
            unit.Hp=Math.Min(unit.MaxHp,Math.Max(0,hp));
            if(!unit.Alive || (int)(100*unit.Hp/unit.MaxHp)>30 || !unit.Learned.Contains(ShieldId) ||
                CooldownSystem.Remaining(unit,ShieldId,0,sim.Now)>0) return;
            unit.Personal[ShieldId]=sim.Now+90000;
            unit.Shields.Add(new Shield { Amount=.2*unit.MaxHp,Expires=sim.Now+7000 });
            sim.Emit(CombatEventKind.BuffApplied,unit.Id,unit.Id,skillId:ShieldId,amount:.2*unit.MaxHp,due:sim.Now+7000);
        }

        public static double Absorb(CombatantState unit,double damage,long now)
        {
            unit.Shields.RemoveAll(s=>s.Expires<=now || s.Amount<=0);
            foreach(Shield s in unit.Shields.OrderBy(s=>s.Expires))
            {
                double amount=Math.Min(s.Amount,damage);
                s.Amount-=amount;
                damage-=amount;
            }
            return damage;
        }
    }

    public static class CooldownSystem
    {
        public static long Remaining(CombatantState a,int id,int group,long now)
        {
            a.Personal.TryGetValue(id,out long ready);
            if(group!=0 && a.Groups.TryGetValue(group,out long shared)) ready=Math.Max(ready,shared);
            return Math.Max(0,ready-now);
        }

        public static void Start(CombatantState a,SkillDefinition skill,long now)
        {
            a.Personal[skill.id]=now+Math.Max(1,skill.cooldown);
            if(skill.groupId!=0) a.Groups[skill.groupId]=now+Math.Max(1,skill.groupCooldown);
        }
    }
}
