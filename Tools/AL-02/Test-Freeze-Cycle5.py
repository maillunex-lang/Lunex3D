"""Read-only first-commit preflight. Pass explicit freeze confirmation to sample a digest."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import runpy
import subprocess
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]


def git(*args, checked=True):
    env = {**os.environ, 'GIT_OPTIONAL_LOCKS':'0'}
    for key in ('GIT_INDEX_FILE','GIT_DIR','GIT_WORK_TREE'):
        env.pop(key,None)
    return subprocess.run(['git','--no-optional-locks',*args],cwd=ROOT,env=env,capture_output=True,check=checked)


def main():
    p=argparse.ArgumentParser()
    p.add_argument('--writers-paused',action='store_true')
    p.add_argument('--expected-tree')
    p.add_argument('--expected-manifest')
    opts=p.parse_args()
    if git('symbolic-ref','--short','HEAD').stdout.strip()!=b'main':
        raise SystemExit('Expected unborn main')
    if git('rev-parse','--verify','HEAD',checked=False).returncode==0 or git('ls-files','--stage','-z').stdout or git('remote').stdout:
        raise SystemExit('Expected no HEAD, staged files or remote')
    if not opts.writers_paused:
        print(json.dumps({'status':'awaiting_explicit_writer_pause','mode':'read_only_dry_run'}))
        return
    if any(k in os.environ for k in ('GIT_INDEX_FILE','GIT_DIR','GIT_WORK_TREE')):
        raise SystemExit('Remove alternate Git environment before verifying snapshot')
    snapshot=runpy.run_path(str(HERE/'Test-CommitSnapshot.py'))['snapshot']
    # Sample twice from the actual Git selection. The owner pause is a separate prerequisite.
    first=snapshot()
    time.sleep(2)
    second=snapshot()
    if first!=second:
        raise SystemExit('Git candidate paths or content changed during freeze preflight')
    manifest=ROOT/'docs/handoff/AL-02-CYCLE5-MANIFEST-PREVIEW.csv'
    digest=hashlib.sha256(manifest.read_bytes()).hexdigest()
    for expected,actual in ((opts.expected_tree,second[2]),(opts.expected_manifest,digest)):
        if expected and expected.lower()!=actual:
            raise SystemExit('Approved digest does not match current bytes')
    output=subprocess.check_output([sys.executable,'-X','utf8','-B',str(HERE/'Audit-Repository.py')],cwd=ROOT)
    totals=json.loads(output.decode().splitlines()[0])
    blocking={'read_error','missing_file_meta','missing_folder_meta','orphan_meta','missing_or_invalid_guid','duplicate_guid','potential_secret','sensitive_filename','reparse_point','symlink','asset_changed_during_scan'}
    flags={f:n for f,n in totals['issues'].items() if f in blocking}
    if snapshot()!=second or hashlib.sha256(manifest.read_bytes()).hexdigest()!=digest:
        raise SystemExit('Tree or manifest changed during audit')
    print(json.dumps({'mode':'read_only_dry_run','files':second[0],'bytes':second[1],'tree_sha256':second[2],'manifest_sha256':digest,'blockers':flags,'guid_review_required':totals['issues'].get('unresolved_guid_candidate',0)}))
    if flags:
        sys.exit(2)


if __name__=='__main__':
    main()
