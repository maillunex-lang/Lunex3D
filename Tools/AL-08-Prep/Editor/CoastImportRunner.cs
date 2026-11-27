#if UNITY_EDITOR
// Prepared for Assets/AL08/Editor — not compiled from Tools/.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lunex.AL08.EditorImport
{
    public static class CoastImportRunner
    {
        public const string DefaultManifest = @"C:\LunexMMORPG\docs\handoff\AL-03-COAST-IMPORT-MANIFEST.csv";
        public const string DefaultRecovery = @"C:\LunexMMORPG\docs\handoff\AL-03-COAST-RECOVERY.json";
        public const string PackageJson = @"C:\LunexMMORPG\docs\handoff\AL-08-IMPORT-PACKAGE.json";
        public const string OriginalRoot = "Assets/AL08/Original";
        public const string GeneratedRoot = "Assets/AL08/Generated";
        public const string ScenesRoot = "Assets/AL08/Scenes";

        public static ImportReport Run(bool dryRun, string manifestPath = null)
        {
            var report = new ImportReport { dryRun = dryRun };
            manifestPath = string.IsNullOrEmpty(manifestPath) ? DefaultManifest : manifestPath;
            if (!File.Exists(manifestPath))
            {
                report.messages.Add("Manifest missing: " + manifestPath);
                return report;
            }

            var rows = ReadManifest(manifestPath);
            report.messages.Add($"Manifest rows={rows.Count}");

            // GUID conflict detection against current project metas under Assets/AL08 and whole Assets.
            var projectGuids = IndexProjectGuids();
            foreach (var row in rows.Where(r => r.status == "resolved" && !string.IsNullOrEmpty(r.destination_path)))
            {
                if (string.IsNullOrEmpty(row.guid)) continue;
                if (projectGuids.TryGetValue(row.guid, out var existing) &&
                    !PathsEqual(existing, row.destination_path))
                {
                    // Allow same GUID only if destination already owns it.
                    if (!existing.Replace('\\', '/').EndsWith(row.destination_path.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase) &&
                        !File.Exists(Path.Combine(Directory.GetCurrentDirectory(), row.destination_path)))
                    {
                        report.conflicts++;
                        report.guidConflicts.Add($"{row.guid} already used by {existing}; refusing overwrite for {row.destination_path}");
                    }
                }
            }

            foreach (var row in rows.OrderBy(r => ParseInt(r.import_order)))
            {
                if (row.status != "resolved")
                {
                    report.skipped++;
                    if (row.status == "unresolved")
                        report.missingGuids.Add(row.guid);
                    continue;
                }
                if (row.adaptation == "do_not_import" || string.IsNullOrEmpty(row.destination_path))
                {
                    report.skipped++;
                    continue;
                }
                if (!File.Exists(row.source_path))
                {
                    report.missingDeps++;
                    report.messages.Add("Missing source: " + row.source_path);
                    continue;
                }

                var actualSha = Sha256(row.source_path);
                if (!string.IsNullOrEmpty(row.sha256) &&
                    !string.Equals(row.sha256, actualSha, StringComparison.OrdinalIgnoreCase))
                {
                    report.shaMismatch++;
                    report.messages.Add($"SHA mismatch {row.guid}: expected {row.sha256} got {actualSha}");
                    continue;
                }

                var destFull = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), row.destination_path));
                if (File.Exists(destFull))
                {
                    // idempotent: skip identical; never overwrite foreign content with different hash
                    var destSha = Sha256(destFull);
                    if (string.Equals(destSha, actualSha, StringComparison.OrdinalIgnoreCase))
                    {
                        report.skipped++;
                        continue;
                    }
                    report.conflicts++;
                    report.messages.Add("Refusing overwrite different file: " + row.destination_path);
                    continue;
                }

                if (dryRun)
                {
                    report.copied++; // counted as would-copy
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destFull) ?? OriginalRoot);
                File.Copy(row.source_path, destFull, false);
                var metaSrc = row.source_path + ".meta";
                if (File.Exists(metaSrc) && row.meta_policy == "copy_source_meta_preserve_guid")
                    File.Copy(metaSrc, destFull + ".meta", false);
                report.copied++;
            }

            if (!dryRun)
                AssetDatabase.Refresh();

            report.messages.Add(dryRun
                ? "DRY-RUN complete — no files written into Assets."
                : "EXECUTE complete — review ImportReport and missing GUIDs.");
            var reportPath = Path.Combine("Assets/AL08/Generated", dryRun ? "last-dry-run-report.json" : "last-import-report.json");
            // Report path only valid after folders exist; also write under Tools for safety.
            try
            {
                var toolsReport = @"C:\LunexMMORPG\Tools\AL-08-Prep\last-editor-import-report.json";
                File.WriteAllText(toolsReport, JsonUtility.ToJson(report, true), Encoding.UTF8);
                report.messages.Add("Wrote " + toolsReport);
            }
            catch (Exception ex)
            {
                report.messages.Add("Report write failed: " + ex.Message);
            }
            return report;
        }

        public static List<ImportManifestRow> ReadManifest(string path)
        {
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0) return new List<ImportManifestRow>();
            var header = SplitCsv(lines[0]);
            var list = new List<ImportManifestRow>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                var cols = SplitCsv(lines[i]);
                string G(string name)
                {
                    int idx = Array.IndexOf(header, name);
                    return idx >= 0 && idx < cols.Length ? cols[idx] : "";
                }
                list.Add(new ImportManifestRow
                {
                    guid = G("guid"),
                    source_path = G("source_path"),
                    destination_path = G("destination_path"),
                    sha256 = G("sha256"),
                    bytes = G("bytes"),
                    asset_type = G("asset_type"),
                    required = G("required"),
                    status = G("status"),
                    import_order = G("import_order"),
                    needs_adaptation = G("needs_adaptation"),
                    adaptation = G("adaptation"),
                    meta_policy = G("meta_policy"),
                    parent_guid = G("parent_guid"),
                    dependencies_child_guids = G("dependencies_child_guids"),
                    notes = G("notes"),
                });
            }
            return list;
        }

        static string[] SplitCsv(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool inQ = false;
            foreach (var ch in line)
            {
                if (ch == '"') { inQ = !inQ; continue; }
                if (ch == ',' && !inQ) { list.Add(cur.ToString()); cur.Clear(); continue; }
                cur.Append(ch);
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }

        static Dictionary<string, string> IndexProjectGuids()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var assets = Path.Combine(Directory.GetCurrentDirectory(), "Assets");
            if (!Directory.Exists(assets)) return map;
            foreach (var meta in Directory.EnumerateFiles(assets, "*.meta", SearchOption.AllDirectories))
            {
                try
                {
                    foreach (var line in File.ReadLines(meta))
                    {
                        if (line.StartsWith("guid:", StringComparison.OrdinalIgnoreCase))
                        {
                            var g = line.Substring(5).Trim();
                            var asset = meta.Substring(0, meta.Length - 5);
                            var rel = asset.Replace('\\', '/');
                            var idx = rel.IndexOf("Assets/", StringComparison.OrdinalIgnoreCase);
                            if (idx >= 0) rel = rel.Substring(idx);
                            if (!map.ContainsKey(g)) map[g] = rel;
                            break;
                        }
                    }
                }
                catch { }
            }
            return map;
        }

        static bool PathsEqual(string a, string b)
        {
            return string.Equals(a.Replace('\\', '/'), b.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }

        static int ParseInt(string s)
        {
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v);
            return v;
        }

        public static string Sha256(string path)
        {
            using var fs = File.OpenRead(path);
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(fs);
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
#endif
