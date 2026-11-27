#if UNITY_EDITOR
// Prepared for Assets/AL08/Editor — not compiled from Tools/.
using UnityEditor;
using UnityEngine;

namespace Lunex.AL08.EditorImport
{
    public class CoastImportWindow : EditorWindow
    {
        bool dryRun = true;
        string manifestPath = CoastImportRunner.DefaultManifest;
        Vector2 scroll;
        ImportReport last;

        [MenuItem("Lunex/AL08/Coast Import Window")]
        public static void Open()
        {
            GetWindow<CoastImportWindow>("AL08 Coast Import");
        }

        [MenuItem("Lunex/AL08/Coast Import Dry-Run (default)")]
        public static void MenuDryRun()
        {
            var report = CoastImportRunner.Run(dryRun: true);
            Debug.Log("[AL08] Dry-run copied(would)=" + report.copied + " skipped=" + report.skipped +
                      " conflicts=" + report.conflicts + " shaMismatch=" + report.shaMismatch);
        }

        void OnGUI()
        {
            GUILayout.Label("AL-08 Salty Harbor Import", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Default is DRY-RUN. Does not overwrite foreign files. Skips Darklord gameplay scripts. Missing sky/reflection GUIDs are never fabricated as originals.",
                MessageType.Info);
            dryRun = EditorGUILayout.ToggleLeft("Dry-run (default)", dryRun);
            manifestPath = EditorGUILayout.TextField("Manifest", manifestPath);

            if (GUILayout.Button("Validate Manifest + SHA-256 + GUID conflicts"))
            {
                last = CoastImportRunner.Run(dryRun: true, manifestPath: manifestPath);
            }
            if (GUILayout.Button(dryRun ? "Run Dry-Run" : "Execute Import Copy"))
            {
                if (!dryRun)
                {
                    if (!EditorUtility.DisplayDialog(
                            "AL08 Execute",
                            "Copy files into Assets/AL08/Original? This writes project files.",
                            "Yes",
                            "No"))
                        return;
                }
                last = CoastImportRunner.Run(dryRun, manifestPath);
                CoastSceneBuilder.CreateOrOpenEditableScene(dryRun);
                CoastSceneBuilder.ApplyRenderSettingsFromPackage();
                CoastSceneBuilder.BuildHierarchyStubFromRecovery(dryRun);
                CoastSceneBuilder.PrepareNavigationStub(dryRun);
            }

            if (last != null)
            {
                scroll = EditorGUILayout.BeginScrollView(scroll);
                EditorGUILayout.LabelField("dryRun", last.dryRun.ToString());
                EditorGUILayout.LabelField("copied/would", last.copied.ToString());
                EditorGUILayout.LabelField("skipped", last.skipped.ToString());
                EditorGUILayout.LabelField("conflicts", last.conflicts.ToString());
                EditorGUILayout.LabelField("shaMismatch", last.shaMismatch.ToString());
                foreach (var m in last.messages)
                    EditorGUILayout.LabelField("• " + m, EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndScrollView();
            }
        }
    }
}
#endif
