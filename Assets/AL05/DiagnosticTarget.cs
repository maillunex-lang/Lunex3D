using UnityEngine;

namespace Lunex.AL05
{
    public sealed class DiagnosticTarget : WorldTargetView
    {
        [SerializeField] int id;
        [SerializeField] string displayName;
        [SerializeField] int hitPoints = 100;
        public override int Id => id;
        public string DisplayName => displayName;
        public int HitPoints => hitPoints;
        public override bool Available => isActiveAndEnabled && hitPoints > 0;

        public void Bind(int stableId, string name)
        {
            id = stableId;
            displayName = name;
        }
    }
}
