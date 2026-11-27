#!/usr/bin/env python3
"""Coast import dry-run (default). Copy only with --execute-copy (owner, later cycle)."""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import shutil
from datetime import datetime
from pathlib import Path

DEFAULT_MANIFEST = Path(r"C:\LunexMMORPG\docs\handoff\AL-03-COAST-IMPORT-MANIFEST.csv")
DEFAULT_PROJECT = Path(r"C:\LunexMMORPG")
DEFAULT_REPORT = Path(r"C:\LunexMMORPG\Tools\AL-08-Prep\last-dry-run.json")


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--manifest", type=Path, default=DEFAULT_MANIFEST)
    ap.add_argument("--project-root", type=Path, default=DEFAULT_PROJECT)
    ap.add_argument("--report", type=Path, default=DEFAULT_REPORT)
    ap.add_argument("--execute-copy", action="store_true", help="Actually copy files (NOT default)")
    args = ap.parse_args()

    rows = list(csv.DictReader(args.manifest.open(encoding="utf-8-sig", newline="")))
    ready, missing, skip = [], [], []
    total = 0
    for r in rows:
        if r.get("status") != "resolved":
            skip.append({"guid": r.get("guid"), "reason": f"status_{r.get('status')}", "adaptation": r.get("adaptation")})
            continue
        dest_rel = (r.get("destination_path") or "").strip()
        if r.get("adaptation") == "do_not_import" or not dest_rel:
            skip.append({"guid": r.get("guid"), "reason": "do_not_import_or_empty_dest", "source": r.get("source_path")})
            continue
        src = Path(r.get("source_path") or "")
        if not src.exists():
            missing.append({"guid": r.get("guid"), "source": str(src), "dest": dest_rel})
            continue
        digest = sha256(src)
        expected = (r.get("sha256") or "").lower()
        sha_ok = (not expected) or expected == digest
        dest = args.project_root / dest_rel
        item = {
            "guid": r.get("guid"),
            "source": str(src),
            "dest": str(dest),
            "bytes": src.stat().st_size,
            "sha256": digest,
            "sha_match": sha_ok,
            "import_order": int(r.get("import_order") or 0),
            "meta_policy": r.get("meta_policy"),
        }
        ready.append(item)
        total += item["bytes"]
        if args.execute_copy:
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(src, dest)
            meta = Path(str(src) + ".meta")
            if meta.exists() and r.get("meta_policy") == "copy_source_meta_preserve_guid":
                shutil.copy2(meta, Path(str(dest) + ".meta"))

    ready_sorted = sorted(ready, key=lambda x: x["import_order"])
    report = {
        "generated": datetime.now().isoformat(timespec="seconds"),
        "dry_run": not args.execute_copy,
        "manifest": str(args.manifest),
        "ready_count": len(ready),
        "missing_count": len(missing),
        "skip_count": len(skip),
        "ready_bytes": total,
        "ready_bytes_mb": round(total / (1024 * 1024), 2),
        "sha_mismatch": sum(1 for x in ready if not x["sha_match"]),
        "missing": missing,
        "skip_sample": skip[:30],
        "ready_sample": ready_sorted[:20],
    }
    args.report.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(
        f"Ready={report['ready_count']} Missing={report['missing_count']} Skip={report['skip_count']} "
        f"BytesMB={report['ready_bytes_mb']} ShaMismatch={report['sha_mismatch']} dry_run={report['dry_run']}"
    )
    print(f"Report: {args.report}")


if __name__ == "__main__":
    main()
