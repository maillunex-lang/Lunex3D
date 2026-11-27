using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Lunex.AL05;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Lunex.AL06.Editor
{
    [InitializeOnLoad]
    public static class ArenaPlayChecks
    {
        const string Key="Lunex.AL06.play";
        static ArenaPlayChecks()=>EditorApplication.playModeStateChanged+=State;
        public static void Run()
        {
            EditorSceneManager.OpenScene(Cycle5.ScenePath);
            SessionState.SetInt(Key,1);
            EditorApplication.isPlaying=true;
        }
        static void State(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetInt(Key,0)==1)
                EditorApplication.update+=Tick;
            if(state==PlayModeStateChange.EnteredEditMode && SessionState.GetInt(Key,0)==2)
            {
                SessionState.EraseInt(Key);
                EditorApplication.delayCall+=()=>EditorApplication.Exit(0);
            }
        }
        static void Tick()
        {
            if(Time.frameCount<5)return;
            EditorApplication.update-=Tick;
            CheckPlayMode(Cycle5.Output);
            SessionState.SetInt(Key,2);
            EditorApplication.isPlaying=false;
        }

        public static void CheckPlayMode(string output)
        {
            var rows=new List<string>{"id,status,evidence"};
            void RunCase(string id,Action test,string evidence)
            {
                try{test();rows.Add($"{id},PASS,\"{evidence}\"");}
                catch(Exception error){rows.Add($"{id},FAIL,\"{error.GetBaseException().Message.Replace("\"","'")}\"");}
            }
            try
            {
                var d=Object.FindFirstObjectByType<ArenaDriver>();
                if(!d || d.Simulation==null)throw new InvalidOperationException("Arena did not start");
                var input=Object.FindFirstObjectByType<CoastInput>();
                var tick=typeof(ArenaDriver).GetMethod("FixedUpdate",BindingFlags.Instance|BindingFlags.NonPublic);
                var present=typeof(ArenaDriver).GetMethod("Present",BindingFlags.Instance|BindingFlags.NonPublic);
                RunCase("ARENA-CLASSES",()=>
                {
                    for(int id=1;id<=4;id++)
                    {
                        d.hud.SelectClass(id);tick.Invoke(d,null);
                        Require(d.visuals.Profile.classId==id && d.visuals.Animator && d.visuals.Animator.avatar.isValid,"class binding "+id);
                    }
                },"Actual Play Mode class changes; four original profiles and valid Animator");
                d.hud.SelectClass(2);tick.Invoke(d,null);
                RunCase("ARENA-POINTERS",()=>
                {
                    d.Submit(new PlayerCommand(CommandKind.SelectTarget,id:2));
                    var h=d.hud;
                    var a=h.GetComponentsInChildren<HudAction>(true).First(x=>x.kind==HudActionKind.Skill && x.index==0);
                    Canvas.ForceUpdateCanvases();
                    Vector2 button=RectTransformUtility.WorldToScreenPoint(null,a.transform.position);
                    Vector2 stick=h.Layout.SafeRect.position+new Vector2(210,210)*h.Layout.Scale;
                    Require(h.Hit(button)==a,"HUD slot hit test");
                    float now=Time.unscaledTime;
                    input.Feed(41,TouchPhase.Began,stick,now);
                    input.Feed(41,TouchPhase.Moved,stick+Vector2.right*(60*h.Layout.Scale),now+.01f);
                    input.Feed(42,TouchPhase.Began,button,now+.02f);
                    input.Feed(42,TouchPhase.Ended,button,now+.03f);
                    input.Feed(42,TouchPhase.Ended,button,now+.04f);
                    Require(d.Simulation.Events.Count(e=>e.Kind==CombatEventKind.CastStarted && e.Skill==2001001)==1,"single HUD cast");
                    var unit=d.Simulation.Units[1];
                    d.Simulation.Advance(Math.Max(unit.StiffUntil,unit.BusyUntil));
                    var start=unit.Position;
                    tick.Invoke(d,null);
                    Require((unit.Position-start).Length>0,"movement not resumed on held stick");
                    input.Feed(41,TouchPhase.Canceled,stick,now+.05f);
                    start=unit.Position;tick.Invoke(d,null);
                    Require((unit.Position-start).Length<.000001,"movement stuck after cancel");
                },"Independent pointer IDs; duplicate release ignored; movement resumes and cancels");
                RunCase("ARENA-VISUAL-REPLAY",()=>
                {
                    var sim=d.Simulation;
                    sim.Advance(sim.Now+2500);
                    var damage=sim.Events.First(e=>e.Kind==CombatEventKind.DamageApplied && e.Actor==1);
                    var before=sim.Units[damage.Target].Hp;
                    present.Invoke(d,new object[]{damage});
                    present.Invoke(d,new object[]{damage});
                    Require(sim.Units[damage.Target].Hp==before,"visual event altered simulation");
                },"Presented real damage event twice without reapplying HP damage");
                RunCase("ARENA-MODEL-DETACH",()=>
                {
                    var sim=d.Simulation;
                    d.visuals.Animator.enabled=false;
                    d.visuals.Equip(d.profiles.First(p=>p.classId==3));
                    Require(d.Simulation==sim && sim.Units[1].ClassId==2,"model changed gameplay state");
                },"Animator disabled and different profile installed with same simulation state");
            }
            catch(Exception error){rows.Add($"ARENA-START,FAIL,\"{error.Message.Replace("\"","'")}\"");}
            File.WriteAllLines(output+"play-tests.csv",rows);
        }
        static void Require(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException(message);
        }
    }
}
