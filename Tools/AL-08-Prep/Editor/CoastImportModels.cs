#if UNITY_EDITOR
// Prepared for Assets/AL08/Editor — not compiled from Tools/.
using System;
using System.Collections.Generic;

namespace Lunex.AL08.EditorImport
{
    [Serializable]
    public class ImportManifestRow
    {
        public string guid;
        public string source_path;
        public string destination_path;
        public string sha256;
        public string bytes;
        public string asset_type;
        public string required;
        public string status;
        public string import_order;
        public string needs_adaptation;
        public string adaptation;
        public string meta_policy;
        public string parent_guid;
        public string dependencies_child_guids;
        public string notes;
    }

    [Serializable]
    public class CoastObjectRow
    {
        public string object_id;
        public string name;
        public string active;
        public string local_position;
        public string local_rotation;
        public string local_scale;
        public string father_transform_id;
        public string is_root;
        public string mesh_material_guids;
        public string purpose;
    }

    [Serializable]
    public class ImportReport
    {
        public bool dryRun = true;
        public int copied;
        public int skipped;
        public int conflicts;
        public int shaMismatch;
        public int missingDeps;
        public List<string> messages = new List<string>();
        public List<string> missingGuids = new List<string>();
        public List<string> guidConflicts = new List<string>();
    }
}
#endif
