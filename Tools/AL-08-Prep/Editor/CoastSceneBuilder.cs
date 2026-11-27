#if UNITY_EDITOR
// Prepared for Assets/AL08/Editor — not compiled from Tools/.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lunex.AL08.EditorImport
{
    public static class CoastSceneBuilder
    {
        public const string ScenePath = "Assets/AL08/Scenes/SaltyHarbor_Chapter1.unity";
        public const string RecoveryPath = @"C:\LunexMMORPG\docs\handoff\AL-03-COAST-RECOVERY.json";

        // Idempotent roots
        public const string HierarchyRootName = "AL08_Coast_Root";
        public const string NavRootName = "AL08_Navigation";
        public const string SpawnRootName = "AL08_Spawns_Chapter1";

        public static void EnsureFolders()
        {
            EnsureFolder("Assets/AL08");
            EnsureFolder("Assets/AL08/Original");
            EnsureFolder("Assets/AL08/Generated");
            EnsureFolder("Assets/AL08/Scenes");
            EnsureFolder("Assets/AL08/Editor");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        public static Scene CreateOrOpenEditableScene(bool dryRun)
        {
            EnsureFolders();
            if (dryRun)
            {
                Debug.Log("[AL08] Dry-run: would create/open " + ScenePath);
                return default;
            }
            Scene scene;
            if (File.Exists(ScenePath))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            return scene;
        }

        public static GameObject GetOrCreateRoot(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null) return existing;
            return new GameObject(name);
        }

        public static void ApplyRenderSettingsFromPackage()
        {
            // Values from AL-03-COAST-RENDER-SPEC / IMPORT-PACKAGE (not original missing skybox GUID).
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.31061321f, 0.2983348f, 0.6544118f, 1f);
            RenderSettings.fogStartDistance = 15f;
            RenderSettings.fogEndDistance = 141.7f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.2785467f, 0.44594932f, 0.6764706f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.37251297f, 0.47634226f, 0.7794118f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.13170415f, 0.19888732f, 0.30882353f, 1f);
            RenderSettings.subtractiveShadowColor = new Color(0.56228375f, 0.6190011f, 0.7647059f, 1f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.defaultReflectionResolution = 256;
            RenderSettings.reflectionBounces = 1;
            RenderSettings.reflectionIntensity = 1f;
            // Skybox intentionally NOT assigned to missing Darklord GUID — owner assigns URP sky.
        }

        public static Vector3 ParseVec3(string s)
        {
            // formats: {x: 1, y: 2, z: 3} or (1,2,3)
            if (string.IsNullOrEmpty(s)) return Vector3.zero;
            var m = Regex.Matches(s, @"-?\d+(\.\d+)?");
            if (m.Count >= 3)
            {
                float.TryParse(m[0].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var x);
                float.TryParse(m[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var y);
                float.TryParse(m[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var z);
                return new Vector3(x, y, z);
            }
            return Vector3.zero;
        }

        public static Quaternion ParseQuat(string s)
        {
            if (string.IsNullOrEmpty(s)) return Quaternion.identity;
            var m = Regex.Matches(s, @"-?\d+(\.\d+)?");
            if (m.Count >= 4)
            {
                float.TryParse(m[0].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var x);
                float.TryParse(m[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var y);
                float.TryParse(m[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var z);
                float.TryParse(m[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var w);
                return new Quaternion(x, y, z, w);
            }
            return Quaternion.identity;
        }

        public static void BuildHierarchyStubFromRecovery(bool dryRun)
        {
            // Full JSON parse of 467 objects should use package objects file / recovery.
            // Idempotent: clear children under AL08_Coast_Root only if marked AL08-generated.
            if (dryRun)
            {
                Debug.Log("[AL08] Dry-run: would rebuild hierarchy from AL-03-COAST-RECOVERY.json objects[]");
                return;
            }
            var root = GetOrCreateRoot(HierarchyRootName);
            // Marker component via name suffix; strip previous generated children.
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                var ch = root.transform.GetChild(i);
                if (ch.name.StartsWith("AL08obj_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }
            Debug.Log("[AL08] Hierarchy stub ready. Full object restore uses recovery JSON in execute path (owner).");
        }

        public static void PrepareNavigationStub(bool dryRun)
        {
            if (dryRun)
            {
                Debug.Log("[AL08] Dry-run: would prepare colliders/NavMeshSurface under " + NavRootName);
                return;
            }
            var nav = GetOrCreateRoot(NavRootName);
            // Owner bakes NavMesh after walksurface meshes imported; block.bin overlay optional.
            Debug.Log("[AL08] Nav stub created: " + nav.name);
        }
    }
}
#endif
