using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lunex.AL04.Editor
{
    public static class Cycle4
    {
        public const string Output = "Builds/AL-04-C4/";
        [Serializable] sealed class AudioMap { public AudioRow[] links; }
        [Serializable] sealed class AudioRow { public string skillId, role, asset; public int actionId; }
        [Serializable] sealed class TimingMap { public Timing[] actions; }
        [Serializable] sealed class Timing
        {
            public int actionId;
            public float delay, duration;
            public bool bind, target, reset;
            public string socket, effect;
        }

        public static void PrepareAndRun()
        {
            RecoverEffects.Apply();
            var audio = JsonUtility.FromJson<AudioMap>(File.ReadAllText(Output + "audio-input.json")).links
                .ToLookup(row => (row.skillId, row.actionId, row.role));
            var timing = JsonUtility.FromJson<TimingMap>(File.ReadAllText(Output + "timing.json")).actions
                .ToDictionary(row => row.actionId);
            var assets = AssetDatabase.FindAssets("t:VisualProfile", new[] { ImportVisuals.Root });
            var log = new List<string> { "hero,clip,source,original_path,curve_count,properties,role,target,evidence,resolution" };
            foreach (string id in assets)
            {
                var profile = AssetDatabase.LoadAssetAtPath<VisualProfile>(AssetDatabase.GUIDToAssetPath(id));
                foreach (ClipView clip in profile.clips) if (!clip.controllerClip) clip.controllerClip = clip.clip;
                profile.receivedHitAudio = StateAudio("hurt");
                profile.runtimeImpactAudio = StateAudio(profile.classId == 1 ? "behit_2" : profile.classId == 3 ? "behit" : "");
                profile.deathAudio = StateAudio(profile.classId == 1 ? "hit_girl" : "");
                foreach (WeaponView weapon in profile.weapons)
                {
                    Transform socket = profile.prefab.transform.Find(weapon.socketPath);
                    if (!socket) continue;
                    Transform mounted = socket.Cast<Transform>().FirstOrDefault(child =>
                        child.name.IndexOf("wuqi", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (mounted) weapon.mountedPath = AnimationUtility.CalculateTransformPath(mounted, profile.prefab.transform);
                }
                foreach (SkillView skill in profile.skills)
                {
                    AudioClip[] Load(string role) => audio[(skill.skillId, skill.actionId, role)]
                        .Select(row => AssetDatabase.LoadAssetAtPath<AudioClip>(row.asset)).Where(clip => clip).Distinct().ToArray();
                    skill.castAudio = Load("cast_or_weapon_swing");
                    skill.impactAudio = Load("hit_impact_sound");
                    skill.voiceAudio = Load("hero_voice");
                    if (!timing.TryGetValue(skill.actionId, out Timing data)) continue;
                    skill.bindCast = data.bind;
                    skill.castAtTarget = data.target;
                    skill.resetCastRotation = data.reset;
                    skill.castDelay = data.delay;
                    skill.castDuration = data.duration;
                    skill.attachment = data.socket;
                }
                AssessCurves(profile, log);
                EditorUtility.SetDirty(profile);
            }
            File.WriteAllLines(Output + "curve-audit.csv", log, new System.Text.UTF8Encoding(true));
            AssetDatabase.SaveAssets();
            foreach (string path in new[] { ImportVisuals.Lab, ImportVisuals.Integration })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
                if (!cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            VisualChecks.Run();
        }

        static AudioClip StateAudio(string name) => string.IsNullOrEmpty(name) ? null :
            AssetDatabase.LoadAssetAtPath<AudioClip>(ImportVisuals.Root + "Original/Audio/hit/" + name + ".mp3");

        static void AssessCurves(VisualProfile profile, List<string> log)
        {
            string prefabPath = AssetDatabase.GetAssetPath(profile.prefab);
            GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            var body = profile.bodySource.transform;
            bool changed = false;
            var evidence = new Dictionary<string, string>();
            try
            {
                foreach (ClipView view in profile.clips)
                {
                    var curves = AnimationUtility.GetCurveBindings(view.clip)
                        .Concat(AnimationUtility.GetObjectReferenceCurveBindings(view.clip))
                        .Where(binding => !string.IsNullOrEmpty(binding.path))
                        .GroupBy(binding => binding.path);
                    foreach (var group in curves)
                    {
                        string path = group.Key;
                        if (prefab.transform.Find(path) && !evidence.ContainsKey(path)) continue;
                        string leaf = path.Substring(path.LastIndexOf('/') + 1);
                        bool skeletal = path.StartsWith("DM_mount/", StringComparison.Ordinal) && leaf != "body1";
                        string role = skeletal ? "skeletal transform or rig helper" :
                            leaf == "body1" || leaf.Contains("wuqi") ? "weapon or variant mesh" : "unidentified helper";
                        Transform source = body.Find(path);
                        if (!source && skeletal) source = body.Find(path.Substring("DM_mount/".Length));
                        int slash = path.LastIndexOf('/');
                        Transform parent = slash < 0 ? prefab.transform : prefab.transform.Find(path.Substring(0, slash));
                        bool missing = !prefab.transform.Find(path);
                        if (missing && skeletal && parent && source &&
                            source.GetComponents<Component>().Length == 1 && group.All(binding => binding.type == typeof(Transform)))
                        {
                            var node = new GameObject(source.name).transform;
                            node.SetParent(parent, false);
                            node.localPosition = source.localPosition;
                            node.localRotation = source.localRotation;
                            node.localScale = source.localScale;
                            changed = true;
                            evidence[path] = "exact transform from same hero body FBX; original parent exists";
                            missing = false;
                        }
                        var matching = prefab.GetComponentsInChildren<Transform>(true).Where(node => node.name == leaf)
                            .Select(node => AnimationUtility.CalculateTransformPath(node, prefab.transform)).Take(8);
                        string target = missing ? string.Join(" | ", matching) : path;
                        string detail = evidence.TryGetValue(path, out string existing) ? existing :
                            source ? "exact FBX path exists but parent/component contract differs" :
                            "no exact FBX path; same-name candidates do not prove identical parent/rest transform";
                        log.Add(string.Join(",", new[] {profile.modelName,view.label,view.source,path,group.Count().ToString(),
                            string.Join(" | ", group.Select(binding => binding.type.Name + "." + binding.propertyName)), role,target,detail,missing ? "unresolved; curves retained" : "restored from original"}.Select(Quote)));
                    }
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }

        static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
