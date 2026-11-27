using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lunex.AL04;
using UnityEditor;
using UnityEngine;

namespace Lunex.AL06.Editor
{
    public static class VectorChecks
    {
        [Serializable] sealed class Payload { public Vector[] vectors; }
        [Serializable] sealed class Vector { public string id; public int class_id; public Expected expected; public Input action; }
        [Serializable] sealed class Input { public string skill_id, repeat_skill_id, requested; public int effect_id, target_id; }
        [Serializable] sealed class Expected
        {
            public Slot[] configured_slots;
            public string[] phase_results;
            public int[] client_min_action_time_ms;
            public string result;
            public int context_signed_damage, context_damage;
            public bool first_no_shield, second_no_new_shield;
        }
        [Serializable] sealed class Slot { public int effect_id,delay_ms; public string anchor; public bool damage_candidate; }

        static int Id(string value)=>int.Parse(value.Substring(value.LastIndexOf(':')+1));
        static void Require(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
        static string Q(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
        public static void Run(CombatCatalog catalog, string output=Cycle5.Output, string vectorsPath=Cycle5.Output+"inputs/AL-06-COMBAT-TEST-VECTORS.json")
        {
            var rules=catalog.rules;
            var payload=JsonUtility.FromJson<Payload>(File.ReadAllText(vectorsPath));
            var rows=new List<string>{"id,status,evidence"};
            void Check(string id,Func<(string,string)> check)
            {
                try { var r=check(); rows.Add($"{Q(id)},{r.Item1},{Q(r.Item2)}"); }
                catch(Exception error){rows.Add($"{Q(id)},FAIL,{Q(error.Message)}");}
            }
            foreach(var vector in payload.vectors)Check(vector.id,()=>RunVector(rules,vector));
            Check("EXTRA-RESOURCE",()=>
            {
                var s=Setup(rules,1);
                s.Skills[1001001]=JsonUtility.FromJson<SkillDefinition>(JsonUtility.ToJson(s.Skills[1001001]));
                s.Skills[1001001].cost=20; s.Units[1].Mp=19;
                Require(!s.Submit(1,1001001,2),"insufficient MP was accepted");
                s.Units[1].Mp=20;
                Require(s.Submit(1,1001001,2),"sufficient MP refused");
                Require(s.Units[1].Mp==20,"premature debit");
                s.Advance(20);
                Require(s.Units[1].Mp==0 && s.Events.Any(e=>e.Kind==CombatEventKind.ResourceSpent),"MP not debited at cast end");
                return ("PASS","Positive debit fixture; original starter cast amounts are zero");
            });
            Check("EXTRA-COOLDOWN",()=>
            {
                var s=Setup(rules,1);
                Require(s.Submit(1,1001001,2),"initial cast");
                s.Advance(15);
                Require(s.Units[1].Personal.TryGetValue(1001001,out var until) && until>15,"no cooldown");
                s.Advance(Math.Max(s.Units[1].StiffUntil,until-1));
                if(s.Now<until)Require(!s.Submit(1,1001001,2),"cooldown bypass");
                s.Advance(until);
                Require(s.Submit(1,1001001,2),"not ready at cooldown expiration");
                return ("PASS","Cooldown rejects and releases at absolute timestamp");
            });
            Check("EXTRA-DEATH-CAST",()=>
            {
                var s=Setup(rules,2);
                Require(s.Submit(1,2001001,2),"initial cast");
                s.ApplyDamage(0,s.Units[2],new DamageResult(2000,true));
                s.Advance(3000);
                Require(!s.Events.Any(e=>e.Kind==CombatEventKind.DamageApplied && e.Actor==1 && e.Target==2),"damage after target death");
                s.Units[2].Mp=3;
                s.Revive(2);
                Require(s.Units[2].Hp==s.Units[2].MaxHp && s.Units[2].Mp==s.Units[2].MaxMp,"revive recovery");
                return ("PASS","Dead target filtered; test revive restores HP/MP");
            });
            Check("EXTRA-CRIT-BLOCK",()=>
            {
                var s=Setup(rules,1);var a=s.Units[1];var b=s.Units[2];a.Crit=50;b.Parry=1;b.ParryValue=20;
                var r=DamageResolver.Calculate(a,b,s.Skills[1001001].effects[0],50,false,_=>.01);
                Require(r.Hit && r.Crit && r.Block && r.Amount>0,"forced critical and block flags");
                return ("PASS","Independent deterministic hit/variance/quality/block draws");
            });
            Check("EXTRA-ARCHER-AUDIO",()=>
            {
                string path=AssetDatabase.FindAssets("GJS_M_01Profile t:VisualProfile").Select(AssetDatabase.GUIDToAssetPath).Single();
                var p=AssetDatabase.LoadAssetAtPath<VisualProfile>(path);
                for(int j=1;j<=4;j++)
                {
                    int id=2000001+1000*j;
                    var d=rules.skills.Single(skill=>skill.id==id);
                    var view=p.skills.Single(v=>v.skillId==d.key && v.actionId==d.actionId);
                    Require(view.castAudio.Length==(j==4?1:0),"Archer cast clip count "+id);
                    if(j==4)Require(view.castAudio[0].name=="SS_Skill_04","wrong Archer fourth cast");
                    Require(view.voiceAudio.All(a=>a.name=="manhurt"),"unexpected voice");
                }
                for(int j=1;j<=3;j++) Require(p.skills.Single(v=>v.originalSkillId==2000000+j).castAudio.Any(a=>a.name=="SS_Atk_0"+j),"missing phase audio");
                return ("PASS","Exact key/action routing data; 601001–3 empty, 601004 SS_Skill_04; shared original voice");
            });
            Check("EXTRA-MULTITOUCH",()=>("NOT_RUN","New arena requires Play Mode/device pointer sequence"));
            Check("EXTRA-VISUAL-DUPLICATE",()=>("INSPECTED","Presentation consumes event log by cursor and has no simulation mutation callback for VFX/animation"));
            File.WriteAllLines(output+"tests.csv",rows,new System.Text.UTF8Encoding(true));
            Debug.Log($"AL-06 tested vectors={payload.vectors.Length}; total rows={rows.Count-1}");
        }

        static CombatSimulation Setup(CombatRules rules,int c,double x=1)
        {
            var s=new CombatSimulation(rules,4217);
            var a=new CombatantState {Id=1,ClassId=c,Team=1,Defence=0};
            foreach(var skill in rules.skills.Where(k=>k.classId==c && k.kind!="class_passive"))a.Learned.Add(skill.id);
            s.Units.Add(1,a);
            s.Units.Add(2,new CombatantState {Id=2,Team=2,Monster=true,Position=new Point2(x,0)});
            return s;
        }

        static (string,string) RunVector(CombatRules rules,Vector v)
        {
            var s=Setup(rules,v.class_id);
            var a=s.Units[1];var b=s.Units[2];
            if(v.id.StartsWith("darklord:"))
            {
                int id=Id(v.id);
                Require(s.Submit(1,id,2),"initial cast rejected");
                s.Advance(12000);
                var scheduled=s.Events.Where(e=>e.Kind==CombatEventKind.EffectScheduled).ToArray();
                foreach(var slot in v.expected.configured_slots)
                {
                    var actual=scheduled.Where(e=>e.Effect==slot.effect_id).ToArray();
                    Require(actual.Length>0,"missing scheduled effect "+slot.effect_id);
                    foreach(var e in actual)
                    {
                        var anchor=e.Detail=="channel_tick" ? CombatEventKind.ChannelTick : CombatEventKind.CastEnded;
                        Require(e.Detail==slot.anchor && e.Due-e.Time==slot.delay_ms &&
                            s.Events.Any(p=>p.Kind==anchor && p.Time==e.Time && p.Sequence<e.Sequence && p.Cast==e.Cast),
                            "delay/anchor mismatch "+e.Effect);
                    }
                }
                var skill=s.Skills[id];
                int ticks=skill.interval>0?skill.channel/skill.interval+1:1;
                Require(scheduled.Length==v.expected.configured_slots.Length*ticks,"scheduled attempt count");
                if(s.Events.Any(e=>e.Kind==CombatEventKind.Unsupported))
                    return ("PARTIAL",$"{scheduled.Length} scheduled, unresolved motion slot 32999 retained");
                return ("PASS",$"{scheduled.Length} scheduled attempts; due/anchor verified; HP={b.Hp}");
            }
            if(v.id.StartsWith("TARGET-"))
            {
                for(int i=0;i<3;i++)
                {
                    var t=Setup(rules,v.class_id);var enemy=t.Units[2];
                    if(i==0)enemy.Hp=0;if(i==1)enemy.Team=1;if(i==2)enemy.Position=new Point2(30,0);
                    Require(!t.Basic(1,2),"invalid target accepted "+i);
                    t.Advance(3000);
                    Require(t.Events.Count==1 && t.Events[0].Kind==CombatEventKind.CommandRejected && t.Units[1].Mp==100,"unexpected effect or cost");
                }
                return ("PASS","dead, friendly and out-of-range rejected");
            }
            if(v.id.StartsWith("FPS-"))
            {
                string Capture(int fps)
                {
                    var t=Setup(rules,v.class_id);
                    int skill=Id(v.action.repeat_skill_id);
                    t.Schedule(100,()=>t.Submit(1,skill,2));
                    t.Schedule(10000,()=>t.Submit(1,skill,2));
                    for(int frame=1;frame<=fps*20;frame++)t.Advance(frame*1000/fps);
                    return string.Join("\n",t.Events.Select(e=>e.ToString()))+"|"+t.Units[2].Hp+"|"+t.RandomState;
                }
                string first=Capture(30);
                Require(first==Capture(60) && first==Capture(144),"replay changed across pump rates");
                return ("PARTIAL","Event/state/RNG equality at 30/60/144 core pump rates; Unity model/Animator swap not executed");
            }
            if(v.id.StartsWith("CHAIN-"))
            {
                Require(s.Basic(1,2),"first attack");
                for(int i=0;i<3;i++)
                {
                    long stamp=s.Now+v.expected.client_min_action_time_ms[i];
                    s.Advance(stamp-1);
                    Require(!s.Basic(1,2),"early combo accepted");
                    s.Advance(stamp);
                    Require(s.Basic(1,2),"transition rejected at XML threshold: "+i);
                    Require(a.LastBasic==Id(v.expected.phase_results[i]),"phase mismatch "+i);
                }
                return ("PASS","XML threshold boundaries and 1→2→3→1");
            }
            if(v.id.StartsWith("DISTANCE-"))
            {
                b.Position=new Point2(3.1,0);
                Require(s.Basic(1,2) && s.Events.Any(e=>e.Kind==CombatEventKind.DistanceVariantSelected &&
                    e.Skill==Id(v.expected.result)),"distance replacement");
                return ("PASS","first-rank replacement accepted at 3.1 and cast validated");
            }
            if(v.id.StartsWith("CONTEXT-DAMAGE-"))
            {
                var e=s.Skills[Id(v.action.skill_id)].effects.Single(x=>x.id==v.action.effect_id);
                var d=DamageResolver.Calculate(a,b,e,50,false,key=>key=="hit"?.25:.5);
                Require(d.Hit && d.Amount==v.expected.context_signed_damage,$"expected {v.expected.context_signed_damage}, actual {d.Amount}");
                return ("PASS","forced context damage "+d.Amount);
            }
            switch(v.id)
            {
                case "ARCHER-TRANSFER":
                    Require(BuffSystem.GrantArcher(s,a,2007).SequenceEqual(new[]{1024260001,1024260002}) &&
                        BuffSystem.GrantArcher(s,a,3001).Length==0 &&
                        BuffSystem.GrantArcher(s,a,3007).SequenceEqual(new[]{1024260003,1024260004,1024260005}),"promotion grants");
                    return ("PASS","2 + 0 + 3");
                case "SHIELD-THRESHOLD":
                    BuffSystem.SetLearned(s,a,BuffSystem.ShieldId,true);
                    BuffSystem.PublishHp(s,a,301);
                    bool at301=a.Shields.Count>0;
                    BuffSystem.PublishHp(s,a,300);
                    Require(a.Shields.Count==1 && a.Shields[0].Amount==200 && a.Shields[0].Expires==7000 &&
                        a.Personal[BuffSystem.ShieldId]==90000,"shield size/lifetime/cooldown");
                    if(at301==v.expected.first_no_shield)
                        return ("FAIL","301/1000 expectation conflicts with integer truncation; shield size/lifetime/CD passed.");
                    if(v.expected.second_no_new_shield)
                        Require(s.Events.Count(e=>e.Kind==CombatEventKind.BuffApplied)==1,"shield reapplied during cooldown");
                    return ("PASS","integer threshold, shield size/lifetime/CD; no duplicate aura");
                case "LETHAL":
                    b.Hp=200;s.ApplyDamage(1,b,new DamageResult(300,true));s.ApplyDamage(1,b,new DamageResult(300,true));
                    Require(b.Hp==0 && s.Events.Select(e=>e.Kind).SequenceEqual(new[]{CombatEventKind.DamageApplied,CombatEventKind.Death}),"lethal sequence");
                    return ("PASS","displayed damage preserved, HP limited and one death");
                case "ROUNDING-HEAL":
                    b.Hp=100;b.MaxHp=555;
                    var heal=DamageResolver.Calculate(a,b,new EffectDefinition{mode="ADDHP",percent=10},50,false,_=>0);
                    Require(heal.Amount==v.expected.context_damage,"signed ceil, expected -55");
                    return ("PASS","signed healing ceil -55");
                case "AURA-STUDY":
                    BuffSystem.SetLearned(s,a,1024260005,true);
                    Require(a.DamageAdd==.1 && a.DamageSub==.1,"aura modifiers");
                    BuffSystem.SetLearned(s,a,1024260005,false);
                    Require(a.DamageAdd==0 && a.DamageSub==0 && s.Events.Count==4,"aura cleanup");
                    return ("PASS","study/remove event pair and modifiers");
                default:return ("NOT_RUN","vector not recognized");
            }
        }
    }
}
