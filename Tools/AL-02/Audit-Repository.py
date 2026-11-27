"""Read-only audit unless --output is supplied for the handoff CSV."""
import argparse
import collections
import csv
import json
import os
from pathlib import Path
import re
import subprocess
import zlib

ROOT = Path(__file__).resolve().parents[2]
GUID = re.compile(r'^guid: ([0-9a-f]{32})\s*$', re.M | re.I)
REFERENCE = re.compile(r'\bguid:\s*([0-9a-f]{32})\b', re.I)
SECRET = {
    'private-key': re.compile(r'-----BEGIN (?:[A-Z0-9]+ )*PRIVATE KEY-----'),
    'token-format': re.compile(r'\b(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{50,}|AKIA[A-Z0-9]{16}|AIza[A-Za-z0-9_-]{35})\b'),
    'credential-field': re.compile(r"""(?im)^\s*["']?(?:password|passwd|token|secret|api[_-]?key|client[_-]?secret|AndroidKeystorePass|AndroidKeyaliasPass)["']?\s*[:=]\s*["']?[^\s"'#;}{,][^\s"'#;}{,]{3,}"""),
}
ABSOLUTE = re.compile(r'''(?i)(?:\b[A-Z]:[\\/]|file:(?:/{1,3}|[A-Z]:)|\\\\[\w.-]+\\|(?<![\w/])/(?:home|Users|opt|mnt|var)/)''')
LINK = re.compile(r'''(?i)file:[^"'\s,}]+''')
SERIALIZED = {'.unity', '.prefab', '.asset', '.mat', '.controller', '.overridecontroller', '.anim', '.playable', '.meta', '.spriteatlas', '.shadergraph', '.shadersubgraph', '.guiskin', '.terrainlayer'}
BUILTIN = {'0'*32, '0'*16+'d'+'0'*15, '0'*16+'e'+'0'*15, '0'*16+'f'+'0'*15}
issues = []
def note(kind, path, detail=''):
    issues.append((kind, str(path), detail))

def git(*args):
    return subprocess.check_output(['git', '--no-optional-locks', '-C', str(ROOT), *args])

def candidates(staged):
    args = ['ls-files', '-z', '--cached'] if staged else ['ls-files', '-z', '--cached', '--others', '--exclude-standard']
    return sorted(set(filter(None, git(*args).decode('utf-8').split('\0'))))

def inventory(root):
    result = {}
    for directory, dirs, files in os.walk(root):
        for name in dirs + files:
            path = Path(directory, name)
            try:
                stat = path.lstat()
                result[path.relative_to(ROOT).as_posix()] = (stat.st_size, stat.st_mtime_ns)
                if getattr(stat, 'st_file_attributes', 0) & 1024:
                    note('reparse_point', path.relative_to(ROOT))
                    if name in dirs:
                        dirs.remove(name)
            except OSError:
                note('read_error', path.relative_to(ROOT))
    return result

def read(path):
    return path.read_text(encoding='utf-8-sig', errors='replace')

def text_bytes(data):
    if data.startswith((b'\xff\xfe', b'\xfe\xff')):
        return data.decode('utf-16', errors='replace')
    if b'\0' in data[:8192]:
        return None
    return data.decode('utf-8-sig', errors='replace')

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--staged', action='store_true')
    parser.add_argument('--output', action='store_true')
    parser.add_argument('--cycle4', action='store_true')
    args = parser.parse_args()
    if args.output and args.staged:
        parser.error('Use staged audit without writing the worktree CSV.')
    before = inventory(ROOT / 'Assets')
    paths = candidates(args.staged)
    def stamp(path):
        try:
            stat = (ROOT / path).stat()
            return stat.st_size, stat.st_mtime_ns
        except OSError:
            return None
    initial = {path: stamp(path) for path in paths}
    path_set = set(paths)
    asset_dirs = {Path(path).parent.as_posix() for path in paths if path.startswith('Assets/')}
    asset_dirs = {parent.as_posix() for path in asset_dirs for parent in (Path(path), *Path(path).parents) if parent.as_posix().startswith('Assets/')}
    owners = collections.defaultdict(list)
    refs = collections.defaultdict(set)
    sizes = []
    estimated = 0
    stage_objects = {}
    if args.staged:
        for entry in git('ls-files', '--stage', '-z').decode('utf-8').split('\0'):
            if not entry:
                continue
            info, path = entry.split('\t', 1)
            mode, oid, stage = info.split()
            if stage != '0' or mode not in {'100644', '100755'}:
                note('unusual_index_entry', path, mode)
            stage_objects[path] = oid
    for path in paths:
        file = ROOT / path
        is_asset = path.startswith('Assets/')
        is_meta = is_asset and path.lower().endswith('.meta')
        suffix = file.suffix.lower()
        try:
            if args.staged:
                data = git('cat-file', 'blob', stage_objects[path])
            else:
                if file.is_symlink() or path in {p for kind, p, _ in issues if kind == 'reparse_point'}:
                    note('symlink', path)
                    continue
                data = file.read_bytes()
        except (OSError, subprocess.CalledProcessError):
            note('read_error', path)
            continue
        sizes.append((len(data), path))
        estimated += len(zlib.compress(data, 1))
        if len(data) >= 10 * 1024**2:
            note('large_file', path, str(len(data)))
        if is_asset and not is_meta and path + '.meta' not in path_set:
            note('missing_file_meta', path)
        if re.search(r'(?i)(?:^|/)(?:id_rsa|id_ed25519|\.npmrc|\.pypirc|\.netrc|[^/]+\.(?:key|pem|p12|jks|keystore))$', path):
            note('sensitive_filename', path)
        content = text_bytes(data)
        if content is None:
            if suffix in SERIALIZED:
                note('opaque_serialized_file', path)
            continue
        if is_meta:
            if path[:-5] not in path_set and path[:-5] not in asset_dirs and path[:-5] not in before:
                note('orphan_meta', path)
            found = GUID.findall(content)
            if len(found) != 1 or found[0].lower() in BUILTIN:
                note('missing_or_invalid_guid', path)
            else:
                owners[found[0].lower()].append(path)
        if (is_asset or path.startswith('ProjectSettings/')) and suffix in SERIALIZED:
            for ref in REFERENCE.findall(content if not is_meta else GUID.sub('', content)):
                refs[ref.lower()].add(path)
        documentation = path.startswith('docs/') or suffix in {'.md', '.csv'}
        for number, line in enumerate(content.splitlines(), 1):
            for kind, regex in SECRET.items():
                if regex.search(line):
                    note('potential_secret', path, f'{number}: {kind}')
            if not documentation and (ABSOLUTE.search(line) or LINK.search(line)):
                note('path_reference', path, str(number))
    for path in sorted(asset_dirs | {p for p in before if (ROOT / p).is_dir()}):
        if path + '.meta' not in path_set:
            note('missing_folder_meta', path)
        if args.staged and path not in asset_dirs:
            note('empty_folder_not_in_index', path)
    for guid, paths_for_guid in owners.items():
        if len(paths_for_guid) > 1:
            for path in paths_for_guid:
                note('duplicate_guid', path, guid)
    packages = set()
    cache = ROOT / 'Library/PackageCache'
    lock_file = ROOT / 'Packages/packages-lock.json'
    lock_bytes = git('show', ':Packages/packages-lock.json') if args.staged else lock_file.read_bytes()
    locked = json.loads(lock_bytes.decode('utf-8-sig'))['dependencies']
    for package_json in cache.glob('*/package.json'):
        package = json.loads(read(package_json))
        if locked.get(package.get('name'), {}).get('version') != package.get('version'):
            continue
        for meta in package_json.parent.rglob('*.meta'):
            packages.update(guid.lower() for guid in GUID.findall(read(meta)))
    resolved_by_package = len((refs.keys() - owners.keys() - BUILTIN) & packages)
    for guid in sorted(refs.keys() - owners.keys() - packages - BUILTIN):
        for path in sorted(refs[guid]):
            note('unresolved_guid_candidate', path, guid)
    after = inventory(ROOT / 'Assets')
    for path in sorted(before.keys() | after.keys()):
        if before.get(path) != after.get(path):
            note('asset_changed_during_scan', path)
    if paths != candidates(args.staged):
        note('candidate_list_changed', '.')
    for path in paths:
        if not path.startswith('Assets/') and initial[path] != stamp(path):
            note('candidate_changed_during_scan', path)
    if args.cycle4:
        previous = ROOT / 'docs/handoff/AL-02-REPOSITORY-AUDIT.csv'
        with previous.open(encoding='utf-8-sig', newline='') as stream:
            old = list(csv.DictReader(stream))
        failed = {path for kind, path, _ in issues if kind in ('read_error', 'asset_changed_during_scan')}
        unresolved = {value for kind, _, value in issues if kind == 'unresolved_guid_candidate'}
        for path in sorted({row['path'] for row in old if row['check'] == 'read_error'}):
            state = 'still_unverified' if path in failed else 'readable' if path in path_set else 'absent_from_candidates'
            note('prior_read_' + state, path)
        for guid in sorted({row['detail'] for row in old if row['check'] == 'unresolved_guid_candidate'}):
            state = ('still_unresolved' if guid in unresolved else 'project_owner_found' if guid in owners
                     else 'package_owner_found' if guid in packages else 'reference_no_longer_seen')
            note('prior_guid_' + state, '.', guid)
    stats = {
        'candidate_files': len(paths), 'bytes': sum(size for size, _ in sizes),
        'estimated_compressed_bytes': estimated,
        'asset_payloads': sum(p.startswith('Assets/') and not p.endswith('.meta') for p in paths),
        'meta_files': sum(len(group) for group in owners.values()),
        'asset_folders': len(asset_dirs), 'unique_refs_resolved_in_cache': resolved_by_package,
        'largest': sorted(sizes, reverse=True)[:8],
        'issues': dict(collections.Counter(kind for kind, _, _ in issues))
    }
    if args.output:
        output = ROOT / ('docs/handoff/AL-02-CYCLE4-AUDIT.csv' if args.cycle4 else 'docs/handoff/AL-02-REPOSITORY-AUDIT.csv')
        with output.open('w', newline='', encoding='utf-8-sig') as stream:
            writer = csv.writer(stream)
            writer.writerow(('check', 'path', 'detail'))
            writer.writerows((key, '.', value) for key, value in stats.items() if isinstance(value, int))
            writer.writerows(('largest_file', path, size) for size, path in stats['largest'])
            writer.writerows(sorted(set(issues)))
    print(json.dumps(stats, ensure_ascii=True))
    if not args.output:
        for row in sorted(set(issues)):
            print(json.dumps(row, ensure_ascii=True))

if __name__ == '__main__':
    main()
