using UnityEngine;

namespace Lunex.AL05
{
    public abstract class WorldTargetView : MonoBehaviour
    {
        public abstract int Id { get; }
        public abstract bool Available { get; }
    }
}
