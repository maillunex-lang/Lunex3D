"""Produce Cycle 5 observations. Read-only unless --write is supplied."""
import argparse
from collections import Counter, defaultdict
import csv
import hashlib
import io
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
H = ROOT / 'docs/handoff'
SOURCE = Path('C:/Source/Darklord-Final/Client/Assets')
SOURCE_ROOTS = (SOURCE, Path('C:/Source/Resources'))
GUID = re.compile(rb'^guid:\s*([0-9a-f]{32})\s*$', re.M | re.I)
SCOPES = {'AL04':'AL-04','AL05':'AL-05','Diagnostics':'AL-01','Settings':'AL-01/AL-05'}


def table(path):
    with path.open(encoding='utf-8-sig', newline='') as stream:
        return list(csv.DictReader(stream))


def sha(path):
    try:
        with path.open('rb') as stream:
            return hashlib.file_digest(stream, 'sha256').hexdigest()
    except OSError:
        return ''


def guid(path):
    try:
        m = GUID.search(path.read_bytes())
        return m[1].decode().lower() if m else ''
    except OSError:
        return ''


def stamp(path):
    try:
        s = path.lstat()
        return s.st_size, s.st_mtime_ns
    except OSError:
        return None


def git(*args):
    return subprocess.check_output(['git','--no-optional-locks',*args], cwd=ROOT)


def fs_snapshot():
    candidates = git('ls-files','-z','--cached','--others','--exclude-standard').decode().split('\0')
    return {n:stamp(ROOT/n) for n in set(candidates) if n}


def source_owners(wanted):
    matches = defaultdict(list)
    errors = 0
    examined = 0
    for base in SOURCE_ROOTS:
        for directory, dirs, names in os.walk(base):
            dirs[:] = [n for n in dirs if not (Path(directory,n).is_symlink() or Path(directory,n).is_junction())]
            for name in names:
                if not name.lower().endswith('.meta'):
                    continue
                p = Path(directory,name)
                found = guid(p)
                examined += 1
                if not found:
                    errors += 1
                if found in wanted:
                    matches[found].append(p.with_suffix(''))
    return matches, examined, errors


def encode(fields, rows):
    s = io.StringIO(newline='')
    writer = csv.DictWriter(s, fieldnames=fields)
    writer.writeheader()
    writer.writerows(rows)
    contents = s.getvalue()
    assert len(list(csv.DictReader(io.StringIO(contents,newline='')))) == len(rows)
    return contents.encode('utf-8-sig')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    start = fs_snapshot()
    old = table(H/'AL-02-CYCLE4-AUDIT.csv')
    baseline = {r['project_path']: r for r in table(ROOT/'Tools/AL-02/Asset-Manifest.csv')}
    preview = {r['project_path']: r for r in table(H/'AL-02-MANIFEST-PREVIEW.csv')}
    imported = {r['destination']: r for r in table(H/'AL-04-IMPORTED-ASSETS.csv')}
    imported4 = {r['destination']: r for r in table(H/'AL-04-CYCLE4-IMPORTED-ASSETS.csv')}
    old_refs = defaultdict(set)
    for r in old:
        if r['check']=='unresolved_guid_candidate':
            old_refs[r['detail']].add(r['path'])

    raw = subprocess.check_output([sys.executable,'-X','utf8','-B',str(ROOT/'Tools/AL-02/Audit-Repository.py')],cwd=ROOT)
    lines = raw.decode('utf-8-sig').splitlines()
    stats = json.loads(lines[0])
    findings = [json.loads(x) for x in lines[1:]]
    current_refs = defaultdict(set)
    for kind,path,detail in findings:
        if kind=='unresolved_guid_candidate':
            current_refs[detail].add(path)
    wanted = set(old_refs)|set(current_refs)|{r['guid'] for r in preview.values() if r['provenance']=='unlisted_original'}
    origins, examined, invalid = source_owners(wanted)

    assets = ROOT/'Assets'
    project = defaultdict(list)
    for path in assets.rglob('*.meta'):
        g = guid(path)
        if g and path.with_suffix('').exists():
            project[g].append(path.with_suffix('').relative_to(ROOT).as_posix())
    manifest = []
    legacy_unknown = Counter()
    for scope in sorted(SCOPES):
        base = assets/scope
        for path in sorted({base,*base.rglob('*')}):
            if path.suffix.lower()=='.meta' or path.is_symlink() or path.is_junction():
                continue
            name=path.relative_to(ROOT).as_posix()
            meta=path.with_name(path.name+'.meta')
            is_dir=path.is_dir()
            payload=hashlib.sha256(b'').hexdigest() if is_dir else sha(path)
            g=guid(meta)
            oldrow=baseline.get(name,{})
            prev=preview.get(name,{})
            imp=imported4.get(name) or imported.get(name) or {}
            source=imp.get('source') or oldrow.get('source_path','')
            evidence='C4 import ledger' if name in imported4 else 'AL-04 import ledger' if imp else 'approved baseline' if oldrow else 'project tree'
            candidates=origins.get(g,[])
            if not source and name.startswith('Assets/AL04/Original/'):
                suffix=name.split('Assets/AL04/Original/',1)[1]
                mapped=[SOURCE/suffix,Path('C:/Source/Resources')/suffix.removeprefix('SourceResources/'),*candidates]
                source=next((str(q) for q in mapped if q.is_file() and guid(q.with_name(q.name+'.meta'))==g),'')
                if source:
                    evidence='source GUID and on-disk SHA-256'
                elif payload and mapped[0].is_file() and sha(mapped[0])==payload:
                    source=str(mapped[0])
                    evidence='direct Darklord relative path and identical payload SHA-256; source GUID differs or is absent'
            sp=Path(source) if source else None
            source_hash=sha(sp) if sp and sp.is_file() else ''
            source_meta=sha(sp.with_name(sp.name+'.meta')) if sp else ''
            current_meta=sha(meta)
            recorded_source=imp.get('source_sha256','')
            approved=oldrow.get('sha256','') or imp.get('destination_sha256','')
            if is_dir:
                provenance='directory'
            elif source_hash and source_hash==payload:
                provenance='original'
            elif source_hash:
                provenance='adaptation'
            elif source:
                provenance='source_path_unverified'
            elif '/Original/' in name:
                provenance='origin_unverified'
            elif '/Generated/' in name:
                provenance='project_generated'
            else:
                provenance='project_created'
            tags=[]
            if not payload or not g or not meta.exists():tags.append('unreadable_or_missing')
            if approved and approved.lower()!=payload:tags.append('baseline_diff')
            if oldrow.get('meta_sha256') and oldrow['meta_sha256'].lower()!=current_meta:tags.append('baseline_meta_diff')
            if provenance=='original' and source_meta and source_meta!=current_meta:tags.append('original_payload_meta_diff')
            if recorded_source and recorded_source.lower()!=source_hash:tags.append('source_diff_or_missing')
            if imp and imp['guid'].lower()!=g:tags.append('import_guid_diff')
            if name in imported4:tags.append('C4_import')
            if prev.get('provenance')=='unlisted_original':
                legacy_unknown[provenance]+=1
                tags.append('prior_origin_candidate')
            if name.endswith('Profile.asset') and name.startswith('Assets/AL04/Generated/'):
                tags.append('visual_profile_C4')
            manifest.append(dict(project_path=name,scope='AL-04-C4' if name in imported4 or 'visual_profile_C4' in tags else SCOPES[scope],source_path=source,guid=g,sha256=payload,meta_sha256=current_meta,bytes=0 if is_dir else (stamp(path) or ('',))[0],asset_type='directory' if is_dir else path.suffix.lower().lstrip('.'),provenance=provenance,evidence=evidence,recovery_method='approved checkout with .meta; exact source may be used after comparing hashes' if provenance=='original' else 'approved checkout with .meta',recorded_project_sha256=approved,recorded_meta_sha256=oldrow.get('meta_sha256',''),prior_observed_sha256=prev.get('sha256',''),source_sha256=source_hash,recorded_source_sha256=recorded_source,source_meta_sha256=source_meta,state='|'.join(tags) or 'observed'))
    bypath={r['project_path']:r for r in manifest}
    for name in sorted(set(baseline)|set(imported)|set(imported4)):
        if name not in bypath:
            record=(imported4.get(name) or imported.get(name) or baseline.get(name))
            findings.append(['manifest_path_missing',name,record.get('destination_sha256') or record.get('sha256','')])
    end=fs_snapshot()
    changed={k for k in start.keys()|end.keys() if start.get(k)!=end.get(k)}
    for row in manifest:
        if row['project_path'] in changed or row['project_path']+'.meta' in changed:
            row['state']+='|concurrent_change'
    resolutions=[]
    for g in sorted(set(old_refs)|set(current_refs)):
        cur=current_refs[g]
        if project.get(g):
            status='project_owner_found'
        elif not cur:
            status='no_longer_unresolved_in_current_scan'
        elif origins.get(g):
            status='source_candidate_not_imported'
        else:
            status='unresolved_no_scoped_owner'
        resolutions.append(dict(guid=g,status=status,previous_reference_count=len(old_refs[g]),current_reference_count=len(cur),previous_paths=' | '.join(sorted(old_refs[g])),current_paths=' | '.join(sorted(cur)),project_owners=' | '.join(project.get(g,[])),source_owners=' | '.join(str(x) for x in origins.get(g,[])),next_step='Inspect reachable Unity objects and approve disposition in freeze window' if cur else 'Verify with frozen audit'))
    summary=dict(stats, prior_guid_count=len([a for a in old_refs.values() if a]), current_guid_count=len([a for a in current_refs.values() if a]), old_origins=dict(legacy_unknown), manifest_rows=len(manifest), c4_verified=sum('C4_import' in r['state'] and not any(s in r['state'] for s in ('baseline_diff','source_diff','import_guid_diff','unreadable')) for r in manifest), changed_paths=len(changed), source_meta_examined=examined, source_meta_without_valid_guid=invalid, project_disk_free_bytes=shutil.disk_usage(ROOT).free)
    findings.extend([['concurrent_candidate_change',x,'inventory timestamp/size changed'] for x in sorted(changed)])
    findings.extend([['manifest_review',r['project_path'],r['state']] for r in manifest if re.search('diff|unverified|missing|concurrent',r['state']) or r['provenance']=='origin_unverified'])
    findings.extend([['summary','.',f'{k}={json.dumps(v,ensure_ascii=False)}'] for k,v in summary.items()])
    outcome={'AL-02-CYCLE5-AUDIT.csv':encode(('check','path','detail'),[dict(zip(('check','path','detail'),row)) for row in findings]),'AL-02-CYCLE5-MANIFEST-PREVIEW.csv':encode(list(manifest[0]),manifest),'AL-02-CYCLE5-GUID-RESOLUTION.csv':encode(list(resolutions[0]),resolutions)}
    if args.write:
        for filename, data in outcome.items():
            path=H/filename
            path.write_bytes(data)
            assert path.read_bytes()==data
    print(json.dumps(summary,ensure_ascii=False))


if __name__=='__main__':
    main()
