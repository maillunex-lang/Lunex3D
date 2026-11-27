using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Lunex.AL05
{
    public sealed class CoastHud : MonoBehaviour
    {
        [SerializeField] public HudLayout Layout;
        [SerializeField] public RectTransform combatCluster;
        [SerializeField] public HudAction[] controls;
        [SerializeField] public CoastCamera cameraRig;
        [SerializeField] public MonoBehaviour receiver;
        [SerializeField] public DiagnosticPlayer diagnostic;
        [SerializeField] public SkillCatalog catalog;
        [SerializeField] public RectTransform joystick, thumb, targetMarker;
        [SerializeField] public GameObject catalogPanel, mapPanel;
        [SerializeField] public Image attackIcon, autoIcon, hpFill;
        [SerializeField] public Sprite[] attacks;
        [SerializeField] public Sprite autoOn, autoOff, disabledSkill;
        [SerializeField] public Image[] slotIcons;
        [SerializeField] public Text[] slotCaptions, catalogRows, catalogJumps;
        [SerializeField] public Text playerLabel, autoLabel, targetLabel, pageLabel, catalogLabel, diagnosticsLabel;
        readonly List<SkillEntry> hotbar = new();
        readonly Dictionary<int, int> firstPages = new();
        List<SkillEntry> entries;
        int classId = 1, page, lastPage, catalogPage;
        int skillRevision;
        UniversalRenderPipelineAsset scaledPipeline;
        float initialRenderScale;
        IPlayerCommands Commands => (IPlayerCommands)receiver;
        ICombatHudState State => (ICombatHudState)receiver;
        public int SelectedClassId => classId;
        public int Page => page;
        public int PageCount => Mathf.Max(1, (hotbar.Count + slotIcons.Length - 1) / slotIcons.Length);
        public int Revision => skillRevision;

        void Awake()
        {
            Layout.Refresh();
            ShowJoystick(null, Vector2.zero);
            SelectClass(classId);
        }

        public void SelectClass(int value)
        {
            classId = value;
            entries = catalog.ForClass(classId);
            hotbar.Clear();
            foreach (SkillEntry entry in entries)
                if (entry.hotbar && !entry.passive) hotbar.Add(entry);
            page = lastPage = Mathf.Clamp(FirstPage, 0, PageCount - 1);
            catalogPage = 0;
            attackIcon.sprite = attacks[classId - 1];
            playerLabel.text = $"{SkillCatalog.ClassNames[classId - 1]}  ·  HP 100/100";
            RefreshBindings();
        }

        int FirstPage => firstPages.TryGetValue(classId, out int index) ? index : 0;

        public HudAction Hit(Vector2 screenPosition)
        {
            for (int i = controls.Length - 1; i >= 0; i--)
            {
                HudAction action = controls[i];
                if (action.isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)action.transform, screenPosition)) return action;
            }
            return null;
        }

        public void Invoke(HudAction action)
        {
            switch (action.kind)
            {
                case HudActionKind.Attack:
                    Commands.Submit(new PlayerCommand(CommandKind.Attack, targetId: State.SelectedTargetId)); break;
                case HudActionKind.Target: Submit(CommandKind.CycleTarget); break;
                case HudActionKind.Auto: Submit(CommandKind.SetAuto, State.AutoEnabled ? 0 : 1); break;
                case HudActionKind.Skill: Cast(page * slotIcons.Length + action.index, hotbar); break;
                case HudActionKind.CatalogEntry: Cast(catalogPage * catalogRows.Length + action.index, entries); break;
                case HudActionKind.JumpToSkillPage:
                    int row = catalogPage * catalogRows.Length + action.index;
                    if (row < entries.Count)
                    {
                        int slot = hotbar.IndexOf(entries[row]);
                        if (slot >= 0) SetPage(slot / slotIcons.Length);
                    }
                    break;
                case HudActionKind.Map: mapPanel.SetActive(!mapPanel.activeSelf); break;
                case HudActionKind.Catalog:
                    catalogPanel.SetActive(!catalogPanel.activeSelf);
                    skillRevision++;
                    break;
                case HudActionKind.QuickPage:
                    SetPage(page == FirstPage ? lastPage : FirstPage);
                    break;
                case HudActionKind.SetFirst:
                    firstPages[classId] = page;
                    RefreshBindings();
                    break;
                case HudActionKind.PrevPage: SetPage(page - 1); break;
                case HudActionKind.NextPage: SetPage(page + 1); break;
                case HudActionKind.CatalogPrev: SetCatalogPage(catalogPage - 1); break;
                case HudActionKind.CatalogNext: SetCatalogPage(catalogPage + 1); break;
                case HudActionKind.Class: SelectClass(action.index); break;
                case HudActionKind.ResetCamera: cameraRig.ResetProfile(); break;
                case HudActionKind.RenderScale: ToggleRenderScale(); break;
            }
        }

        public void SetPage(int index)
        {
            int next = Mathf.Clamp(index, 0, PageCount - 1);
            if (page == next) return;
            if (page != FirstPage) lastPage = page;
            else if (next != FirstPage) lastPage = next;
            page = next;
            RefreshBindings();
        }

        public void SetCatalogPage(int index)
        {
            catalogPage = Mathf.Clamp(index, 0, Mathf.Max(0, (entries.Count - 1) / catalogRows.Length));
            RefreshBindings();
        }

        void Submit(CommandKind kind, int id = 0) => Commands.Submit(new PlayerCommand(kind, id: id));

        void Cast(int index, List<SkillEntry> source)
        {
            if (index < 0 || index >= source.Count) return;
            SkillEntry skill = source[index];
            if (!skill.passive && State.CanUseSkill(skill.id))
                Commands.Submit(new PlayerCommand(CommandKind.Skill, id: skill.id,
                    targetId: State.SelectedTargetId));
        }

        void RefreshBindings()
        {
            skillRevision++;
            pageLabel.text = $"{page + 1}/{PageCount}";
            catalogLabel.text = $"Каталог · {catalogPage + 1}/{Mathf.Max(1, (entries.Count + catalogRows.Length - 1) / catalogRows.Length)}";
            for (int i = 0; i < catalogRows.Length; i++)
            {
                int index = catalogPage * catalogRows.Length + i;
                catalogRows[i].transform.parent.gameObject.SetActive(index < entries.Count);
                int slot = index < entries.Count ? hotbar.IndexOf(entries[index]) : -1;
                catalogJumps[i].transform.parent.gameObject.SetActive(slot >= 0);
                if (index >= entries.Count) continue;
                if (slot >= 0) catalogJumps[i].text = $"Стр. {slot / slotIcons.Length + 1}";
                var entry = entries[index];
                string kind = entry.passive ? "Пассивное" : "Активное";
                catalogRows[i].text = $"{entry.name}  ·  {kind}  ·  {entry.condition}";
            }
        }

        public void ShowJoystick(Vector2? screenCenter, Vector2 displacement)
        {
            joystick.anchoredPosition = screenCenter.HasValue ?
                (screenCenter.Value - Layout.SafeRect.position) / Layout.Scale : new Vector2(210, 210);
            thumb.anchoredPosition = displacement;
        }

        public bool ToggleRenderScale()
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset pipeline) return false;
            if (!scaledPipeline)
            {
                scaledPipeline = pipeline;
                initialRenderScale = pipeline.renderScale;
            }
            pipeline.renderScale = Mathf.Approximately(pipeline.renderScale, .65f) ? 1f : .65f;
            return true;
        }

        void OnDisable() { if (scaledPipeline) scaledPipeline.renderScale = initialRenderScale; }

        public void ApplyDensity(float dpi)
        {
            // Expand the right cluster as a group so neighboring combat targets stay separate.
            float minimumPixels = dpi > 0 ? 48 * dpi / 160 : 0;
            float available = Layout.SafeRoot.rect.width * .46f / 566;
            float desired = minimumPixels / (96 * Layout.Scale);
            float multiplier = Mathf.Clamp(desired, 1, Mathf.Max(1, available));
            combatCluster.localScale = Vector3.one * multiplier;

            var panel = (RectTransform)catalogPanel.transform;
            float panelBottom = 408 * multiplier + 32;
            float panelRoom = Layout.SafeRoot.rect.height - 250 - panelBottom;
            float panelScale = Mathf.Clamp(panelRoom / 492, .56f, 1f);
            panel.localScale = Vector3.one * panelScale;
            panel.anchoredPosition = new Vector2(-328, panelBottom + 246 * panelScale);
        }

        void LateUpdate() => RefreshVisuals();

        public void RefreshVisuals()
        {
            if (entries == null) return;
            HudActor actor = State.Player;
            hpFill.fillAmount = actor.MaxHitPoints > 0 ? (float)actor.HitPoints / actor.MaxHitPoints : 0;
            string name = string.IsNullOrEmpty(actor.Name) ? SkillCatalog.ClassNames[classId - 1] : actor.Name;
            playerLabel.text = $"{name} · HP {actor.HitPoints}/{actor.MaxHitPoints}";
            autoIcon.sprite = State.AutoEnabled ? autoOn : autoOff;
            autoLabel.text = State.AutoEnabled ? "Стоп" : "Авто";
            for (int i = 0; i < slotIcons.Length; i++)
            {
                int index = page * slotIcons.Length + i;
                SkillEntry skill = index < hotbar.Count ? hotbar[index] : null;
                float cooldown = skill == null ? 0 : State.SkillCooldown(skill.id);
                slotIcons[i].sprite = skill?.icon ? skill.icon : disabledSkill;
                slotIcons[i].color = skill != null && !State.CanUseSkill(skill.id) ? new Color(.55f, .55f, .55f) : Color.white;
                slotCaptions[i].text = cooldown > 0 ? Mathf.CeilToInt(cooldown).ToString() :
                    skill != null && !skill.icon ? $"ID {skill.id}" : "";
            }
            bool hasTarget = State.TryGetTarget(out HudActor target);
            targetMarker.gameObject.SetActive(hasTarget);
            targetLabel.text = hasTarget ? $"{target.Name} · HP {target.HitPoints}/{target.MaxHitPoints}" : "";
            if (hasTarget)
            {
                Vector3 point = cameraRig.View.WorldToScreenPoint(target.MarkerPosition);
                bool visible = point.z > 0 && Layout.SafeRect.Contains(point);
                targetMarker.gameObject.SetActive(visible);
                targetMarker.anchoredPosition = ((Vector2)point - Layout.SafeRect.position) / Layout.Scale;
            }
            if (diagnosticsLabel)
                diagnosticsLabel.text = $"AL-05 · Диагностика · {Layout.ScreenWidth}×{Layout.ScreenHeight} · S {Layout.SafeRect} · DPI {Screen.dpi:0}\n" +
                    $"Yaw {cameraRig.Yaw:0.0}° · D {cameraRig.Distance:0.00} · H {cameraRig.HeightCoefficient:0.00} · {diagnostic?.LastCommand}";
        }
    }
}
