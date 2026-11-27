using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Lunex.AL04.Editor
{
    [InitializeOnLoad]
    public static class VisualChecks
    {
        const string Key = "Lunex.AL04.qa";
        const string Out = Cycle4.Output;

        static VisualChecks() => EditorApplication.playModeStateChanged += StateChanged;

        public static void Run()
        {
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Mobile"), true);
            EditorSceneManager.OpenScene(ImportVisuals.Lab);
            SessionState.SetString(Key, "play");
            EditorApplication.isPlaying = true;
        }

        static void StateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(Key, "") == "play")
                EditorApplication.update += Tick;
            if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetString(Key, "") == "build")
            {
                SessionState.EraseString(Key);
                EditorApplication.delayCall += Finish;
            }
        }

        static void Tick()
        {
            if (Time.frameCount < 4) return;
            EditorApplication.update -= Tick;
            try
            {
                CheckPlayMode(Out);
                EditorSceneManager.LoadSceneInPlayMode(ImportVisuals.Integration,
                    new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                integrationFrame = Time.frameCount + 3;
                EditorApplication.update += CheckIntegration;
            }
            catch (Exception error) { Debug.LogException(error); ExitPlay(); }
        }

        static int integrationFrame;
        static void CheckIntegration()
        {
            if (Time.frameCount < integrationFrame) return;
            EditorApplication.update -= CheckIntegration;
            try
            {
                var rows = new List<string>();
                var lab = Object.FindFirstObjectByType<VisualLab>();
                var input = Object.FindFirstObjectByType<Lunex.AL05.CoastInput>();
                var camera = Object.FindFirstObjectByType<Lunex.AL05.CoastCamera>();
                Row(rows, "INTEGRATION", "", "AL-05 baseline components", lab && lab.integration && lab.hud && input && camera &&
                    Mathf.Approximately(camera.View.fieldOfView, 40), "integration scene started in Play Mode; camera FOV 40");
                if (lab && lab.hud)
                {
                    lab.hud.SelectClass(4);
                    typeof(VisualLab).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(lab, null);
                    Row(rows, "INTEGRATION", "CK_W_01", "HUD class selection", lab.actor.Profile.classId == 4 &&
                        lab.actor.Animator && lab.hud.SelectedClassId == 4, "existing AL-05 HUD switched model");
                    lab.player.Submit(new Lunex.AL05.PlayerCommand(Lunex.AL05.CommandKind.Attack));
                    typeof(VisualLab).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(lab, null);
                    Row(rows, "AUDIO-INTEGRATION", "CK_W_01", "Basic attack", lab.actor.GetComponent<AudioSource>(),
                        "accepted AL-05 command triggered diagnostic presentation audio");
                }
                File.AppendAllLines(Out + "qa.csv", rows);
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { ExitPlay(); }
        }

        static void ExitPlay()
        {
            SessionState.SetString(Key, "build");
            EditorApplication.isPlaying = false;
        }

        static void ApplyShaderPorts()
        {
            var keys = new Dictionary<string, string>
            {
                ["LD_add_uv.shader"] = "UvAdd", ["LD_uv_blend.shader"] = "UvBlend",
                ["LD_uv_blend_depth.shader"] = "UvBlendDepth", ["LD Add Mask.shader"] = "AddMask"
            };
            var output = new List<string> { "material,original,new_shader,result" };
            foreach (string line in File.ReadLines(Out + "materials.csv").Skip(1))
            {
                string[] parts = line.Split(',');
                if (parts.Length < 2 || !keys.TryGetValue(Path.GetFileName(parts[1]), out string key)) continue;
                Shader shader = Shader.Find("Lunex/AL04/" + key);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(parts[0]);
                if (material && shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader))
                {
                    material.shader = shader;
                    material.shaderKeywords = Array.Empty<string>();
                    material.renderQueue = -1;
                    EditorUtility.SetDirty(material);
                    output.Add($"{parts[0]},{parts[1]},{shader.name},ported");
                }
                else output.Add($"{parts[0]},{parts[1]},,unavailable");
            }
            File.WriteAllLines(Out + "shader-ports.csv", output);
            AssetDatabase.SaveAssets();
        }

        static void Finish()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void CheckPlayMode(string output)
        {
            var rows = new List<string> { "test,class,asset,result,evidence" };
            VisualLab lab = Object.FindFirstObjectByType<VisualLab>();
            Camera camera = Object.FindFirstObjectByType<Camera>();
            foreach (VisualProfile profile in lab.profiles)
            {
                string name = profile.modelName;
                var instance = Object.Instantiate(profile.prefab, new Vector3(0, 0, 0), Quaternion.identity);
                if (lab.actor) lab.actor.gameObject.SetActive(false);
                Animator animator = instance.GetComponent<Animator>();
                var meshes = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                bool materials = renderers.All(renderer => renderer.sharedMaterials.All(ValidMaterial));
                bool rig = animator && animator.avatar && animator.avatar.isValid && !animator.avatar.isHuman &&
                    meshes.Any(renderer => renderer.sharedMesh && renderer.bones.All(bone => bone));
                Row(rows, "RIG", name, profile.prefab.name, rig, $"skinned meshes={meshes.Length}; Generic={rig}; URP materials={materials}");
                Row(rows, "MATERIALS", name, profile.prefab.name, materials, "hero and weapon shader references");
                Transform[] mounted = profile.weapons.Select(weapon => instance.transform.Find(weapon.socketPath))
                    .Where(socket => socket).Select(socket => socket.childCount == 1 ? socket.GetChild(0) : 
                        Enumerable.Range(0, socket.childCount).Select(socket.GetChild).FirstOrDefault(child =>
                            child.name.Contains("wuqi", StringComparison.OrdinalIgnoreCase))).ToArray();
                bool sockets = mounted.Length == (profile.classId == 4 ? 2 : 1) && mounted.All(ValidAttachment);
                Row(rows, "WEAPONS", name, profile.prefab.name, sockets, $"attachments={mounted.Length}; local position zero; rotation identity; scale one");
                var idle = profile.clips.FirstOrDefault(clip => clip.label.Equals("idle", StringComparison.OrdinalIgnoreCase));
                if (idle != null)
                {
                    animator.Play(idle.state, 0, .25f);
                    animator.Update(0);
                }
                var run = profile.clips.FirstOrDefault(clip => clip.label == "run");
                bool transition = false;
                if (idle != null && run != null)
                {
                    animator.CrossFadeInFixedTime(run.state, .12f, 0);
                    animator.Update(.05f);
                    bool blending = animator.IsInTransition(0);
                    animator.Update(.15f);
                    transition = blending && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash(run.state);
                }
                Row(rows, "TRANSITION", name, "idle -> run", transition, "0.12s Animator blend");
                AudioClip[] audio = profile.skills.SelectMany(skill => skill.castAudio.Concat(skill.impactAudio)
                    .Concat(skill.voiceAudio)).Concat(new[] { profile.receivedHitAudio, profile.runtimeImpactAudio, profile.deathAudio })
                    .Where(clip => clip).Distinct().ToArray();
                var probe = instance.AddComponent<VisualActor>();
                bool audioOk = audio.Length > 0 && audio.All(clip =>
                    clip && clip.length > 0 && clip.channels > 0 && clip.frequency > 0) && probe.PlayAudio(audio) == audio.Length;
                if (probe.TryGetComponent(out AudioSource source)) source.Stop();
                Row(rows, "AUDIO", name, "cast / impact / voice", audioOk,
                    $"clips={audio.Length}; AudioSource.PlayOneShot submitted; physical listening pending");
                var cast = profile.skills.FirstOrDefault(skill => skill.castDelay <= .0001f && skill.castEffects.Length > 0 && !skill.castAtTarget);
                if (cast != null)
                {
                    probe.PreviewCast(cast, cast.castEffects[0]);
                    var field = typeof(VisualActor).GetField("effect", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    var fx = field.GetValue(probe) as GameObject;
                    bool attachment = fx && (cast.bindCast ? fx.transform.parent == probe.transform ||
                        fx.transform.IsChildOf(probe.transform) : fx.transform.parent == null);
                    Row(rows, "ATTACHMENT", name, cast.skillId, attachment,
                        $"cast bind={cast.bindCast}; socket={cast.attachment}; duration={cast.castDuration}");
                    if (fx) { fx.SetActive(false); Object.Destroy(fx); }
                }
                animator.enabled = false;
                if (idle != null) idle.clip.SampleAnimation(instance, idle.clip.length * .25f);
                try { Capture(camera, name, instance, output); Row(rows, "PNG", name, name, true, output + name + ".png"); }
                catch (Exception error) { Row(rows, "PNG", name, name, false, error.Message); }
                foreach (ClipView view in profile.clips)
                {
                    int curves = AnimationUtility.GetCurveBindings(view.clip).Length;
                    string[] missing = AnimationUtility.GetCurveBindings(view.clip)
                        .Where(binding => !string.IsNullOrEmpty(binding.path) && !instance.transform.Find(binding.path))
                        .Select(binding => binding.path).ToArray();
                    int resolved = curves - missing.Length;
                    bool sampled = true;
                    string issue = "";
                    foreach (float phase in new[] { 0f, .25f, .5f, .75f, .99f })
                    {
                        try
                        {
                            view.clip.SampleAnimation(instance, view.clip.length * phase);
                            sampled &= mounted.All(ValidAttachment) && meshes.All(mesh => mesh.bounds.size.sqrMagnitude > 0);
                        }
                        catch (Exception error) { sampled = false; issue = error.Message; }
                    }
                    bool valid = curves > 0 && resolved == curves && sampled && view.clip.length > 0 && sockets;
                    Row(rows, "CLIP", name, view.label, valid,
                        FormattableString.Invariant($"{view.source}; bindings {resolved}/{curves}; {view.clip.length:F3}s; loop={view.clip.isLooping}; weapons sampled at five points; unbound={string.Join(" | ", missing.Distinct())}; {issue}"));
                }
                foreach (GameObject effect in profile.skills.SelectMany(skill => skill.castEffects.Concat(skill.hurtEffects)).Distinct())
                {
                    var fx = Object.Instantiate(effect);
                    var particles = fx.GetComponentsInChildren<ParticleSystem>(true);
                    var effectRenderers = fx.GetComponentsInChildren<Renderer>(true);
                    string[] renderErrors = effectRenderers.Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy)
                        .SelectMany(RenderIssues).Distinct().ToArray();
                    bool shaders = renderErrors.Length == 0;
                    int count = 0;
                    foreach (ParticleSystem system in particles)
                    {
                        var main = system.main;
                        foreach (float time in new[] {.1f, .33f, .66f, 1f})
                        {
                            system.Simulate(main.startDelay.constantMax + Mathf.Max(.1f, main.duration * time), false, true);
                            count = Mathf.Max(count, system.particleCount);
                        }
                    }
                    bool valid = shaders && effectRenderers.Length > 0 && (particles.Length == 0 || count > 0);
                    Row(rows, "VFX", name, effect.name, valid, $"systems={particles.Length}; renderers={effectRenderers.Length}; peak sampled={count}; shaders={shaders}; {string.Join(" | ", renderErrors)}");
                    fx.SetActive(false);
                    Object.Destroy(fx);
                }
                foreach (SkillView skill in profile.skills)
                    if (!skill.clip) Row(rows, "SKILL-BINDING", name, skill.skillId + ":" + skill.actionId, false, "No exact animation key matched");
                instance.SetActive(false);
                Object.Destroy(instance);
            }
            File.WriteAllLines(output + "qa.csv", rows);
            Debug.Log($"AL-04 Play Mode rows={rows.Count - 1}");
        }

        static IEnumerable<string> RenderIssues(Renderer renderer)
        {
            Material[] materials = renderer.sharedMaterials;
            if (renderer is ParticleSystemRenderer particleRenderer)
            {
                if (particleRenderer.renderMode == ParticleSystemRenderMode.None) yield break;
                if (materials.Length == 0 || !ValidMaterial(materials[0])) yield return renderer.name + " primary material";
                if (renderer.TryGetComponent(out ParticleSystem particles) && particles.trails.enabled &&
                    (materials.Length < 2 || !ValidMaterial(materials[1]))) yield return renderer.name + " trail material";
                if (particleRenderer.renderMode == ParticleSystemRenderMode.Mesh && !particleRenderer.mesh)
                    yield return renderer.name + " missing particle mesh";
                yield break;
            }
            if (materials.Length == 0 || !materials.All(ValidMaterial)) yield return renderer.name + " material";
            if (renderer.TryGetComponent(out MeshFilter filter) && !filter.sharedMesh) yield return renderer.name + " missing mesh";
        }

        static bool ValidMaterial(Material material) => material && material.shader && material.shader.isSupported &&
            (material.shader.name.StartsWith("Universal Render Pipeline/") || material.shader.name.StartsWith("Lunex/AL04/"));

        static bool ValidAttachment(Transform transform) => transform && transform.localPosition.sqrMagnitude < .000001f &&
            Quaternion.Angle(transform.localRotation, Quaternion.identity) < .1f &&
            (transform.localScale - Vector3.one).sqrMagnitude < .000001f &&
            transform.GetComponentsInChildren<Renderer>(true).Length != 0;

        static void Capture(Camera camera, string name, GameObject instance, string output)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) throw new InvalidOperationException("No graphics device.");
            var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds bounds = skins[0].bounds;
            for (int i = 1; i < skins.Length; i++) bounds.Encapsulate(skins[i].bounds);
            var focus = bounds.center;
            float distance = Mathf.Max(2, bounds.size.y * 2.15f);
            camera.transform.position = focus + new Vector3(0, bounds.size.y * .12f, distance);
            camera.transform.LookAt(focus);
            camera.fieldOfView = 32;
            var target = new RenderTexture(1280, 720, 24);
            var saved = RenderTexture.active;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);
                image.Apply();
                File.WriteAllBytes(output + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = saved;
                Object.Destroy(target);
                Object.Destroy(image);
            }
        }

        static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
        static void Row(List<string> list, string test, string hero, string asset, bool pass, string evidence) =>
            list.Add(string.Join(",", Quote(test), Quote(hero), Quote(asset), pass ? "PASS" : "FAIL", Quote(evidence)));

        public static void Build()
        {
            var android = NamedBuildTarget.Android;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
                PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP ||
                PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new BuildFailedException("Expected Android ARM64/IL2CPP");
            string previous = PlayerSettings.GetApplicationIdentifier(android);
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, "com.lunex.ashes.al04");
                EditorUserBuildSettings.buildAppBundle = false;
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ImportVisuals.Lab, ImportVisuals.Integration },
                    target = BuildTarget.Android,
                    locationPathName = Out + "Lunex-AL-04-C4.apk",
                    options = BuildOptions.Development
                });
                if (result.summary.result != BuildResult.Succeeded) throw new BuildFailedException(result.summary.result.ToString());
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android, previous);
                EditorUserBuildSettings.buildAppBundle = bundle;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
