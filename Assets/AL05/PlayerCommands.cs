using UnityEngine;

namespace Lunex.AL05
{
    public enum CommandSource { Player, Automation }
    public enum CommandKind { MoveVector, MoveTo, SelectTarget, CycleTarget, Attack, Skill, SetAuto }

    public readonly struct PlayerCommand
    {
        public readonly CommandKind Kind;
        public readonly Vector3 Point;
        public readonly int Id, TargetId;
        public readonly CommandSource Source;
        public PlayerCommand(CommandKind kind, Vector3 point = default, int id = 0, CommandSource source = CommandSource.Player, int targetId = 0)
        {
            Kind = kind;
            Point = point;
            Id = id;
            TargetId = targetId;
            Source = source;
        }
    }

    public interface IPlayerCommands
    {
        // Acceptance, gameplay rules, and auto cancellation are owned by the receiver.
        bool Submit(PlayerCommand command);
    }

    public readonly struct HudActor
    {
        public readonly string Name;
        public readonly int HitPoints, MaxHitPoints;
        public readonly Vector3 MarkerPosition;

        public HudActor(string name, int hitPoints, int maxHitPoints, Vector3 markerPosition = default)
        {
            Name = name;
            HitPoints = hitPoints;
            MaxHitPoints = maxHitPoints;
            MarkerPosition = markerPosition;
        }
    }

    public interface ICombatHudState
    {
        HudActor Player { get; }
        bool TryGetTarget(out HudActor actor);
        bool AutoEnabled { get; }
        int SelectedTargetId { get; }
        float SkillCooldown(int skillId);
        bool CanUseSkill(int skillId);
    }
}
