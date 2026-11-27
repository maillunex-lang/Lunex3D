using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lunex.AL04.Editor
{
    public static class ImportVisuals
    {
        public const string Root = "Assets/AL04/";
        public const string Output = "Builds/AL-04/";
        public const string Lab = Root + "VisualLab.unity";
        public const string Integration = Root + "AL04Integration.unity";

        [Serializable] sealed class Data { public Hero[] heroes; public Row[] visual; }
        [Serializable] sealed class Hero
        {
            public int classId;
            public string name, body, prefab;
            public string[] weapons, weaponModels, anims, fbxs;
        }
        [Serializable] sealed class Row
        {
            public int classId, originalSkillId, actionId;
            public string canonicalId, animation, kind, path, attachment, audioKey;
        }

        public static void Prepare()
        {
            var data = JsonUtility.FromJson<Data>(File.ReadAllText(Output + "input.json"));
            Directory.CreateDirectory(Root + "Generated");
            AssetDatabase.Refresh();
            var effects = data.visual.Where(row => IsEffect(row.kind) && !string.IsNullOrEmpty(row.path))
                .Select(row => row.path).Distinct().ToDictionary(path => path, path => CleanEffect(path));
            ConvertMaterials(effects.Values.Where(value => value));
            var profiles = data.heroes.Select(hero => CreateProfile(hero, data.visual, effects)).ToArray();
            AssetDatabase.SaveAssets();
            MakeScenes(profiles);
        }

        static bool IsEffect(string kind) => kind == "vfx_prefab" || kind == "hurt_or_projectile_fx";

        static GameObject CleanEffect(string source)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if (!prefab) return null;
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                instance.name = prefab.name;
                Strip(instance);
                string guid = AssetDatabase.AssetPathToGUID(source);
                return PrefabUtility.SaveAsPrefabAsset(instance, Root + "Generated/Fx_" + prefab.name + "_" + guid.Substring(0, 8) + ".prefab");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        static void Strip(GameObject root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
        }

        static void ConvertMaterials(IEnumerable<GameObject> effects)
        {
            var particleMaterials = effects.SelectMany(fx => fx.GetComponentsInChildren<Renderer>(true))
                .SelectMany(renderer => renderer.sharedMaterials).Where(material => material).ToHashSet();
            string[] lines = File.ReadAllLines(Output + "dependencies.csv");
            var shaderFiles = new Dictionary<string, string>();
            foreach (string line in lines)
            {
                Match match = Regex.Match(line, @",([0-9a-f]{32}),excluded (.*\.shader)$");
                if (match.Success) shaderFiles[match.Groups[1].Value] = match.Groups[2].Value;
            }

            var audit = new List<string> { "asset,shader_before,shader_after,blend,texture,spec" };
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Root + "Original" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material || !path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)) continue;
                string yaml = File.ReadAllText(path);
                var shaderGuid = Regex.Match(yaml, @"m_Shader:[^\r\n]*guid: ([a-f0-9]+)").Groups[1].Value;
                string legacy = shaderFiles.TryGetValue(shaderGuid, out string shaderFile) ? shaderFile : shaderGuid;
                bool fx = particleMaterials.Contains(material) || path.IndexOf("/Effect/", StringComparison.OrdinalIgnoreCase) >= 0;
                string sourceRoot = Environment.GetEnvironmentVariable("LUNEX_DARKLORD_ASSETS");
                string shaderPath = shaderFile != null && !string.IsNullOrWhiteSpace(sourceRoot) ? Path.Combine(sourceRoot, shaderFile) : "";
                string shaderText = File.Exists(shaderPath) ? File.ReadAllText(shaderPath) : "";
                bool additive = Regex.IsMatch(shaderText, @"(?im)^\s*Blend\s+(SrcAlpha|One)\s+One\b") || legacy.IndexOf("additive", StringComparison.OrdinalIgnoreCase) >= 0;
                bool alpha = fx || yaml.Contains("ENABLE_CUTOUT") || Regex.IsMatch(shaderText, @"(?im)^\s*Blend\s+SrcAlpha\s+OneMinusSrcAlpha");
                string textureGuid = Regex.Match(yaml, @"- _(?:MainTex|BaseMap):\s+m_Texture:[^\r\n]*guid: ([a-f0-9]+)").Groups[1].Value;
                string specGuid = Regex.Match(yaml, @"- _SpecTex:\s+m_Texture:[^\r\n]*guid: ([a-f0-9]+)").Groups[1].Value;
                Texture texture = string.IsNullOrEmpty(textureGuid) ? null : AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(textureGuid));
                bool hadTexture = texture;
                // Keep the already adapted material on reruns.
                if (material.shader && material.shader.name.StartsWith("Universal Render Pipeline/")) continue;
                Shader shader = Shader.Find(fx ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("URP shader unavailable");
                material.shader = shader;
                material.shaderKeywords = Array.Empty<string>();
                if (texture) material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                if (fx)
                {
                    material.SetFloat("_Surface", 1);
                    material.SetFloat("_Blend", additive ? 2 : 0);
                    material.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                    material.SetFloat("_ZWrite", 0);
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = (int)RenderQueue.Transparent;
                }
                else
                {
                    material.SetFloat("_Metallic", 0);
                    material.SetFloat("_Smoothness", .3f);
                    if (alpha)
                    {
                        material.SetFloat("_AlphaClip", 1);
                        material.EnableKeyword("_ALPHATEST_ON");
                        material.SetOverrideTag("RenderType", "TransparentCutout");
                        material.renderQueue = (int)RenderQueue.AlphaTest;
                    }
                }
                EditorUtility.SetDirty(material);
                audit.Add($"{path},{legacy},{shader.name},{(fx ? additive ? "additive" : "transparent" : alpha ? "cutout" : "opaque")},{(hadTexture ? textureGuid : "none")},{specGuid}");
            }
            if (audit.Count > 1) File.WriteAllLines(Output + "materials.csv", audit);
            AssetDatabase.SaveAssets();
        }

        static VisualProfile CreateProfile(Hero hero, Row[] rows, Dictionary<string, GameObject> effects)
        {
            string prefix = Root + "Generated/" + hero.name;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(hero.prefab);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(hero.body);
            if (!source || !model) throw new InvalidOperationException($"Missing hero source {hero.name}");
            var instance = Object.Instantiate(source);
            try
            {
                instance.name = hero.name;
                Strip(instance);
                foreach (Animation legacy in instance.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(legacy);
                foreach (Animator old in instance.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(old);
                var meshes = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (!meshes.Any(mesh => mesh.sharedMesh && mesh.bones.Length > 0))
                    throw new InvalidOperationException("Original rig or mesh unavailable: " + hero.name);

                var sockets = instance.GetComponentsInChildren<Transform>(true);
                Transform right = sockets.Single(node => node.name == "DM_R_Hand");
                Transform left = sockets.FirstOrDefault(node => node.name == "DM_L_Hand");
                var weapons = new List<WeaponView>();
                foreach (string path in hero.weapons)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab) continue;
                    bool dual = hero.classId == 4;
                    bool isLeft = dual && prefab.name.Contains("_01_b");
                    Transform socket = isLeft ? left : right;
                    if (!socket) throw new InvalidOperationException("Weapon hand absent " + prefab.name);
                    GameObject weapon = Object.Instantiate(prefab);
                    Strip(weapon);
                    Transform mounted = weapon.transform;
                    if (dual)
                    {
                        string key = isLeft ? "DM_L_wuqi01" : "DM_R_wuqi01";
                        mounted = weapon.GetComponentsInChildren<Transform>(true).FirstOrDefault(node => node.name == key);
                        if (!mounted)
                        {
                            Object.DestroyImmediate(weapon);
                            Debug.LogError($"AL-04 {hero.name} missing node {key} in {path}");
                            continue;
                        }
                    }
                    mounted.SetParent(socket, false);
                    mounted.localPosition = Vector3.zero;
                    mounted.localRotation = Quaternion.identity;
                    mounted.localScale = Vector3.one;
                    if (mounted != weapon.transform) Object.DestroyImmediate(weapon);
                    weapons.Add(new WeaponView { prefab = prefab, socketPath = AnimationUtility.CalculateTransformPath(socket, instance.transform), source = path });
                }

                var clips = ConvertClips(hero, prefix);
                var controller = AnimatorController.CreateAnimatorControllerAtPath(prefix + ".controller");
                var stateMachine = controller.layers[0].stateMachine;
                foreach (ClipView view in clips)
                {
                    var state = stateMachine.AddState(view.state);
                    state.motion = view.clip;
                    if (string.Equals(view.label, "idle", StringComparison.OrdinalIgnoreCase))
                        stateMachine.defaultState = state;
                }
                var animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Avatar avatar = AvatarBuilder.BuildGenericAvatar(instance, "");
                if (avatar && avatar.isValid)
                {
                    avatar.name = hero.name + " Generic";
                    AssetDatabase.CreateAsset(avatar, prefix + "Avatar.asset");
                    animator.avatar = avatar;
                }

                var profile = ScriptableObject.CreateInstance<VisualProfile>();
                profile.classId = hero.classId;
                profile.modelName = hero.name;
                profile.bodySource = model;
                profile.animator = controller;
                profile.rightHand = AnimationUtility.CalculateTransformPath(right, instance.transform);
                profile.leftHand = left ? AnimationUtility.CalculateTransformPath(left, instance.transform) : "";
                profile.weapons = weapons.ToArray();
                profile.clips = clips;
                profile.prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefix + ".prefab");
                profile.skills = rows.Where(row => row.classId == hero.classId && !string.IsNullOrEmpty(row.canonicalId))
                    .GroupBy(row => (row.canonicalId, row.originalSkillId, row.actionId))
                    .Select(group => new SkillView
                    {
                        skillId = group.Key.canonicalId, originalSkillId = group.Key.originalSkillId, actionId = group.Key.actionId,
                        clip = clips.FirstOrDefault(view => group.Any(row => row.animation == view.label))?.clip,
                        attachment = group.Select(row => row.attachment).FirstOrDefault(value => !string.IsNullOrEmpty(value)) ?? "",
                        audioKey = group.Select(row => row.audioKey).FirstOrDefault(value => !string.IsNullOrEmpty(value)) ?? "",
                        castEffects = Effects(group, "vfx_prefab", effects),
                        hurtEffects = Effects(group, "hurt_or_projectile_fx", effects),
                        audio = Array.Empty<AudioClip>()
                    }).ToArray();
                AssetDatabase.CreateAsset(profile, prefix + "Profile.asset");
                Debug.Log($"AL-04 {hero.name}: clips={clips.Length}, weapons={weapons.Count}, skills={profile.skills.Length}, cast={profile.skills.SelectMany(x=>x.castEffects).Distinct().Count()}, hurt={profile.skills.SelectMany(x=>x.hurtEffects).Distinct().Count()}, generic={avatar && avatar.isValid}");
                return profile;
            }
            finally { Object.DestroyImmediate(instance); }
        }

        static GameObject[] Effects(IEnumerable<Row> rows, string kind, Dictionary<string, GameObject> effects) =>
            rows.Where(row => row.kind == kind && effects.ContainsKey(row.path))
                .Select(row => effects[row.path]).Where(prefab => prefab).Distinct().ToArray();

        static ClipView[] ConvertClips(Hero hero, string prefix)
        {
            var clips = new List<ClipView>();
            var events = new List<string> { "source,clip,events,duration,loop" };
            foreach (string path in hero.anims.Concat(hero.fbxs))
            {
                foreach (AnimationClip source in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)))
                {
                    string baseName = Path.GetFileNameWithoutExtension(path);
                    string key = baseName.Contains("@") ? baseName.Substring(baseName.LastIndexOf('@') + 1) :
                        baseName.StartsWith(hero.name + "_", StringComparison.OrdinalIgnoreCase) ? baseName.Substring(hero.name.Length + 1) : baseName;
                    var clip = Object.Instantiate(source);
                    string state = "clip_" + clips.Count;
                    clip.name = key;
                    clip.legacy = false;
                    var settings = AnimationUtility.GetAnimationClipSettings(source);
                    if (source.wrapMode == WrapMode.Loop) settings.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    var originalEvents = AnimationUtility.GetAnimationEvents(source);
                    AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
                    AssetDatabase.CreateAsset(clip, prefix + "_" + state + ".anim");
                    clips.Add(new ClipView { clip = clip, label = key, state = state, source = path });
                    events.Add(FormattableString.Invariant($"{path},{source.name},{originalEvents.Length},{source.length},{settings.loopTime}"));
                }
            }
            File.WriteAllLines(Output + hero.name + "-clips.csv", events);
            return clips.ToArray();
        }

        static void MakeScenes(VisualProfile[] profiles)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = new GameObject("Hero staging");
            var actor = rig.AddComponent<VisualActor>();
            var panel = new GameObject("Visual inspection").AddComponent<VisualLab>();
            panel.actor = actor;
            panel.profiles = profiles;
            Camera camera = new GameObject("Inspection camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 1.3f, -4.5f);
            camera.transform.LookAt(new Vector3(-.8f, 1.15f, 0));
            camera.fieldOfView = 38;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.16f, .22f, .29f);
            Light key = new GameObject("Key light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.6f;
            key.transform.rotation = Quaternion.Euler(37, 165, 0);
            Light fill = new GameObject("Fill light").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = .6f;
            fill.transform.rotation = Quaternion.Euler(28, -27, 0);
            EditorSceneManager.SaveScene(scene, Lab);

            scene = EditorSceneManager.OpenScene("Assets/AL05/CoastalDiagnostics.unity");
            var hud = Object.FindFirstObjectByType<Lunex.AL05.CoastHud>();
            var player = hud.diagnostic;
            var proxy = player.transform.Find("Hero proxy");
            if (proxy) proxy.GetComponent<Renderer>().enabled = false;
            var visuals = new GameObject("AL-04 visuals");
            visuals.transform.SetParent(player.transform, false);
            panel = new GameObject("AL-04 integration").AddComponent<VisualLab>();
            panel.actor = visuals.AddComponent<VisualActor>();
            panel.integration = true;
            panel.hud = hud;
            panel.player = player;
            panel.profiles = profiles;
            EditorSceneManager.SaveScene(scene, Integration, true);
        }
    }
}
