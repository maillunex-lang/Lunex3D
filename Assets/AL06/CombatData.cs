using System;
using System.Collections.Generic;

namespace Lunex.AL06
{
    [Serializable] public sealed class SkillDefinition
    {
        public string key, name, family, kind;
        public int id, classId, phase, rank, actionId, targetCode, noTargetCode, faction, cooldown, groupId, groupCooldown, stiff, prep, interval, channel, costType;
        public double range, clientRange, cost;
        public bool cdAtStart, requireTarget;
        public EffectDefinition[] effects;
    }
    [Serializable] public sealed class EffectDefinition
    {
        public int id, slot, type, shape, limit, delay, operation, repeat, repeatTime;
        public double distance, minimum, angle, percent, flat, hit, crit;
        public bool resolved;
        public string mode, parameters;
    }
    [Serializable] public sealed class ComboTransition { public int previous, requested, result, window; }
    [Serializable] public sealed class DistanceVariant { public int requested, result; }
    [Serializable] public sealed class LevelDefence { public int level; public double pve, pvp; }

    [Serializable] public sealed class CombatRules
    {
        public SkillDefinition[] skills;
        public ComboTransition[] transitions;
        public DistanceVariant[] variants;
        public LevelDefence[] levels;
        public int comboResetMs = 3500, initialChannelTickMs = 10, castStepMs = 10;
        public bool resetComboOnMove;
    }

    public readonly struct Point2
    {
        public readonly double X, Y;
        public Point2(double x, double y) { X=x; Y=y; }
        public double Length => Math.Sqrt(X*X+Y*Y);
        public Point2 Unit => Length > .00001 ? this * (1/Length) : new Point2(1,0);
        public double Dot(Point2 other) => X*other.X+Y*other.Y;
        public static Point2 operator -(Point2 a, Point2 b) => new Point2(a.X-b.X,a.Y-b.Y);
        public static Point2 operator +(Point2 a, Point2 b) => new Point2(a.X+b.X,a.Y+b.Y);
        public static Point2 operator *(Point2 a, double b) => new Point2(a.X*b,a.Y*b);
        public override string ToString() => FormattableString.Invariant($"{X:R}/{Y:R}");
    }

    public sealed class CombatantState
    {
        public int Id, Team, ClassId, Level = 20, Rank = 1, Generation;
        public string Name;
        public Point2 Position, Forward = new Point2(1,0);
        public double Hp=1000, MaxHp=1000, Mp=100, MaxMp=100, Sp, MaxSp=100, Xp, Spirit, MaxSpirit=100;
        public double Attack=100, AttackPerLevel, Defence=20, Hit=100, Dodge=10, HitX, DodgeX, DodgeRate,
            DefencePierce, DefenceAbsorb, AbsAttack, Crit, CritX, CritDef, CritDefX, CritValue=1.5, CritReduction,
            Parry, ParryValue, IgnoreDef, Super, DefSuper, SuperValue, DefSuperValue, DamageAdd, DamageSub,
            ExtraDamage, ExtraSubDamage, MonsterRatio, MonsterFlat, HpRegen, SpiritRegen;
        public bool Monster, Immune, ImmuneOnce;
        public long BusyUntil, StiffUntil, LastBasicAt, LastVariantAt = -5000;
        public int LastBasic;
        public readonly HashSet<int> Learned = new();
        public readonly Dictionary<int,long> Personal = new(), Groups = new();
        public readonly List<Shield> Shields = new();
        public readonly Dictionary<int,long> ControlUntil = new();
        public bool Alive => Hp >= 1;
    }

    public sealed class Shield { public double Amount; public long Expires; }
    public enum CombatEventKind { CommandAccepted, CommandRejected, CastStarted, CastEnded, ChannelTick,
        EffectScheduled, ResolveEligibleTargets, EffectResolved, Motion, Unsupported, Rng, Miss,
        DamageApplied, Death, Revived, ResourceSpent, BuffApplied, SkillGranted, SkillRemoved, AuraApplied, AuraRemoved, PhaseChanged, DistanceVariantSelected }
    public readonly struct CombatEvent
    {
        public readonly long Time, Sequence, Due, Cast;
        public readonly int Actor, Target, Skill, Action, Effect;
        public readonly double Amount;
        public readonly CombatEventKind Kind;
        public readonly string Detail;
        public CombatEvent(long time,long seq,CombatEventKind kind,int actor,int target,int skill,int action,int effect,double amount,long due,long cast,string detail)
        { Time=time; Sequence=seq; Kind=kind; Actor=actor; Target=target; Skill=skill; Action=action; Effect=effect; Amount=amount; Due=due; Cast=cast; Detail=detail; }
        public override string ToString() => FormattableString.Invariant($"{Time},{Sequence},{Kind},{Actor},{Target},{Skill},{Action},{Effect},{Amount:R},{Due},{Cast},{Detail}");
    }

    public sealed class CombatRandom
    {
        uint state;
        public uint State => state;
        public CombatRandom(uint seed) { state = seed == 0 ? 1u : seed; }
        public double Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state / 4294967296d; }
    }
}
