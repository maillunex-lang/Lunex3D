using System;
using System.IO;
using System.Linq;
using Lunex.AL04;
using Lunex.AL05;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Lunex.AL06.Editor
{
    public static class Cycle5
    {
        public const string Output="Builds/AL-06-C5/";
        public const string ScenePath="Assets/AL06/CombatArena.unity";
        public static void PrepareAndBuild()
        {
            var rules=JsonUtility.FromJson<CombatRules>(File.ReadAllText(Output+"catalog.json"));
            if(rules.skills.Length!=69)throw new BuildFailedException("Runtime count mismatch");
            const string catalogPath="Assets/AL06/CombatCatalog.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<CombatCatalog>(catalogPath);
            if(!catalog)
            {
                catalog=ScriptableObject.CreateInstance<CombatCatalog>();
                AssetDatabase.CreateAsset(catalog,catalogPath);
            }
            catalog.rules=rules;
            EditorUtility.SetDirty(catalog);
            MakeScene(catalog);
            VectorChecks.Run(catalog);
            Build();
        }

        static void MakeScene(CombatCatalog catalog)
        {
            var scene=EditorSceneManager.OpenScene("Assets/AL04/AL04Integration.unity");
            var old=Object.FindFirstObjectByType<VisualLab>();
            var hud=old.hud;
            var body=old.player.transform;
            var driver=old.gameObject.AddComponent<ArenaDriver>();
            driver.catalog=catalog; driver.hud=hud; driver.cameraRig=hud.cameraRig;
            driver.body=body;driver.profiles=old.profiles;driver.visuals=old.actor;
            var oldPlayer=old.player;
            Object.DestroyImmediate(old);
            Object.DestroyImmediate(oldPlayer);
            hud.diagnostic=null;
            hud.receiver=driver;
            hud.diagnosticsLabel.gameObject.SetActive(false);
            Object.FindFirstObjectByType<CoastInput>().Bind(hud.cameraRig,hud,driver);

            var targets=Object.FindObjectsByType<DiagnosticTarget>(FindObjectsSortMode.None).OrderBy(x=>x.Id).ToArray();
            var arenas=new ArenaTarget[targets.Length+2];
            for(int i=0;i<arenas.Length;i++)
            {
                GameObject target;
                if(i<targets.Length)
                {
                    target=targets[i].gameObject;
                    Object.DestroyImmediate(targets[i]);
                }
                else
                {
                    target=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    target.layer=8;
                    target.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/AL05/Target.mat");
                }
                target.name="Arena target "+(i+1);
                Vector3 offset=i switch
                {
                    0=>new Vector3(0,.65f,2.4f), 1=>new Vector3(1.5f,.65f,3.4f),2=>new Vector3(-1.7f,.65f,4.7f),
                    3=>new Vector3(2,.65f,8), _=>new Vector3(-2,.65f,12)
                };
                target.transform.position=body.position+Quaternion.Euler(0,50,0)*offset;
                arenas[i]=target.AddComponent<ArenaTarget>();
                arenas[i].Configure(i+2,i<3?$"Near {i+1}":$"Far {i-2}",500+i*180,20+i*14);
            }
            driver.targets=arenas;
            const string hudPath="Assets/AL06/ArenaHudCatalog.asset";
            var skillHud=AssetDatabase.LoadAssetAtPath<SkillCatalog>(hudPath);
            if(!skillHud){skillHud=ScriptableObject.CreateInstance<SkillCatalog>();AssetDatabase.CreateAsset(skillHud,hudPath);}
            var original=hud.catalog.entries;
            skillHud.entries=Enumerable.Range(1,4).SelectMany(classId=>catalog.rules.skills
                .Where(s=>s.classId==classId || s.kind=="class_passive").Select(s=>new SkillEntry
                {
                    id=s.id,classId=classId,name=s.name,family=s.family,passive=s.kind=="class_passive",
                    hotbar=s.kind=="active",condition=s.kind=="class_passive"?"Promotion passive":$"Rank {s.rank}",
                    icon=original.FirstOrDefault(x=>x.id==s.id && x.classId==classId)?.icon
                })).ToArray();
            EditorUtility.SetDirty(skillHud);hud.catalog=skillHud;
            hud.SelectClass(1);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath,true))throw new BuildFailedException("Save arena failed");
            AssetDatabase.SaveAssets();
        }

        public static void Build()
        {
            var android=NamedBuildTarget.Android;
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android ||
                PlayerSettings.GetScriptingBackend(android)!=ScriptingImplementation.IL2CPP ||
                PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)
                throw new BuildFailedException("Android ARM64 IL2CPP required");
            string id=PlayerSettings.GetApplicationIdentifier(android);
            bool bundle=EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android,"com.lunex.ashes.al06");
                EditorUserBuildSettings.buildAppBundle=false;
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {target=BuildTarget.Android,
                    scenes=new[]{ScenePath},locationPathName=Output+"Lunex-AL-06-C5.apk",options=BuildOptions.Development});
                if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(result.summary.result.ToString());
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android,id);
                EditorUserBuildSettings.buildAppBundle=bundle;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
