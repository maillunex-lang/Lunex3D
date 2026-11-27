"""Add AL-05 assets or an approved AL-04 selection. Preview unless --write."""
import argparse
import csv
import hashlib
from pathlib import Path
import re

TOOLS = Path(__file__).resolve().parent
ROOT = TOOLS.parents[1]
MANIFEST = TOOLS / 'Asset-Manifest.csv'
FIELDS = ('project_path', 'source_path', 'guid', 'sha256', 'bytes', 'asset_type',
          'storage_status', 'recovery_method', 'meta_sha256', 'source_key',
          'source_guid', 'source_rect')
GUID = re.compile(rb'^guid: ([a-fA-F0-9]{32})[ \t]*\r?$', re.M)


def rows(path):
    with path.open(encoding='utf-8-sig', newline='') as stream:
        return list(csv.DictReader(stream))


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def guid_of(meta):
    matches = GUID.findall(meta)
    if len(matches) != 1:
        raise ValueError('Expected exactly one .meta GUID')
    return matches[0].decode().lower()


def capture(path, source, key='', source_guid='', rect=''):
    file = ROOT / path
    if not path.startswith('Assets/') or file.relative_to(ROOT).as_posix() != path or not file.resolve().is_relative_to(ROOT / 'Assets') or file.suffix.lower() == '.meta':
        raise ValueError(f'Invalid project path: {path}')
    meta_file = file.with_name(file.name + '.meta')
    directory = file.is_dir()
    if directory and source:
        raise ValueError(f'Directory provenance is unsupported: {path}')
    payload = b'' if directory else file.read_bytes()
    meta = meta_file.read_bytes()
    if (not directory and payload != file.read_bytes()) or meta != meta_file.read_bytes():
        raise ValueError(f'Asset changed during snapshot: {path}')
    return dict(zip(FIELDS, (path, source, guid_of(meta), digest(payload), len(payload),
                             'directory' if directory else file.suffix.lstrip('.') or 'file',
                             'project', 'checkout', digest(meta), key, source_guid, rect)))


def al05(include_coast_hud):
    sprite_rows = rows(TOOLS / 'AL05-sprite-sources.csv')
    sprites = {}
    for row in sprite_rows:
        if row['State'] != 'copied':
            continue
        name = row['Key'].replace(':', '_') + '.png'
        if name in sprites:
            raise ValueError(f'Duplicate sprite source: {name}')
        source = Path(row['Source'])
        if not source.is_file() or guid_of(source.with_name(source.name + '.meta').read_bytes()) != row['Guid'].lower():
            raise ValueError(f'Source provenance mismatch: {source}')
        sprites[name] = row
    folder = ROOT / 'Assets/AL05'
    files = [folder, *sorted(folder.rglob('*'))]
    for file in files:
        if file.suffix.lower() == '.meta':
            continue
        path = file.relative_to(ROOT).as_posix()
        if path == 'Assets/AL05/CoastHud.cs' and not include_coast_hud:
            continue
        if file.parent == folder / 'Art' and file.suffix.lower() == '.png':
            row = sprites.pop(file.name)
            yield capture(path, row['Source'], row['Key'], row['Guid'], row['Rect'])
        else:
            yield capture(path, '')
    if sprites:
        raise ValueError(f'Expected sprites missing from project: {sorted(sprites)}')


def main():
    parser = argparse.ArgumentParser()
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument('--al05', action='store_true')
    group.add_argument('--approved-al04-csv', type=Path)
    parser.add_argument('--include-approved-coast-hud', action='store_true')
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    if args.include_approved_coast_hud and not args.al05:
        parser.error('--include-approved-coast-hud requires --al05')
    existing = rows(MANIFEST)
    if args.al05:
        incoming = list(al05(args.include_approved_coast_hud))
    else:
        selection = rows(args.approved_al04_csv)
        if not selection:
            raise ValueError('AL-04 selection is empty')
        if any(not item['source_path'].strip() for item in selection if not (ROOT / item['project_path']).is_dir()):
            raise ValueError('Use original source or project-created provenance for every AL-04 file')
        incoming = [capture(item['project_path'], item['source_path']) for item in selection]

    snapshot = {item['project_path'].casefold(): item for item in existing}
    if len(snapshot) != len(existing):
        raise ValueError('Existing manifest contains duplicate paths')
    incoming_paths = {item['project_path'].casefold() for item in incoming}
    if len(incoming_paths) != len(incoming):
        raise ValueError('Selection contains duplicate paths')
    for item in incoming:
        path = item['project_path'].casefold()
        old = snapshot.get(path)
        if old is not None and any(str(item[field]) != (old.get(field) or '') for field in FIELDS):
            raise ValueError(f'Manifest already has a different entry: {item["project_path"]}')
        snapshot[path] = item
    if len({item['guid'].lower() for item in snapshot.values()}) != len(snapshot):
        raise ValueError('Duplicate GUID in manifest')
    if args.write:
        temp = MANIFEST.with_suffix('.csv.tmp')
        with temp.open('x', encoding='utf-8-sig', newline='') as stream:
            writer = csv.DictWriter(stream, FIELDS)
            writer.writeheader()
            writer.writerows(sorted(snapshot.values(), key=lambda item: item['project_path']))
        temp.replace(MANIFEST)
    print(f'Selected: {len(incoming)}, total: {len(snapshot)}, wrote manifest: {args.write}')


if __name__ == '__main__':
    main()
