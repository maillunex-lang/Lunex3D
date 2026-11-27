using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Lunex.AL05
{
    public sealed class DiagnosticPlayer : MonoBehaviour, IPlayerCommands, ICombatHudState
    {
        [SerializeField] CoastCamera cameraRig;
        [SerializeField] DiagnosticTarget[] targets;
        [SerializeField] Vector3 navigationCenter;
        [SerializeField] Vector3 navigationSize = new Vector3(56, 4, 56);
        [SerializeField] float speed = 5, selectRange = 10;
        readonly Dictionary<int, float> cooldowns = new();
        Vector3 direction;
        Vector3[] corners = System.Array.Empty<Vector3>();
        int corner, combatFrame = -1;
        NavMeshDataInstance mesh;
        public HudActor Player => new HudActor("", 100, 100);
        public bool TryGetTarget(out HudActor actor)
        {
            actor = Selected ? new HudActor(Selected.DisplayName, Selected.HitPoints, 100,
                Selected.transform.position + Vector3.up * 1.65f) : default;
            return Selected != null;
        }

        public bool AutoEnabled { get; private set; }
        public int SelectedTargetId => Selected ? Selected.Id : 0;
        public DiagnosticTarget Selected { get; private set; }
        public string LastCommand { get; private set; }
        public int CombatCommands { get; private set; }
        public PlayerCommand LastCombatCommand { get; private set; }
        public Vector3 MoveDirection => direction;
        public float SkillCooldown(int id) => cooldowns.TryGetValue(id, out float end) ? Mathf.Max(0, end - Time.unscaledTime) : 0;
        public bool CanUseSkill(int id) => id > 0 && SkillCooldown(id) == 0;

        public void Bind(CoastCamera rig, DiagnosticTarget[] candidates, Vector3 center)
        {
            cameraRig = rig;
            targets = candidates;
            navigationCenter = center;
        }

        void OnEnable()
        {
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.Translate(navigationCenter - Vector3.up * .5f),
                    size = new Vector3(navigationSize.x, 1, navigationSize.z) }
            };
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources,
                new Bounds(navigationCenter, navigationSize), Vector3.zero, Quaternion.identity);
            if (data) mesh = NavMesh.AddNavMeshData(data);
        }

        void OnDisable() { if (mesh.valid) mesh.Remove(); }

        public bool Submit(PlayerCommand command)
        {
            if (command.Source == CommandSource.Automation && !AutoEnabled) return false;
            switch (command.Kind)
            {
                case CommandKind.SetAuto:
                    if (command.Id != 0 && direction != Vector3.zero) return false;
                    AutoEnabled = command.Id != 0;
                    StopRoute();
                    break;
                case CommandKind.MoveVector:
                    if (direction == command.Point) return true;
                    direction = command.Point;
                    if (direction == Vector3.zero) return true;
                    StopRoute();
                    break;
                case CommandKind.MoveTo:
                    if (direction != Vector3.zero || !TryRoute(command.Point)) return false;
                    break;
                case CommandKind.SelectTarget:
                    var target = targets.FirstOrDefault(candidate => candidate.Id == command.Id);
                    if (!Valid(target)) return false;
                    Selected = target;
                    break;
                case CommandKind.CycleTarget:
                    var ordered = targets.Where(Valid)
                        .OrderBy(candidate => ScreenPriority(candidate))
                        .ThenBy(candidate => (candidate.transform.position - transform.position).sqrMagnitude)
                        .ThenBy(candidate => candidate.Id).ToArray();
                    if (ordered.Length == 0) return false;
                    Selected = ordered[(System.Array.IndexOf(ordered, Selected) + 1) % ordered.Length];
                    break;
                case CommandKind.Attack:
                case CommandKind.Skill:
                    if (combatFrame == Time.frameCount || (command.Kind == CommandKind.Skill && !CanUseSkill(command.Id))) return false;
                    combatFrame = Time.frameCount;
                    LastCombatCommand = command;
                    CombatCommands++;
                    if (command.Kind == CommandKind.Skill) cooldowns[command.Id] = Time.unscaledTime + 2;
                    break;
            }
            if (command.Source == CommandSource.Player && command.Kind != CommandKind.SetAuto && AutoEnabled)
            {
                AutoEnabled = false;
                if (command.Kind != CommandKind.MoveTo) StopRoute();
            }
            LastCommand = $"{command.Kind} {command.Id}";
            if (command.Kind != CommandKind.MoveVector)
                Debug.Log($"AL-05 command {LastCommand}, target={SelectedTargetId}, auto={AutoEnabled}");
            return true;
        }

        bool TryRoute(Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out NavMeshHit end, .35f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(transform.position, out NavMeshHit start, .5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete) return false;
            corners = path.corners;
            corner = 1;
            return true;
        }

        void StopRoute() => corner = corners.Length;

        bool Valid(DiagnosticTarget target)
        {
            if (!target || !target.Available || Vector3.Distance(transform.position, target.transform.position) > selectRange) return false;
            if (Physics.Linecast(transform.position + Vector3.up, target.transform.position + Vector3.up * .5f,
                out RaycastHit hit, ~(1 << 2)))
                return hit.collider.GetComponent<DiagnosticTarget>() == target;
            return true;
        }

        float ScreenPriority(DiagnosticTarget target)
        {
            Vector3 point = cameraRig.View.WorldToViewportPoint(target.transform.position + Vector3.up);
            if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1) return float.PositiveInfinity;
            return (new Vector2(point.x, point.y) - Vector2.one * .5f).sqrMagnitude;
        }

        void Update()
        {
            if (Selected && !Valid(Selected)) Selected = null;
            Vector3 position = transform.position;
            if (direction != Vector3.zero)
            {
                Vector3 next = position + direction * (speed * Time.deltaTime);
                if (NavMesh.SamplePosition(next, out NavMeshHit hit, .2f, NavMesh.AllAreas)) transform.position = hit.position;
            }
            else if (corner < corners.Length)
            {
                transform.position = Vector3.MoveTowards(position, corners[corner], speed * Time.deltaTime);
                if ((transform.position - corners[corner]).sqrMagnitude < .0001f) corner++;
            }
        }
    }
}
