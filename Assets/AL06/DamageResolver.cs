using System;
namespace Lunex.AL06
{
    public readonly struct DamageResult
    {
        public readonly double Amount;
        public readonly bool Hit, Crit, Block;
        public DamageResult(double amount,bool hit,bool crit=false,bool block=false) { Amount=amount; Hit=hit; Crit=crit; Block=block; }
    }
    public static class DamageResolver
    {
        static double Div(double a,double b) => b==0 ? 0 : a/b;
        public static DamageResult Calculate(CombatantState a,CombatantState b,EffectDefinition e,
            double defenceCoefficient, bool pvp, Func<string,double> draw)
        {
            if (b.Immune || b.ImmuneOnce) { b.ImmuneOnce=false; return new DamageResult(0,false); }
            if(e.mode=="nodamage") return new DamageResult(0,true);
            double attack = a.Attack+a.Level*a.AttackPerLevel+(b.Monster?a.MonsterFlat:0);
            double hit = e.hit>0 ? (int)e.hit/100 :
                Math.Max(0,.15*Div(a.Hit*(1+a.HitX),b.Dodge*(1+a.DodgeX))+.75-b.DodgeRate);
            if(draw("hit")>=hit) return new DamageResult(0,false);
            if (e.mode.Equals("ADDHP",StringComparison.OrdinalIgnoreCase) ||
                e.mode.Equals("ADDMAXHP_PER",StringComparison.OrdinalIgnoreCase))
                return new DamageResult(Math.Ceiling(e.percent>0 ? -b.MaxHp*e.percent/100 : -e.flat),true);
            if (e.mode.Equals("ADD_LEVELHP",StringComparison.OrdinalIgnoreCase))
                return new DamageResult(Math.Ceiling(-e.flat*a.Level),true);
            if(e.mode!="prodamage") return new DamageResult(0,false);
            double defence=Math.Max(1,b.Defence-a.DefencePierce)*(1-b.DefenceAbsorb);
            double scaled=Div(defence,defence+b.Level*defenceCoefficient);
            double reduction=pvp ? .55+.25*scaled : .8*scaled;
            double raw=(attack*(.99+.02*draw("variance"))*e.percent/100+e.flat)*(1-reduction);
            double cr=a.Crit*(1+a.CritX), ct=b.CritDef*(1+b.CritDefX);
            double crit=e.crit>0 ? (int)e.crit/100 : .4*Div(cr,cr+3*ct);
            double result=raw+a.AbsAttack;
            double roll=draw("crit_draw"), ignore=Math.Max(0,a.IgnoreDef), super=Math.Max(0,a.Super-b.DefSuper);
            bool critical=false;
            if(roll<ignore) result=Div(raw,1-reduction)+a.AbsAttack;
            else if(roll<ignore+super) result*=Math.Max(1.5,2.5+a.SuperValue-b.DefSuperValue);
            else if(roll<ignore+super+crit) { result*=Math.Max(1.2,a.CritValue-b.CritReduction); critical=true; }
            bool blocked=draw("block")<Math.Max(0,b.Parry);
            if(blocked) result-=b.ParryValue;
            result=Math.Max(a.Level*.1,result);
            result*=Math.Max(.05,1+a.DamageAdd-b.DamageSub+(b.Monster?a.MonsterRatio:0));
            result+=a.ExtraDamage-b.ExtraSubDamage;
            return new DamageResult(Math.Ceiling(result<0?1:result),true,critical,blocked);
        }
    }
}
