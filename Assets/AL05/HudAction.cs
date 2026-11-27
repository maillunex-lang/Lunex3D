using UnityEngine;

namespace Lunex.AL05
{
    public enum HudActionKind
    {
        Block, Attack, Skill, Target, Auto, Map, Catalog, QuickPage, PrevPage, NextPage,
        SetFirst, Class, RenderScale, ResetCamera, CatalogPrev, CatalogNext, CatalogEntry, JumpToSkillPage
    }

    public sealed class HudAction : MonoBehaviour
    {
        public HudActionKind kind;
        public int index;
    }
}
