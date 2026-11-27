"""Independent Cycle 6 review, no Git staging or Unity execution."""
from pathlib import Path
import collections,csv,hashlib,io,json,re,runpy,subprocess,sys,time
p=Path(__file__).resolve()
x=runpy.run_path(str(p.with_name('Inspect-Cycle6.py')))
globals().update({n:x[n] for n in ('ROOT','H','snapshot','running','sha','table','git','reachability','manifest')})
def load(p):return json.loads(p.read_bytes())
def make_csv(rows):
 b=io.StringIO(newline='');w=csv.DictWriter(b,list(rows[0]));w.writeheader();w.writerows(rows)
 return b.getvalue().encode('utf-8-sig')
prefix='AL-02-CYCLE6-'
names=[prefix+n for n in ('FINAL-REVIEW.md','APPROVED-CANDIDATE.csv','FINAL-COMMIT-FILES.txt','FINAL-STABILITY.json')]
assert not any((H/n).exists() for n in names)
rule=b'/Tools/AL-08-Prep/last-dry-run.json'
ignore=ROOT/'.gitignore'; initial=ignore.read_bytes()
if rule not in initial.splitlines():
 nl=b'\r\n' if b'\r\n' in initial else b'\n'
 ignore.write_bytes(initial+(nl if not initial.endswith(b'\n') else b'')+rule+nl)
assert git('check-ignore','--','Tools/AL-08-Prep/last-dry-run.json').stdout.strip()
old=load(H/(prefix+'STABILITY.json'))['post_audit']['entries']
ledger=table('AL-06-CYCLE6-CHANGED-FILES.csv')
build=load(H/'AL-06-CYCLE6-BUILD.json')
folder=ROOT/'Builds/AL-06-C6-STABLE'
saved_before=load(folder/'before.json')
a=snapshot(); tick=time.monotonic(); idle1=running();time.sleep(31)
interval=time.monotonic()-tick;b=snapshot(); idle2=running()
A=a['entries'];B=b['entries']
differ=sorted(k for k in A.keys()|B.keys() if A.get(k)!=B.get(k))
print('SNAPSHOTS',len(A),len(B),interval,differ,flush=True)
raw=subprocess.check_output([sys.executable,'-X','utf8','-B',str(p.with_name('Audit-Repository.py'))],cwd=ROOT).decode('utf-8-sig').splitlines()
audit=json.loads(raw[0]); findings=[json.loads(z) for z in raw[1:]]
lock=load(ROOT/'Packages/packages-lock.json')['dependencies']
guids,roots=reachability(set(B),findings,lock)
prev={r['guid']:r for r in table(prefix+'GUID-REACHABILITY.csv')}
resolved={r['guid'] for r in table('AL-06-CYCLE6-GUID-RESOLUTION.csv')}
archive={g for g,r in prev.items() if r['state']=='archive_only_in_static_graph'}
actual={r['guid']:r for r in guids if r['reference_count']}
still_reachable=[g for g,r in actual.items() if r['reachable_references']]
retained_closed={g:actual[g]['referencing_paths'] for g in resolved if g in actual}
other_guids=sorted(set(actual)-archive-resolved)
checks=[]
for r in ledger:
 n=r['path'];f=ROOT/n
 prior=saved_before.get(n); earlier=old.get(n,{}).get('sha256')
 if isinstance(prior,dict):prior=prior.get('sha256')
 observed=sha(f) if f.is_file() else ''
 checks.append(dict(path=n,status=r['status'],matches_after=observed.lower()==r['sha256_after'].lower(),matches_before=(not r['sha256_before'] and prior is None) or str(prior).lower()==r['sha256_before'].lower(),matches_independent_before=None if not earlier else earlier.lower()==r['sha256_before'].lower(),observed_sha256=observed))
ledger_map={r['path']:r for r in ledger}
gamecode=[n for n in old if (n.startswith(('Assets/AL04/','Assets/AL05/','Assets/AL06/')) and '/Editor/' not in n and (n.endswith('.cs') or n.startswith('Assets/AL05/') or n.endswith(('.wav','.mp3','.ogg','Profile.asset')) or n.startswith('Assets/AL06/')))]
gamechanges=sorted(n for n in gamecode if old[n]!=B.get(n))
protected_diff=sorted(n for n in old.keys()|B.keys() if n.startswith(('Assets/','Packages/','ProjectSettings/')) and old.get(n)!=B.get(n) and n not in ledger_map)
expected={**build['previous_apks'],str(Path(build['apk']).relative_to(ROOT).as_posix()):'B3716F959CB77231D00B24D0F06535223AB5710D4967ED1782B4B5B99096CF5F'}
apks={n:dict(bytes=(ROOT/n).stat().st_size,sha256=sha(ROOT/n)) for n in expected}
bad_apks=[n for n,q in apks.items() if q['sha256'].upper()!=expected[n] or n.endswith('STABLE.apk') and q['bytes']!=61560984]
manifest_versions=load(ROOT/'Packages/manifest.json')['dependencies']
wanted={'com.unity.render-pipelines.'+n:v for n,v in [('universal','17.3.0'),('core','17.3.0'),('universal-config','17.0.3')]}
wanted['com.unity.shadergraph']='17.3.0'
edges=[(n,k) for n,z in lock.items() for k in z['dependencies'] if k not in lock]
cached={}
for f in (ROOT/'Library/PackageCache').glob('*/package.json'):
 if not f.parent.name.startswith(tuple(wanted)):continue
 z=load(f);name=z.get('name')
 if name in wanted:cached[name]=z.get('version')==wanted[name] and z.get('dependencies',{})==lock[name]['dependencies']
m=manifest(set(B))
historic={r['project_path']:r for r in table(prefix+'FINAL-MANIFEST.csv')}
for r in m:
 n=r['project_path']; earlier=historic.get(n,{})
 if n in historic:
  for key in ('provenance','evidence','recovery','source_path','source_sha256','source_meta_sha256'):
   r[key]=earlier[key]
 r['pre_stabilization_sha256']=earlier.get('sha256','')
 r['pre_stabilization_meta_sha256']=earlier.get('meta_sha256','')
 if n in ledger_map or n+'.meta' in ledger_map:
  if r['provenance']=='original':r['provenance']='adaptation'
  r['state']='C6_stabilized'
  r['evidence']+=' | C6 changed-files ledger, exact current hash checked'
 if r['provenance']=='origin_unverified':r['state']='approved_archive_provenance_unverified'
 if n=='Assets/Settings/Mobile_RPAsset.asset':r['state']='approved_current_baseline'
 if r['provenance']=='original_payload_with_project_import_metadata':r['state']='approved_project_meta'
final=snapshot();idle3=running()
bad_audit={k:v for k,v in audit['issues'].items() if k not in ('path_reference','large_file','unresolved_guid_candidate')}
git_ok=not git('ls-files','--stage','-z').stdout and not git('remote').stdout and git('rev-parse','--verify','HEAD',check=False).returncode!=0 and git('symbolic-ref','--short','HEAD').stdout.strip()==b'main'
block=[]
def require(ok,msg):
 if not ok:block.append(msg)
require(interval>=30 and not differ and B==final['entries'] and not any(z['errors'] for z in (a,b,final)) and not any(i['processes'] or i['locks'] for i in (idle1,idle2,idle3)),'Снимки или проверка отсутствия процессов расходятся.')
require(len(ledger)==len(ledger_map)==119 and all(r['matches_after'] and r['matches_before'] and r['matches_independent_before'] is not False for r in checks),'Расхождение в реестре 119 строк. См. ledger_checks.')
require(not gamechanges and not protected_diff,'Изменён защищённый файл или пропущена запись в реестре.')
require(len(resolved)==20 and not retained_closed and not still_reachable and not other_guids and set(actual)==archive and len(archive)==17,'GUID вне утверждённого остатка. См. guid_details.')
require(not bad_apks and len(apks)==6,'Хеш или размер APK расходится.')
require(not edges and manifest_versions['com.unity.render-pipelines.universal']=='17.3.0' and all(lock[n]['version']==v and cached.get(n) for n,v in wanted.items()),'Расхождение URP или lock.')
require(not bad_audit and git_ok,'Аудит Git или файлов обнаружил препятствие.')
commit=sorted(set(B)|{f'docs/handoff/{n}' for n in names})
for n in commit: 
 if re.search(r'(?i)(?:^|/)(?:Library|Temp|Logs|Builds|UserSettings|__pycache__)(?:/|$)|\.(?:apk|jks|key|tmp)$',n) or n=='Tools/AL-08-Prep/last-dry-run.json':
  block.append('Запрещённый путь списка: '+n)
result='BLOCKED' if block else 'READY'
evidence=dict(result=result,blockers=block,wait_seconds=interval,first=a,second=b,post_audit_matches=(B==final['entries']),changed_paths=differ,idle=[idle1,idle2,idle3],ledger_checks=checks,unchanged_protected_files=len(gamecode),protected_changes=gamechanges,unlisted_protected_changes=protected_diff,resolved_guid_count=len(resolved),retained_game_render_guids=retained_closed,guid_details=guids,audit=audit,findings=findings,apks=apks,package_cache_matches=cached,package_edges_missing=edges,commit_count=len(commit),roots=roots)
for name,data in zip(names[1:],(make_csv(m),('\n'.join(commit)+'\n').encode(),(json.dumps(evidence,ensure_ascii=False,indent=2)+'\n').encode())):
 (H/name).write_bytes(data)
print(result,'BLOCKERS',block,'ledger discrepancies',[r for r in checks if not r['matches_after'] or not r['matches_before'] or r['matches_independent_before'] is False], 'GUID',len(actual),retained_closed,still_reachable,other_guids,'manifest',len(m),'commit',len(commit),'protected',len(gamecode),gamechanges,protected_diff,'audit',audit,'cache',cached,flush=True)
