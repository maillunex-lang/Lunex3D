using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lunex.AL05
{
    [Serializable]
    public sealed class SkillEntry
    {
        public int id;
        public int classId;
        public string name;
        public string condition;
        public string family;
        public bool passive;
        public bool hotbar;
        public Sprite icon;
    }

    public sealed class SkillCatalog : ScriptableObject
    {
        public SkillEntry[] entries;
        public static readonly string[] ClassNames = { "Маг", "Лучник", "Воин", "Ассасин" };

        public List<SkillEntry> ForClass(int classId)
        {
            var result = new List<SkillEntry>();
            foreach (SkillEntry entry in entries)
                if (entry.classId == classId) result.Add(entry);
            return result;
        }
    }
}
