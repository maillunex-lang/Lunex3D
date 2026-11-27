using Lunex.AL05;
using UnityEngine;

namespace Lunex.AL06
{
    public sealed class ArenaTarget : WorldTargetView
    {
        [SerializeField] int stableId=2, level=20;
        [SerializeField] string title="Training target";
        [SerializeField] float hp=850, defence=20, dodge=10, parry=.12f, block=15;
        public override int Id => stableId;
        public override bool Available => State!=null && State.Alive;
        public CombatantState State { get; private set; }
        public void Configure(int id,string label,float maxHp,float armor)
        { stableId=id; title=label; hp=maxHp; defence=armor; }
        public CombatantState ResetState()
        {
            State=new CombatantState { Id=stableId,Team=2,Name=title,Level=level,Monster=true,Hp=hp,MaxHp=hp,
                Defence=defence,Dodge=dodge,Parry=parry,ParryValue=block,Position=ArenaDriver.Planar(transform.position) };
            return State;
        }
    }
}
