"""Capture AL-04 provenance and byte-integrity observations without changing the approved manifest."""
from collections import Counter
import csv
import hashlib
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
HANDOFF = ROOT / 'docs/handoff'
GUID = re.compile(rb'^guid: ([0-9a-f]{32})\s*$', re.M | re.I)


def stamp(path):
    try:
        info = path.stat()
    except FileNotFoundError:
        return None
    return info.st_size, info.st_mtime_ns


def sha(data):
    return hashlib.sha256(data).hexdigest()


def main():
    source_list = HANDOFF / 'AL-04-IMPORTED-ASSETS.csv'
    raw = source_list.read_bytes()
    imported = {}
    for row in csv.DictReader(raw.decode('utf-8-sig').splitlines()):
        path = row['destination']
        if not path.startswith('Assets/AL04/Original/') or '..' in Path(path).parts or path in imported:
            raise ValueError(f'Invalid or duplicate destination: {path}')
        imported[path] = row
    if len(imported) != 747:
        raise ValueError(f'Expected 747 accepted import records, got {len(imported)}')

    folder = ROOT / 'Assets/AL04'

    def scan():
        return {file.relative_to(ROOT).as_posix(): stamp(file)
                for file in (folder, folder.with_suffix('.meta'), *folder.rglob('*'))}

    before = scan()
    rows = []
    for path in sorted(set(imported) | {path for path in before if not path.endswith('.meta')}):
        file = ROOT / path
        origin = imported.get(path)
        directory = file.is_dir()
        row = dict(project_path=path, source_path=origin['source'] if origin else '',
                   provenance=('unchanged_original' if origin['source_sha256'] == origin['destination_sha256']
                               else 'adapted_original') if origin else (
                                   'unlisted_original' if path.startswith('Assets/AL04/Original/') and not directory
                                   else 'project_created'),
                   asset_type='directory' if directory else file.suffix.lower().lstrip('.') or 'file',
                   role=origin['role'] if origin else '',
                   accepted_import_sha256=origin['destination_sha256'] if origin else '',
                   source_sha256=origin['source_sha256'] if origin else '',
                   expected_guid=origin['guid'] if origin else '', bytes='', sha256='', guid='',
                   meta_sha256='', source_observation='', storage_status='project',
                   recovery_method='checkout', state='')
        meta = path + '.meta'
        flags = []
        try:
            payload = b'' if directory else file.read_bytes()
            row.update(bytes=len(payload), sha256=sha(payload))
        except OSError:
            flags.append('payload_missing_or_unreadable')
        try:
            metadata = (ROOT / meta).read_bytes()
            row['meta_sha256'] = sha(metadata)
            guids = GUID.findall(metadata)
            if len(guids) == 1:
                row['guid'] = guids[0].decode().lower()
            else:
                flags.append('invalid_guid')
        except OSError:
            flags.append('meta_missing_or_unreadable')
        if origin:
            if row['sha256'] != origin['destination_sha256'].lower():
                flags.append('destination_differs_from_accepted_import')
            if row['guid'] != origin['guid'].lower():
                flags.append('guid_differs_from_accepted_import')
            source = Path(origin['source'])
            try:
                initial_source = stamp(source)
                source_hash = sha(source.read_bytes())
                row['source_observation'] = (
                    'changed_during_read' if stamp(source) != initial_source else
                    'matches_provenance' if source_hash == origin['source_sha256'].lower() else 'hash_drift')
            except OSError:
                row['source_observation'] = 'unavailable'
        row['state'] = '|'.join(flags) or 'observed'
        rows.append(row)

    audit = HANDOFF / 'AL-02-CYCLE4-AUDIT.csv'
    if audit.is_file():
        with audit.open(encoding='utf-8-sig', newline='') as stream:
            unstable = {row['path'] for row in csv.DictReader(stream)
                        if row['check'] == 'asset_changed_during_scan'}
        for row in rows:
            path = row['project_path']
            if path in unstable or path + '.meta' in unstable:
                row['state'] += '|changed_in_repository_audit'

    after = scan()
    changed = {path for path in before.keys() | after.keys() if before.get(path) != after.get(path)}
    if source_list.read_bytes() != raw:
        raise ValueError('Provenance CSV changed during scan')
    for row in rows:
        path = row['project_path']
        if path in changed or path + '.meta' in changed:
            row['state'] += '|changed_during_scan'
    seen = {row['project_path'] for row in rows}
    for path in sorted(changed - seen - {path + '.meta' for path in seen}):
        rows.append(dict(project_path=path, state='tree_changed_during_scan'))
    with (HANDOFF / 'AL-02-MANIFEST-PREVIEW.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)
    print('Rows:', len(rows), 'changed paths:', len(changed))
    print('Provenance:', dict(Counter(row.get('provenance') for row in rows)))
    print('State:', dict(Counter(row['state'] for row in rows)))
    print('Sources:', dict(Counter(row.get('source_observation') for row in rows)))
    print('Project files:', dict(Counter(row['asset_type'] for row in rows
                                       if row.get('provenance') == 'project_created')))


if __name__ == '__main__':
    main()
