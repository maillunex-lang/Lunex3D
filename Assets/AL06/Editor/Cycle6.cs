using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lunex.AL06.Editor
{
    [InitializeOnLoad]
    public static class Cycle6
    {
        const string Key="Lunex.AL06.C6";
        public const string Output="Builds/AL-06-C6-STABLE/";
        const string Lab="Assets/AL04/VisualLab.unity";
        static int nextFrame;
        static Cycle6()=>EditorApplication.playModeStateChanged+=Changed;
        public static void Baseline()=>Start("before");
        public static void CheckAndBuild()
        {
            CleanSettings();
            var catalog=AssetDatabase.LoadAssetAtPath<CombatCatalog>("Assets/AL06/CombatCatalog.asset");
            VectorChecks.Run(catalog,Output,"docs/handoff/AL-06-COMBAT-TEST-VECTORS.json");
            ShieldBoundaries(catalog);
            Start("after");
        }
        static void Start(string pass)
        {
            Directory.CreateDirectory(Output+pass);
            SessionState.SetString(Key,pass);
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names,"Mobile"),true);
            EditorSceneManager.OpenScene(Lab);
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            string stage=SessionState.GetString(Key,"");
            if(state==PlayModeStateChange.EnteredPlayMode && (stage=="before" || stage=="after"))
            {
                nextFrame=Time.frameCount+4;
                EditorApplication.update+=LabTick;
            }
            if(state==PlayModeStateChange.EnteredEditMode && stage.StartsWith("done:"))
            {
                SessionState.EraseString(Key);
                EditorApplication.delayCall+=()=>
                {
                    try
                    {
                        if(stage=="done:after")Build();
                        EditorApplication.Exit(stage=="done:fail"?1:0);
                    }
                    catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
                };
            }
        }
        static void LabTick()
        {
            if(Time.frameCount<nextFrame)return;
            EditorApplication.update-=LabTick;
            string stage=SessionState.GetString(Key,"");
            try
            {
                string output=Output+stage+"/";
                Lunex.AL04.Editor.VisualChecks.CheckPlayMode(output);
                CaptureAffectedEffects(output);
                if(stage=="after") CaptureDesktop(output);
                EditorSceneManager.LoadSceneInPlayMode(Cycle5.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
                nextFrame=Time.frameCount+5;
                EditorApplication.update+=ArenaTick;
            }
            catch(Exception e){Debug.LogException(e);Done("fail");}
        }
        static void ArenaTick()
        {
            if(Time.frameCount<nextFrame)return;
            EditorApplication.update-=ArenaTick;
            string stage=SessionState.GetString(Key,"");
            try { ArenaPlayChecks.CheckPlayMode(Output+stage+"/"); Done(stage); }
            catch(Exception e){Debug.LogException(e);Done("fail");}
        }
        static void Done(string stage)
        {
            SessionState.SetString(Key,"done:"+stage);
            EditorApplication.isPlaying=false;
        }

        static void CleanSettings()
        {
            const string pc="Assets/Settings/PC_Renderer.asset";
            const string vol="Assets/Settings/DefaultVolumeProfile.asset";
            var renderer=AssetDatabase.LoadAssetAtPath<ScriptableObject>(pc);
            if(!renderer)throw new BuildFailedException("PC renderer failed to load");
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(vol);
            if(!profile)throw new BuildFailedException("Volume profile failed to load");
            int valid=profile.components.Count(c=>c);
            profile.components.RemoveAll(c=>!c);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.ForceReserializeAssets(new[]{pc,vol},ForceReserializeAssetsOptions.ReserializeAssets);
            RemoveLegacyRendererReferences(pc,renderer);
            RemoveOrphanVolumeDocuments(vol);
            profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(vol);
            if(profile.components.Count!=valid || profile.components.Any(c=>!c))
                throw new BuildFailedException("Volume profile cleanup changed valid components");
            File.WriteAllLines(Output+"render-settings.txt",new[]{
                "PC renderer active type: "+renderer.GetType().FullName,
                "Volume retained: "+string.Join("|",profile.components.Select(c=>c.GetType().Name)),
                "PC legacy YAML probeVolumeResources present: "+File.ReadAllText(pc).Contains("probeVolumeResources:")
            });
        }

        static readonly (string field,string guid)[] LegacyProbe =
        {
            ("probeVolumeDebugShader","e5c6678ed2aaa91408dd3df699057aae"),
            ("probeVolumeFragmentationDebugShader","03cfc4915c15d504a9ed85ecc404e607"),
            ("probeVolumeOffsetDebugShader","53a11f4ebaebf4049b3638ef78dc9664"),
            ("probeVolumeSamplingDebugShader","8f96cd657dc40064aa21efcc7e50a2e7"),
            ("probeSamplingDebugMesh","57d7c4c16e2765b47a4d2069b311bffe"),
            ("probeSamplingDebugTexture","24ec0e140fb444a44ab96ee80844e18e"),
            ("probeVolumeBlendStatesCS","b9a23f869c4fd45f19c5ada54dd82176")
        };
        static void RemoveLegacyRendererReferences(string path,ScriptableObject renderer)
        {
            var serialized=new SerializedObject(renderer);
            foreach(var entry in LegacyProbe)
            {
                var prop=serialized.FindProperty("probeVolumeResources."+entry.field);
                if(prop!=null && prop.propertyType==SerializedPropertyType.ObjectReference && !prop.objectReferenceValue)
                    prop.objectReferenceInstanceIDValue=0;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            string text=File.ReadAllText(path);
            string next=text;
            foreach(var entry in LegacyProbe)
            {
                string pattern=@"(?m)^(    "+entry.field+@": )\{fileID: -?\d+,\s*guid: "+entry.guid+@",\s*type: \d+\}";
                next=Regex.Replace(next,pattern,"$1{fileID: 0}");
                if(next.Contains(entry.guid))throw new BuildFailedException("Unexpected PC renderer reference "+entry.guid);
            }
            if(next!=text)
            {
                File.WriteAllText(path,next);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
        }

        static void RemoveOrphanVolumeDocuments(string path)
        {
            string[] stale={"60f3b30c03e6ba64d9a27dc9dba8f28d","0fd9ee276a1023e439cf7a9c393195fa",
                "5a00a63fdd6bd2a45ab1f2d869305ffd","74955a4b0b4243bc87231e8b59ed9140"};
            string text=File.ReadAllText(path),next=text;
            foreach(string guid in stale)
            {
                var chunks=Regex.Matches(next,@"(?ms)^--- !u!114 &(-?\d+)[^\r\n]*\r?\n.*?(?=^--- !u!|\z)");
                var item=chunks.Cast<Match>().SingleOrDefault(m=>m.Value.Contains("guid: "+guid));
                if(item==null)continue;
                string outside=next.Remove(item.Index,item.Length);
                if(Regex.IsMatch(outside,@"\{fileID: "+item.Groups[1].Value+@"(?:,|\})"))
                    throw new BuildFailedException("Legacy volume subasset still referenced "+guid);
                next=outside;
            }
            if(next!=text)
            {
                File.WriteAllText(path,next);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
        }

        static void ShieldBoundaries(CombatCatalog catalog)
        {
            var rows=new System.Collections.Generic.List<string>{"id,status,evidence"};
            foreach(int hp in new[]{299,300,301,309,310})
            {
                var simulation=new CombatSimulation(catalog.rules,4217);
                var player=new CombatantState {Id=1,ClassId=2};
                simulation.Units.Add(1,player);
                BuffSystem.SetLearned(simulation,player,BuffSystem.ShieldId,true);
                BuffSystem.PublishHp(simulation,player,hp);
                bool shield=player.Shields.Count==1 && player.Shields[0].Amount==200 &&
                    player.Shields[0].Expires==7000 && player.Personal[BuffSystem.ShieldId]==90000;
                bool pass=hp<310?shield:player.Shields.Count==0 && !player.Personal.ContainsKey(BuffSystem.ShieldId);
                rows.Add($"SHIELD-{hp},{(pass?"PASS":"FAIL")},integer percent {(int)(hp/10.0)}; shield active {shield}");
            }
            File.WriteAllLines(Output+"shield.csv",rows);
        }

        static void CaptureAffectedEffects(string output)
        {
            var lab=UnityEngine.Object.FindFirstObjectByType<Lunex.AL04.VisualLab>();
            var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
            lab.actor.gameObject.SetActive(false);
            camera.transform.position=new Vector3(2.5f,2.1f,-5);
            camera.transform.LookAt(new Vector3(0,1,0));
            camera.backgroundColor=new Color(.1f,.16f,.22f);
            int cases=0;
            var roots=lab.profiles.SelectMany(p=>p.skills).SelectMany(s=>s.castEffects).Distinct();
            var effects=roots.Where(f=>f.name.Contains("GJS_M_skill001")||f.name.Contains("GJS_M_skill004")||
                f.name.Contains("ZS_M_skill002")||f.name.Contains("FS_W_zhuangsheng_attack003")||f.name.Contains("FS_W_skill002")).ToArray();
            var texture=new RenderTexture(640,360,24);
            var image=new Texture2D(640,360,TextureFormat.RGB24,false);
            var active=RenderTexture.active;
            try
            {
                camera.targetTexture=texture;
                foreach(var effect in effects)
                {
                    var fx=UnityEngine.Object.Instantiate(effect,Vector3.zero,Quaternion.identity);
                    foreach(var particle in fx.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        particle.useAutoRandomSeed=false;particle.randomSeed=4229;
                        if(particle.gameObject.activeInHierarchy)
                            particle.Simulate(particle.main.startDelay.constantMax+.35f,false,true);
                    }
                    camera.Render();
                    RenderTexture.active=texture;
                    image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();
                    File.WriteAllBytes(output+effect.name+".png",image.EncodeToPNG());
                    fx.SetActive(false);UnityEngine.Object.Destroy(fx);
                    cases++;
                }
            }
            finally
            {
                camera.targetTexture=null;RenderTexture.active=active;
                UnityEngine.Object.Destroy(texture);UnityEngine.Object.Destroy(image);
            }
            File.WriteAllText(output+"capture-count.txt",cases.ToString());
        }

        static void CaptureDesktop(string output)
        {
            var desktop=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if(!desktop)throw new BuildFailedException("PC pipeline asset missing");
            var prior=QualitySettings.renderPipeline;
            var lab=UnityEngine.Object.FindFirstObjectByType<Lunex.AL04.VisualLab>();
            var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var target=new RenderTexture(640,360,24);
            var image=new Texture2D(640,360,TextureFormat.RGB24,false);
            var active=RenderTexture.active;
            try
            {
                QualitySettings.renderPipeline=desktop;
                lab.actor.gameObject.SetActive(true);
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();
                File.WriteAllBytes(output+"Desktop.png",image.EncodeToPNG());
                var asset=GraphicsSettings.currentRenderPipeline;
                if(!asset || asset.name!="PC_RPAsset")throw new BuildFailedException("Unexpected PC pipeline");
                File.WriteAllText(output+"desktop.csv","id,status,evidence\nDESKTOP-RENDER,PASS,PC_RPAsset selected; graphics render captured in Desktop.png\n");
            }
            finally
            {
                QualitySettings.renderPipeline=prior;
                lab.actor.gameObject.SetActive(false);
                camera.targetTexture=null;
                RenderTexture.active=active;
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(image);
            }
        }

        public static void Build()
        {
            var android=NamedBuildTarget.Android;
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android ||
                PlayerSettings.GetScriptingBackend(android)!=ScriptingImplementation.IL2CPP ||
                PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)
                throw new BuildFailedException("Android / IL2CPP / ARM64 required");
            string previous=PlayerSettings.GetApplicationIdentifier(android);
            bool bundle=EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android,"com.lunex.ashes.al06");
                EditorUserBuildSettings.buildAppBundle=false;
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=BuildTarget.Android,
                    scenes=new[]{Cycle5.ScenePath},locationPathName=Output+"Lunex-AL-06-C6-STABLE.apk",options=BuildOptions.Development});
                if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(result.summary.result.ToString());
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android,previous);
                EditorUserBuildSettings.buildAppBundle=bundle;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
