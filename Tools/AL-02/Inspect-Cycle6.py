"""AL-02 freeze evidence. Run on Windows. Writes only Cycle 6 handoff outputs."""
import csv
from collections import Counter, defaultdict, deque
from datetime import datetime, timezone
import hashlib
import io
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time

ROOT = Path(__file__).resolve().parents[2]
H = ROOT/'docs/handoff'
PREFIX = 'AL-02-CYCLE6-'
REPORTS = [PREFIX+n for n in ('WORK.md','FINAL-MANIFEST.csv','GUID-REACHABILITY.csv','COMMIT-FILES.txt','PACKAGES-DIFF.md','STABILITY.json')]
GUID = re.compile(rb'\bguid:\s*([0-9a-f]{32})\b',re.I)
OWNER = re.compile(rb'^guid:\s*([0-9a-f]{32})\s*$',re.M|re.I)
SERIALIZED = {'.unity','.asset','.prefab','.mat','.controller','.overridecontroller','.anim','.playable','.meta','.spriteatlas','.shadergraph','.shadersubgraph','.guiskin','.terrainlayer'}
BUILTIN = {b'0'*32,*[b'0'*16+x+b'0'*15 for x in (b'd',b'e',b'f')]}


def git(*args, check=True):
    return subprocess.run(['git','--no-optional-locks',*args],cwd=ROOT,check=check,capture_output=True)


def paths():
    return {p for p in git('ls-files','-z','--cached','--others','--exclude-standard').stdout.decode().split('\0') if p}


def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def table(name, directory=H):
    with (directory/name).open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))


def publish(name,data):
    p=H/name
    p.write_bytes(data)
    assert p.read_bytes()==data


def csvout(name,rows):
    b=io.StringIO(newline='')
    w=csv.DictWriter(b,fieldnames=list(rows[0]))
    w.writeheader()
    w.writerows(rows)
    raw=b.getvalue()
    assert len(list(csv.DictReader(io.StringIO(raw,newline=''))))==len(rows)
    publish(PREFIX+name,raw.encode('utf-8-sig'))


def running():
    ps = ('Get-Process Unity,UnityShaderCompiler,Unity.ILPP.Runner,bee_backend,il2cpp,'
          'UnityPackageManager,gradle,aapt2 -ErrorAction SilentlyContinue | Select-Object Id,ProcessName | ConvertTo-Json -Compress')
    query=subprocess.run(['powershell.exe','-NoProfile','-Command',ps],capture_output=True,text=True)
    if query.returncode and query.stderr.strip():
        raise RuntimeError('PowerShell process inventory failed')
    locks=[str(p) for p in ('Temp/UnityLockfile','.git/index.lock') if (ROOT/p).exists()]
    return {'processes':json.loads(query.stdout) if query.stdout.strip() else [],'locks':locks}


def snapshot():
    start=datetime.now(timezone.utc).isoformat()
    selected=paths()
    entries={}
    errors={}
    for n in sorted(selected):
        f=ROOT/n
        try:
            initial=f.lstat()
            if getattr(initial,'st_file_attributes',0)&1024 or not f.resolve().is_relative_to(ROOT):
                raise OSError('external path or reparse point')
            digest=sha(f)
            final=f.lstat()
            if (initial.st_size,initial.st_mtime_ns)!=(final.st_size,final.st_mtime_ns):
                errors[n]='changed while hashing'
            entries[n]={'bytes':final.st_size,'sha256':digest}
        except OSError as e:
            errors[n]=str(e)
    for n in selected^paths():
        errors[n]='candidate set changed while hashing'
    return {'started_utc':start,'ended_utc':datetime.now(timezone.utc).isoformat(),'entries':entries,'errors':errors}


def refs(raw):
    return {g.decode().lower() for g in GUID.findall(raw) if g.lower() not in BUILTIN}


def reachability(candidates,findings,lock):
    documents={}
    owners=defaultdict(list)
    for name in sorted(candidates):
        p=ROOT/name
        if (name.startswith(('Assets/','ProjectSettings/')) and p.suffix.lower() in SERIALIZED):
            try: raw=p.read_bytes()
            except OSError:continue
            documents[name]=raw
            if name.endswith('.meta'):
                key=OWNER.search(raw)
                if key:owners[key[1].decode().lower()].append(name[:-5])
    packages=defaultdict(list)
    for p in (ROOT/'Library/PackageCache').iterdir():
        data=p/'package.json'
        if not data.is_file():continue
        j=json.loads(data.read_text('utf-8-sig'))
        if lock.get(j.get('name'),{}).get('version')!=j.get('version'):continue
        for f in p.rglob('*.meta'):
            try:m=OWNER.search(f.read_bytes())
            except OSError:continue
            if m:packages[m[1].decode().lower()].append(str(f.relative_to(p)))
    roots=sorted(n for n in documents if n.endswith('.unity') and '/Original/' not in n)
    origin={}
    q=deque(roots+[n for n in documents if n in ('ProjectSettings/QualitySettings.asset','ProjectSettings/GraphicsSettings.asset')])
    for n in q:origin[n]=n
    allrefs=defaultdict(set)
    for n,raw in documents.items():
        for g in refs(OWNER.sub(b'',raw) if n.endswith('.meta') else raw):allrefs[g].add(n)
    while q:
        n=q.popleft()
        for g in refs(OWNER.sub(b'',documents.get(n,b'')) if n.endswith('.meta') else documents.get(n,b'')):
            for target in owners.get(g,[]):
                for p in (target,target+'.meta'):
                    if p not in origin and p in documents:
                        origin[p]=origin[n]
                        q.append(p)
    old={r['guid']:r for r in table('AL-02-CYCLE5-GUID-RESOLUTION.csv') if int(r['current_reference_count'])}
    current={g for g in allrefs if g not in owners and g not in packages}
    current.update(detail for kind,path,detail in findings if kind=='unresolved_guid_candidate')
    rows=[]
    for g in sorted(current|old.keys()):
        ref=allrefs[g]
        hit=sorted(n for n in ref if n in origin)
        archives=sorted(n for n in ref if '/Original/' in n)
        script=[n for n in ref if re.search(rb'm_Script:\s*\{[^{}\r\n]*guid:\s*'+g.encode(),documents[n],re.I)]
        source=old.get(g,{}).get('source_owners','')
        if owners.get(g) or packages.get(g) or not ref:
            state='resolved_or_reference_absent'
        elif hit and script:
            state='reachable_missing_script_review'
        elif hit:
            state='reachable_resource_review'
        elif ref and set(archives)==ref:
            state='archive_only_in_static_graph'
        else:
            state='outside_static_gameplay_graph'
        restoration=('Review exact resource or replacement; do not add legacy scripts' if hit and not script else
                     'Review surviving serialized component and approved replacement' if hit else
                     'No restoration needed to traverse current static roots; review before any future use')
        rows.append(dict(guid=g,cycle5_candidate=g in old,state=state,reference_count=len(ref),referencing_paths=' | '.join(sorted(ref)),reachable_references=' | '.join(hit),root_examples=' | '.join(sorted({origin[n] for n in hit})),archive_references=' | '.join(archives),missing_script_refs=' | '.join(sorted(script)),old_script_owner=bool(re.search(r'\.cs(?:\s*\||$)',source,re.I)),known_source_owner=source,local_or_package_owner=' | '.join(owners.get(g,[])+packages.get(g,[])),resource_action=restoration,build_blocker='open_until_disposition' if hit and state.startswith('reachable_') else 'not_demonstrated_by_static_graph'))
    return rows,roots


def manifest(candidates):
    old={r['project_path']:r for r in table('AL-02-CYCLE5-MANIFEST-PREVIEW.csv')}
    prior={r['project_path']:r for r in table('Asset-Manifest.csv',ROOT/'Tools/AL-02')}
    assetfiles={n for n in candidates if n.startswith('Assets/') and not n.endswith('.meta')}
    folders={n[:-5] for n in candidates if n.startswith('Assets/') and n.endswith('.meta') and (ROOT/n[:-5]).is_dir()}
    prep={n for n in candidates if n.startswith(('Tools/AL-08-Prep/','docs/handoff/AL-08-'))}
    docs={n for n in candidates if n.startswith('docs/handoff/AL-06-') and n.endswith(('.json','.csv'))}
    rows=[]
    for n in sorted(assetfiles|folders|prep|docs):
        f=ROOT/n
        is_dir=n in folders
        p=old.get(n,{})
        base=prior.get(n,{})
        meta=ROOT/(n+'.meta')
        digest=hashlib.sha256(b'').hexdigest() if is_dir else sha(f)
        mh=sha(meta) if meta.is_file() else ''
        g=OWNER.search(meta.read_bytes()) if mh else None
        source=p.get('source_path','')
        origin=p.get('provenance','directory' if is_dir else 'project_created')
        if n.startswith('Assets/AL04/Original/') and not p and not is_dir:
            origin='origin_unverified'
        recorded=base.get('sha256') or p.get('recorded_project_sha256','')
        state=('new_candidate_baseline_owner_C5' if n=='Assets/Settings/Mobile_RPAsset.asset' else
               'needs_provenance_review' if origin=='origin_unverified' else
               'diff_since_prior_observation' if p.get('sha256') and p['sha256']!=digest else 'observed')
        rows.append(dict(project_path=n,source_path=source,guid=g[1].decode() if g else '',sha256=digest,meta_sha256=mh,bytes=0 if is_dir else f.stat().st_size,type='directory' if is_dir else f.suffix.lower().lstrip('.'),provenance=origin,state=state,approved_or_import_sha256=recorded,approved_meta_sha256=base.get('meta_sha256') or p.get('recorded_meta_sha256',''),cycle5_observed_sha256=p.get('sha256',''),cycle5_observed_meta_sha256=p.get('meta_sha256',''),source_sha256=p.get('source_sha256',''),source_meta_sha256=p.get('source_meta_sha256',''),evidence=p.get('evidence','Current serialized project / documented preparation input'),recovery=p.get('recovery_method','Approved checkout with paired .meta when applicable')))
    return rows


def main():
    before=running()
    first=snapshot()
    time.sleep(30)
    second=snapshot()
    after=running()
    changed=sorted(n for n in first['entries'].keys()|second['entries'].keys() if first['entries'].get(n)!=second['entries'].get(n))
    print('SNAPSHOTS',len(first['entries']),len(second['entries']),changed,before,after,flush=True)
    raw=subprocess.check_output([sys.executable,'-X','utf8','-B',str(ROOT/'Tools/AL-02/Audit-Repository.py')],cwd=ROOT)
    lines=raw.decode('utf-8-sig').splitlines()
    audit=json.loads(lines[0])
    findings=[json.loads(line) for line in lines[1:]]
    # Evidence output is restricted to path/type/line. Regex matches never emit values.
    lock=json.loads((ROOT/'Packages/packages-lock.json').read_text('utf-8-sig'))['dependencies']
    candidates=set(second['entries'])
    guids,roots=reachability(candidates,findings,lock)
    materials=manifest(candidates)
    last=snapshot()
    after_audit=running()
    later=sorted(n for n in last['entries'].keys()|second['entries'].keys() if last['entries'].get(n)!=second['entries'].get(n))
    archived_apks={
      'AL-01':(40365069,'1a03a9234260d7386b02bccceb37e46f281cda65a261fb78080080cc61208fae'),
      'AL-04':(59924929,'e0c979879f91aab4035e0fad5846d1ca2c3b10c07e9144bc94902daacc500ede'),
      'AL-04-C4':(61082693,'99267cccb33cd6e62cc54290a8373dee9044e72d923d7b9e770e2731567bce68'),
      'AL-05':(41124491,'b21acd62e502f95acb94c31454c431f8a98a9644697540549483172eff2c3ba6'),
      'AL-06-C5':(60810979,'e1db9f18260d4256f4480fcde2b28b9ec00238910f80313d7ca9e1d6dae1234b')}
    apks={}
    for k,expected in archived_apks.items():
        f=ROOT/f'Builds/{k}/Lunex-{k}.apk'
        observed=(f.stat().st_size,sha(f)) if f.is_file() else (0,'')
        apks[k]={'bytes':observed[0],'sha256':observed[1],'matches':observed==expected}
    accepted_roots={'Assets','Packages','ProjectSettings','Tools','docs'}
    accepted_top={'.gitignore','.gitattributes','AGENTS.md','CHANGELOG.md','CODEX-START.md','README.md','tasks.json'}
    denied=[]
    for n in candidates:
        part=n.split('/')
        if (len(part)==1 and n not in accepted_top or len(part)>1 and part[0] not in accepted_roots
            or re.search(r'(?i)(?:^|/)(?:Library|Temp|Logs|UserSettings|Builds|obj|cache|__pycache__|\.git)(?:/|$)|\.(?:apk|aab|apks|tmp|tem[p]?|jks|keystore|pem|key|pfx|p12)$',n)):
            denied.append(n)
    state={'idle_samples':[before,after,after_audit],'first':first,'second':second,'post_audit':last,'changes_between_samples':changed,'changes_during_audit':later,'requested_interval_seconds':30,'snapshot_matches':not changed and not later and not (first['errors'] or second['errors'] or last['errors']),'audit':audit,'findings':findings,'scene_roots':roots,'apk_checks':apks,'unapproved_git_paths':sorted(denied),'git':{'branch':git('symbolic-ref','--short','HEAD').stdout.decode().strip(),'has_head':git('rev-parse','--verify','HEAD',check=False).returncode==0,'index_entries':len(git('ls-files','--stage','-z').stdout.split(b'\0'))-1,'remote_count':len(git('remote').stdout.splitlines())},'free_bytes':shutil.disk_usage(ROOT).free}
    csvout('FINAL-MANIFEST.csv',materials)
    csvout('GUID-REACHABILITY.csv',guids)
    proposed=sorted((candidates-set(denied))|{f'docs/handoff/{name}' for name in REPORTS})
    publish(PREFIX+'COMMIT-FILES.txt',('\n'.join(proposed)+'\n').encode())
    publish(PREFIX+'STABILITY.json',(json.dumps(state,ensure_ascii=False,indent=2)+'\n').encode())
    print('DONE',len(materials),len(guids),len(proposed),dict(Counter(r['state'] for r in guids)),state['snapshot_matches'],len(denied),audit['issues'],flush=True)


if __name__=='__main__':
    main()
