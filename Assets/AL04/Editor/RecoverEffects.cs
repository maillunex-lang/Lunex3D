using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Lunex.AL04.Editor
{
    public static class RecoverEffects
    {
        const string Source = "Assets/AL04/Original/AssetsRaw/Effect/Models/41_archerfemale_feng.3DS";
        const string ExpectedGuid = "8ddd656dbae6eb74cb81bfad449387e5";

        public static void Apply()
        {
            var log = new List<string> { "effect,node,result,evidence" };
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(Source).OfType<Mesh>()
                .SingleOrDefault(candidate => candidate.name == "archerfema");
            if (AssetDatabase.AssetPathToGUID(Source) != ExpectedGuid) mesh = null;

            Rewrite("Fx_FS_W_skill002_b0b88f65", root => RestoreMesh(root, "Effect_luoxuan", mesh, log));
            Rewrite("Fx_ZS_M_skill002_2a0171e3", root => RestoreMesh(root, "luoxuan", mesh, log));
            Rewrite("Fx_FS_W_zhuangsheng_attack003_d9db244f", root =>
            {
                bool restoredGlow = RestorePrimary(root, "Effect_glow (1)", "10db0cd377a7e0d419aab15612be9e29", log);
                bool restoredWenli = RestorePrimary(root, "Effect_wenli (1)", "b037844e7d919b247b1a8fa1837f7cf4", log);
                return restoredGlow || restoredWenli;
            });
            File.WriteAllLines(Cycle4.Output + "vfx-recovery.csv", log);
        }

        static ParticleSystemRenderer Find(GameObject root, string name) =>
            root.GetComponentsInChildren<ParticleSystemRenderer>(true).Single(renderer => renderer.name == name);

        static bool RestoreMesh(GameObject root, string name, Mesh mesh, List<string> report)
        {
            var renderer = Find(root, name);
            if (!mesh)
            {
                report.Add($"{root.name},{name},unresolved,exact 3DS mesh not recognized by Unity");
                return false;
            }
            bool changed = renderer.mesh != mesh;
            if (changed) renderer.mesh = mesh;
            report.Add($"{root.name},{name},restored,{ExpectedGuid} archerfema vertices={mesh.vertexCount}");
            return changed;
        }

        static bool RestorePrimary(GameObject root, string name, string guid, List<string> report)
        {
            var renderer = Find(root,name);
            var materials = renderer.sharedMaterials;
            var original = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!original || renderer.GetComponent<ParticleSystem>().trails.enabled || materials.Length != 2 ||
                materials[1] != original || (materials[0] && materials[0] != original))
            {
                report.Add($"{root.name},{name},unresolved,authored slots no longer match evidence");
                return false;
            }
            bool changed = !materials[0];
            if (changed)
            {
                materials[0] = original;
                renderer.sharedMaterials = materials;
            }
            report.Add($"{root.name},{name},restored,{guid} present in authored slot 2 with trails disabled; same primary in FS_W_attack003");
            return changed;
        }

        static void Rewrite(string name, Func<GameObject,bool> edit)
        {
            string path = ImportVisuals.Root + "Generated/" + name + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try { if (edit(root)) PrefabUtility.SaveAsPrefabAsset(root,path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
