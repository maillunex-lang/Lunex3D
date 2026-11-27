"""Read-only commit preflight. Run twice across approvals and compare the printed digest."""
import argparse
import hashlib
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[2]


def git(*args):
    return subprocess.check_output(['git', '--no-optional-locks', '-C', str(ROOT), *args])


def unity_must_be_idle():
    subprocess.run(['powershell.exe', '-NoProfile', '-Command',
                    'if (Get-Process Unity,UnityShaderCompiler,Unity.ILPP.Runner,bee_backend,il2cpp '
                    '-ErrorAction SilentlyContinue) { exit 1 }'], check=True)
    if (ROOT / 'Temp/UnityLockfile').exists():
        raise SystemExit('Unity lockfile is present')


def candidate_paths():
    return sorted(set(filter(None, git('ls-files', '-z', '--cached', '--others',
                                       '--exclude-standard').decode('utf-8').split('\0'))))


def snapshot():
    unity_must_be_idle()
    paths = candidate_paths()
    running = hashlib.sha256()
    scanned = 0
    for name in paths:
        file = ROOT / name
        if not file.resolve().is_relative_to(ROOT) or file.is_symlink():
            raise SystemExit(f'Unexpected external path: {name}')
        initial = file.stat()
        with file.open('rb') as stream:
            digest = hashlib.sha256()
            for block in iter(lambda: stream.read(1 << 20), b''):
                digest.update(block)
        final = file.stat()
        if (initial.st_size, initial.st_mtime_ns) != (final.st_size, final.st_mtime_ns):
            raise SystemExit(f'Changed during capture: {name}')
        running.update(name.encode('utf-8') + b'\0' + digest.digest())
        scanned += final.st_size
    if paths != candidate_paths():
        raise SystemExit('Candidate paths changed during capture')
    unity_must_be_idle()
    return len(paths), scanned, running.hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--writers-paused', action='store_true',
                        help='confirm all project writers have explicitly paused')
    parser.add_argument('--expected', help='approved worktree snapshot SHA-256')
    args = parser.parse_args()
    if not args.writers_paused:
        parser.error('director must confirm that all project writers have paused')
    first = snapshot()
    time.sleep(2)
    second = snapshot()
    if first != second:
        raise SystemExit('File paths or content changed between captures')
    if args.expected and second[2].lower() != args.expected.lower():
        raise SystemExit('Snapshot differs from the approved input')
    print(f'Files: {second[0]}; bytes: {second[1]}; SHA-256: {second[2]}')


if __name__ == '__main__':
    main()
