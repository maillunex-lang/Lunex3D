using System;
using System.Linq;
using Lunex.AL04;
using Lunex.AL05;
using UnityEngine;

namespace Lunex.AL06
{
    public sealed class ArenaDriver : MonoBehaviour,IPlayerCommands,ICombatHudState
    {
        public CombatCatalog catalog;
        public CoastHud hud;
        public CoastCamera cameraRig;
        public Transform body;
        public VisualActor visuals;
        public VisualProfile[] profiles;
        public ArenaTarget[] targets;
        public uint seed=4217;
        [SerializeField] float movementSpeed=5;
        [SerializeField] bool enableTrainingCounterattack=true;
        public CombatSimulation Simulation { get; private set; }
        CombatantState hero;
        int classId=1, selected, cursor, basicRank=1;
        string note="";
        Point2 move;
        Point2? destination;
        Point2 center;
        long actionUntil, nextCounter;
        bool showLog;

        public static Point2 Planar(Vector3 p)=>new Point2(p.x,p.z);
        Vector3 World(Point2 p)=>new Vector3((float)p.X,body.position.y,(float)p.Y);
        public bool AutoEnabled=>false;
        public int SelectedTargetId=>selected;
        public HudActor Player=>hero==null?default:new HudActor(hero.Name,(int)hero.Hp,(int)hero.MaxHp);
        public bool TryGetTarget(out HudActor actor)
        {
            if(Simulation!=null && Simulation.Units.TryGetValue(selected,out var target) && target.Alive)
            {
                actor=new HudActor(target.Name,(int)target.Hp,(int)target.MaxHp,World(target.Position)+Vector3.up*1.6f);
                return true;
            }
            actor=default;
            return false;
        }

        public float SkillCooldown(int id)
        {
            if(hero==null || !Simulation.Skills.TryGetValue(id,out var skill))return 0;
            return CooldownSystem.Remaining(hero,id,skill.groupId,Simulation.Now)/1000f;
        }
        public bool CanUseSkill(int id)=>hero!=null && hero.Alive && hero.Learned.Contains(id) && SkillCooldown(id)==0;

        void Start()
        {
            center=Planar(body.position);
            ResetSimulation(hud.SelectedClassId);
        }

        void ResetSimulation(int id)
        {
            classId=id; selected=0; cursor=0; move=default; destination=null; actionUntil=0; nextCounter=2500;
            Simulation=new CombatSimulation(catalog.rules,seed);
            Simulation.Traversable=(_,point)=>Math.Abs(point.X-center.X)<26 && Math.Abs(point.Y-center.Y)<26;
            hero=new CombatantState {Id=1,Team=1,ClassId=id,Rank=basicRank,Name=SkillCatalog.ClassNames[id-1],
                Position=center,HpRegen=2,Crit=45,Level=20 };
            foreach(var skill in catalog.rules.skills.Where(s=>s.classId==id && s.kind!="class_passive")) hero.Learned.Add(skill.id);
            if(id==2) BuffSystem.GrantArcher(Simulation,hero,3007);
            else foreach(int passive in new[]{1024260001,1024260002,1024260003,1024260004,1024260005})
                BuffSystem.SetLearned(Simulation,hero,passive,true);
            Simulation.Units.Add(1,hero);
            foreach(ArenaTarget target in targets)
            {
                target.GetComponent<Collider>().enabled=true; target.GetComponent<Renderer>().enabled=true;
                Simulation.Units.Add(target.Id,target.ResetState());
            }
            body.position=World(center);
            visuals.Equip(profiles.First(p=>p.classId==id));
            visuals.PlayNamed("idle");
        }

        public bool Submit(PlayerCommand command)
        {
            if(Simulation==null || command.Source!=CommandSource.Player || !hero.Alive) return false;
            switch(command.Kind)
            {
                case CommandKind.MoveVector:
                    move=Planar(command.Point);
                    if(move.Length>.001)
                    {
                        destination=null;
                        if(catalog.rules.resetComboOnMove)hero.LastBasic=0;
                    }
                    return true;
                case CommandKind.MoveTo:
                    var point=Planar(command.Point);
                    if(move.Length>.001 || !Simulation.Traversable(hero.Position,point))return false;
                    destination=point; return true;
                case CommandKind.SelectTarget:
                    if(!Simulation.Units.TryGetValue(command.Id,out var target) || !TargetResolver.Enemy(hero,target))return false;
                    selected=target.Id;return true;
                case CommandKind.CycleTarget:
                    var ids=Simulation.Units.Values.Where(t=>TargetResolver.Enemy(hero,t))
                        .OrderBy(t=>(t.Position-hero.Position).Length).ThenBy(t=>t.Id).Select(t=>t.Id).ToArray();
                    selected=ids.Length==0?0:ids[(Array.IndexOf(ids,selected)+1)%ids.Length];return selected!=0;
                case CommandKind.Attack:
                    return Simulation.Basic(1,command.TargetId!=0?command.TargetId:selected);
                case CommandKind.Skill:
                    return Simulation.Submit(1,command.Id,command.TargetId!=0?command.TargetId:selected);
                default: return false;
            }
        }

        void FixedUpdate()
        {
            if(Simulation==null)return;
            if(hud.SelectedClassId!=classId)ResetSimulation(hud.SelectedClassId);
            int elapsed=Math.Max(1,Mathf.RoundToInt(Time.fixedDeltaTime*1000));
            bool moved=false;
            if(hero.Alive && Simulation.Now>=hero.StiffUntil)
            {
                var direction=move;
                if(direction.Length<.001 && destination.HasValue) direction=destination.Value-hero.Position;
                if(direction.Length>.01)
                {
                    double stride=movementSpeed*elapsed/1000;
                    if(move.Length<.001) stride=Math.Min(stride,direction.Length);
                    var proposed=hero.Position+direction.Unit*stride;
                    if(Simulation.Traversable(hero.Position,proposed))
                    {
                        hero.Position=proposed;hero.Forward=direction.Unit;moved=true;
                    }
                }
                else destination=null;
            }
            Simulation.Advance(Simulation.Now+elapsed);
            if(enableTrainingCounterattack && Simulation.Now>=nextCounter)
            {
                nextCounter+=2500;
                if(hero.Alive && Simulation.Units.Values.Any(t=>TargetResolver.Enemy(hero,t) && (t.Position-hero.Position).Length<3))
                    Simulation.ApplyDamage(0,hero,new DamageResult(42,true));
            }
            body.position=World(hero.Position);
            if(hero.Alive && (moved || Simulation.Now<actionUntil)) visuals.transform.rotation=
                Quaternion.LookRotation(new Vector3((float)hero.Forward.X,0,(float)hero.Forward.Y));
            while(cursor<Simulation.Events.Count) Present(Simulation.Events[cursor++]);
            if(hero.Alive && Simulation.Now>=actionUntil) visuals.PlayNamed(moved?"run":"idle");
        }

        SkillView Binding(CombatEvent e)
        {
            if(!Simulation.Skills.TryGetValue(e.Skill,out var skill))return null;
            return visuals.Profile.skills.FirstOrDefault(view=>view.skillId==skill.key && view.actionId==e.Action);
        }
        void Present(CombatEvent e)
        {
            if(e.Kind==CombatEventKind.CastStarted && e.Actor==1)
            {
                var view=Binding(e);
                if(view==null) { note=$"Visual mapping absent for {e.Skill}/{e.Action}"; return; }
                var clip=view.clip?visuals.Profile.clips.FirstOrDefault(c=>c.clip==view.clip):null;
                if(clip!=null){visuals.Play(clip,true);actionUntil=e.Time+Simulation.Skills[e.Skill].stiff;}
                visuals.PlayAudio(view.castAudio);
                visuals.PlayAudio(view.voiceAudio);
                var target=targets.FirstOrDefault(t=>t.Id==e.Target);
                if(view.castEffects.Length>0) visuals.PreviewCast(view,view.castEffects[0],target?target.transform:null);
                note=$"Cast {e.Skill}/{e.Action}: swing={view.castAudio?.Length??0}, voice={view.voiceAudio?.Length??0}";
                Debug.Log("AL-06 "+note);
            }
            else if(e.Kind==CombatEventKind.DamageApplied)
            {
                note=$"HP event: {e.Amount:0}  {e.Detail}";
                if(e.Actor==1 && e.Amount>0)
                {
                    var victim=targets.FirstOrDefault(t=>t.Id==e.Target);
                    var view=Binding(e);
                    if(victim && view!=null && view.hurtEffects.Length!=0)
                    {
                        var fx=Instantiate(view.hurtEffects[0],victim.transform.position,Quaternion.identity);
                        Destroy(fx,3);
                    }
                    if(visuals.Profile.runtimeImpactAudio) visuals.PreviewStateSound(visuals.Profile.runtimeImpactAudio,0);
                }
                if(e.Target==1 && hero.Alive)
                {
                    visuals.Play(visuals.Profile.clips.FirstOrDefault(c=>c.label=="hit001"),true);
                    visuals.PreviewStateSound(visuals.Profile.receivedHitAudio,0);
                    actionUntil=Math.Max(actionUntil,e.Time+200);
                }
            }
            else if(e.Kind==CombatEventKind.Death)
            {
                if(e.Target==selected)selected=0;
                if(e.Target==1)
                {
                    move=default;destination=null;
                    visuals.Play(visuals.Profile.clips.FirstOrDefault(c=>c.label=="die001"),true);
                    visuals.PreviewStateSound(visuals.Profile.deathAudio,.5f);
                }
                else
                {
                    var target=targets.FirstOrDefault(t=>t.Id==e.Target);
                    if(target){target.GetComponent<Collider>().enabled=false;target.GetComponent<Renderer>().enabled=false;}
                }
            }
            else if(e.Kind==CombatEventKind.CommandRejected)note=e.Detail;
        }

        void OnGUI()
        {
            if(hero==null)return;
            float scale=Mathf.Max(.55f,Mathf.Min(Screen.width/1280f,Screen.height/680f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            Rect safe=Screen.safeArea;
            GUILayout.BeginArea(new Rect((safe.xMin+safe.width*.33f)/scale,(Screen.height-safe.yMax+8)/scale,470,360));
            GUILayout.Label($"AL-06 | HP {hero.Hp:0}/{hero.MaxHp:0}  MP {hero.Mp:0}/{hero.MaxMp:0}  Rank {basicRank}");
            GUILayout.Label(note);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Reset arena"))ResetSimulation(classId);
            if(GUILayout.Button("Revive")) {Simulation.Revive(1); visuals.PlayNamed("idle");}
            if(GUILayout.Button("Rank +")){basicRank=basicRank%3+1;ResetSimulation(classId);}
            if(GUILayout.Button("Events"))showLog=!showLog;
            GUILayout.EndHorizontal();
            if(showLog)
                foreach(var e in Simulation.Events.Where(x=>x.Kind!=CombatEventKind.Rng).TakeLast(10))
                    GUILayout.Label($"{e.Time} {e.Kind} {e.Actor}>{e.Target} {e.Skill}/{e.Effect} {e.Amount:0}");
            GUILayout.EndArea();
        }
    }
}
