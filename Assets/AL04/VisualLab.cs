using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lunex.AL04
{
    public sealed class VisualLab : MonoBehaviour
    {
        public VisualActor actor;
        public VisualProfile[] profiles;
        public bool integration;
        public Lunex.AL05.DiagnosticPlayer player;
        public Lunex.AL05.CoastHud hud;
        readonly List<GameObject> effects = new();
        Vector2 scroll;
        int index, tab;
        bool preview;
        int observedCombat;
        float visualActionUntil;
        Transform movement;

        void Start()
        {
            movement = actor.transform.parent;
            if (movement) previousPosition = movement.position;
            Select(0);
        }

        void Select(int next)
        {
            index = next;
            scroll = Vector2.zero;
            preview = false;
            visualActionUntil = 0;
            VisualProfile profile = profiles[index];
            actor.Equip(profile);
            actor.PlayNamed("idle");
            effects.Clear();
            foreach (SkillView skill in profile.skills)
            {
                AddEffects(skill.castEffects);
                AddEffects(skill.hurtEffects);
            }
        }

        void AddEffects(GameObject[] entries)
        {
            foreach (GameObject entry in entries)
                if (entry && !effects.Contains(entry)) effects.Add(entry);
        }

        void LateUpdate()
        {
            if (!integration) return;
            int next = hud.SelectedClassId - 1;
            if (next != index) Select(next);
            Vector3 direction = movement.position - previousPosition;
            previousPosition = movement.position;
            direction.y = 0;
            ReplayAcceptedAction();
            if (Time.unscaledTime < visualActionUntil) return;
            if (direction.sqrMagnitude > .000001f)
            {
                actor.transform.rotation = Quaternion.LookRotation(direction);
                actor.PlayNamed("run");
            }
            else actor.PlayNamed("idle");
        }

        void ReplayAcceptedAction()
        {
            if (observedCombat == player.CombatCommands) return;
            observedCombat = player.CombatCommands;
            var command = player.LastCombatCommand;
            if (command.Kind == Lunex.AL05.CommandKind.Attack)
            {
                SkillView basic = actor.Profile.skills.FirstOrDefault(view => view.originalSkillId == actor.Profile.classId * 1000000 + 1);
                if (basic != null) Replay(basic);
                else PlayAction(actor.Profile.clips.FirstOrDefault(clip => clip.label == "attack001"));
                return;
            }
            if (command.Kind != Lunex.AL05.CommandKind.Skill) return;
            SkillView skill = actor.Profile.skills.FirstOrDefault(view => view.originalSkillId == command.Id);
            if (skill == null) return;
            Replay(skill);
        }

        void Replay(SkillView skill)
        {
            PlayAction(actor.Profile.clips.FirstOrDefault(clip => clip.clip == skill.clip));
            actor.PlayAudio(skill.castAudio);
            actor.PlayAudio(skill.voiceAudio);
            if (skill.castEffects.Length > 0) actor.PreviewCast(skill, skill.castEffects[0],
                player.Selected ? player.Selected.transform : null);
        }

        void PlayAction(ClipView clip)
        {
            if (clip == null) return;
            actor.Play(clip, true);
            visualActionUntil = Time.unscaledTime + clip.clip.length;
        }

        Vector3 previousPosition;

        void OnGUI()
        {
            if (!actor || !actor.Profile) return;
            float scale = Mathf.Max(.4f, Mathf.Min(Screen.width / 1280f, Screen.height / 650f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            Rect safe = Screen.safeArea;
            float x = safe.xMin / scale + 20;
            float y = (Screen.height - safe.yMax) / scale + 14;
            if (integration)
            {
                if (GUI.Button(new Rect(x + 470, y, 180, 36), "AL-04 Visual Lab"))
                    SceneManager.LoadScene("VisualLab");
                return;
            }
            GUILayout.BeginArea(new Rect(x, y, 405, safe.height / scale - 28), GUI.skin.box);
            GUILayout.Label("AL-04 · Visual Lab · " + actor.Profile.modelName);
            int next = GUILayout.Toolbar(index, new[] {"Mage", "Archer", "Warrior", "Assassin"});
            if (next != index) Select(next);
            tab = GUILayout.Toolbar(tab, new[] {"Clips", "Cast / Hurt", "Weapons", "Audio"});
            if (GUILayout.Button("AL-05 integration")) SceneManager.LoadScene("AL04Integration");
            scroll = GUILayout.BeginScrollView(scroll);
            if (tab == 0)
            {
                foreach (ClipView view in actor.Profile.clips)
                    if (GUILayout.Button(view.label + (view.source.EndsWith(".FBX", System.StringComparison.OrdinalIgnoreCase) ? " [FBX] · " : " [anim] · ") + view.clip.length.ToString("0.00") + " s"))
                    {
                        actor.Play(view, true);
                        if (view.label.StartsWith("die", System.StringComparison.OrdinalIgnoreCase))
                            actor.PreviewStateSound(actor.Profile.deathAudio, .5f);
                        else if (view.label.StartsWith("hit", System.StringComparison.OrdinalIgnoreCase))
                            actor.PreviewStateSound(actor.Profile.receivedHitAudio, 0);
                    }
            }
            else if (tab == 1)
            {
                foreach (SkillView skill in actor.Profile.skills)
                {
                    foreach (GameObject fx in skill.castEffects)
                        if (GUILayout.Button($"Cast {fx.name} / {skill.skillId}:{skill.actionId}")) actor.PreviewCast(skill, fx);
                    foreach (GameObject fx in skill.hurtEffects)
                        if (GUILayout.Button($"Hurt {fx.name} / {skill.skillId}:{skill.actionId}")) actor.Show(fx);
                }
            }
            else if (tab == 3)
            {
                if (actor.Profile.receivedHitAudio && GUILayout.Button("Received hit / " + actor.Profile.receivedHitAudio.name))
                    actor.PreviewStateSound(actor.Profile.receivedHitAudio, 0);
                if (actor.Profile.runtimeImpactAudio && GUILayout.Button("Code-selected impact / " + actor.Profile.runtimeImpactAudio.name))
                    actor.PreviewStateSound(actor.Profile.runtimeImpactAudio, 0);
                if (actor.Profile.deathAudio && GUILayout.Button("Death / " + actor.Profile.deathAudio.name))
                    actor.PreviewStateSound(actor.Profile.deathAudio, .5f);
                foreach (SkillView skill in actor.Profile.skills)
                {
                    PreviewAudio("Cast / swing", skill, skill.castAudio);
                    PreviewAudio("Impact", skill, skill.impactAudio);
                    PreviewAudio("Voice", skill, skill.voiceAudio);
                }
            }
            else
            {
                foreach (WeaponView weapon in actor.Profile.weapons) GUILayout.Label(weapon.socketPath);
                if (GUILayout.Button(preview ? "Front view" : "Rear view"))
                {
                    preview = !preview;
                    actor.transform.localRotation = Quaternion.Euler(0, preview ? 180 : 0, 0);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void PreviewAudio(string role, SkillView skill, AudioClip[] clips)
        {
            if (clips == null) return;
            foreach (AudioClip clip in clips)
                if (clip && GUILayout.Button($"{role} / {clip.name} / {skill.originalSkillId}"))
                    actor.PlayAudio(new[] { clip });
        }
    }
}
