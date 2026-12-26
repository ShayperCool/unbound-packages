"""Build one reviewed package at a time. Index only verified public archives."""

import argparse
import gzip
import json
from pathlib import Path
import re
import tarfile
import urllib.request

from packaging.licenses import LICENSES
from semantic_version import NpmSpec, Version

import release_index as registry

ROOT = Path(__file__).resolve().parents[1]
BASE = 'https://github.com/ShayperCool/unbound-packages/releases/download'
RECEIPT = 'package-index.json'
ALLOWED_DLLS = frozenset({
    ('com.unbound.burst', 'Editor/CompatCecil/Unity.Burst.Cecil.dll'),
    ('com.unbound.burst', 'Editor/CompatCecil/Unity.Burst.Cecil.Mdb.dll'),
    ('com.unbound.burst', 'Editor/CompatCecil/Unity.Burst.Cecil.Pdb.dll'),
    ('com.unbound.burst', 'Editor/CompatCecil/Unity.Burst.Cecil.Rocks.dll'),
    ('com.unbound.ext.nunit', 'Runtime/nunit.framework.dll'),
    ('com.unbound.localization', 'Editor/Unity.Localization.ThirdParty.Editor.dll'),
    ('com.unbound.mono-cecil', 'Mono.Cecil.dll'),
    ('com.unbound.mono-cecil', 'Mono.Cecil.Mdb.dll'),
    ('com.unbound.mono-cecil', 'Mono.Cecil.Pdb.dll'),
    ('com.unbound.mono-cecil', 'Mono.Cecil.Rocks.dll'),
    ('com.unbound.newtonsoft-json', 'Runtime/Newtonsoft.Json.dll'),
})


def version_in_supported(compat_version, supported):
    compat = Version(compat_version)
    bounds = []
    for branch in supported.split(' || '):
        low_tok, high_tok = branch.split(' ')
        bounds.append((Version(low_tok[2:]), Version(high_tok[1:])))
    for low, high in bounds:
        if not (low <= compat < high):
            continue
        if (not high.prerelease and compat.prerelease
                and (compat.major, compat.minor, compat.patch) == (high.major, high.minor, high.patch)):
            continue
        return True
    return False


def identity(tag):
    name, _, version = tag.partition('@')
    if not re.fullmatch(r'com\.unbound\.[a-z0-9][a-z0-9_-]*(?:\.[a-z0-9][a-z0-9_-]*)*', name):
        raise ValueError('Expected a com.unbound package name')
    if not re.fullmatch(r'\d+\.\d+\.\d+', version) or str(Version(version)) != version:
        raise ValueError('Expected a stable X.Y.Z package version')
    return name, version


def metadata(folder, tag):
    name, version = identity(tag)
    package = json.loads((folder / 'package.json').read_text(encoding='utf-8'))
    compat = json.loads((folder / 'unbound-compat.json').read_text(encoding='utf-8'))
    if (package['name'], package['version']) != (name, version):
        raise ValueError('Tag and package identity differ')
    replaces = compat['replaces']
    if (compat['schemaVersion'] != 1 or not replaces.startswith('com.unity.')
            or replaces.startswith('com.unity.modules.')):
        raise ValueError('Expected a schema 1 replacement for a Unity package')
    spdx = LICENSES.get(package.get('license', '').lower())
    if not spdx or spdx['deprecated'] or spdx['id'] != package['license']:
        raise ValueError('Expected a current SPDX license identifier')
    license_path = folder / 'LICENSE.md'
    if not license_path.is_file() or not license_path.read_text(encoding='utf-8').strip():
        raise ValueError('Include a non-empty LICENSE.md')
    engine = compat.get('engine', '>=6.0.7')
    supported = compat['supportedVersions']
    stable_version = r'(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)'
    version_format = rf'{stable_version}(?:-(?:0|[1-9A-Za-z-][0-9A-Za-z-]*)(?:\.(?:0|[1-9A-Za-z-][0-9A-Za-z-]*))*)?'
    bounded = rf'>={version_format} <{version_format}'
    if not re.fullmatch(rf'(?:{bounded})(?: \|\| {bounded})*', supported):
        raise ValueError('Use canonical supportedVersions ranges, e.g. >=1.0.0 <2.0.0')
    if not re.fullmatch(rf'>={stable_version}(?: <{stable_version})?', engine):
        raise ValueError('Use an engine version range, e.g. >=6.0.7')
    NpmSpec(engine)
    if not version_in_supported(compat['compatVersion'], supported):
        raise ValueError('The compatibility version falls outside supportedVersions')
    dependencies = package.get('dependencies', {})
    if not isinstance(dependencies, dict) or not all(
            isinstance(v, str) and v for v in dependencies.values()):
        raise ValueError('Expected dependency names mapped to versions')
    return dict(name=name, version=version, license=package['license'], dependencies=dependencies,
                replaces=replaces, compatVersion=compat['compatVersion'],
                supportedVersions=supported, engine=engine)


def locate(name, version):
    base = ROOT / 'packages'
    if base.is_symlink():
        raise ValueError('Linked package directories are not supported')
    matches = []
    for folder in sorted(base.glob(f'{name}*')):
        if not re.fullmatch(rf'{re.escape(name)}(?:@[0-9]+\.[0-9]+)?', folder.name):
            continue
        manifest = folder / 'package.json'
        if folder.is_symlink() or manifest.is_symlink():
            raise ValueError(f'Unsafe source directory {folder}')
        if manifest.is_file():
            package = json.loads(manifest.read_text(encoding='utf-8'))
            if (package['name'], package['version']) == (name, version):
                matches.append(folder)
    if len(matches) != 1:
        raise ValueError(f'Expected one source directory for {name}@{version}, found {len(matches)}')
    return matches[0]


def archive_files(folder, name=None):
    # Keep tests and private artifacts outside the shipped package.
    excluded = re.compile(r'^(?:tests?~?|qa|private|evidence|handoff|room[-_ ]?[ab]|logs?|'
                          r'artifacts)(?:\.meta)?$', re.IGNORECASE)
    top_level_excluded = re.compile(r'^(?:third[-_ ]?party|vendor)(?:\.meta)?$', re.IGNORECASE)
    blocked = {'.exe', '.dll', '.dylib', '.so', '.pdb', '.zip', '.gz', '.log', '.tgz',
               '.pem', '.pfx', '.key', '.env', '.pyc'}
    for path in sorted(folder.rglob('*')):
        relative = path.relative_to(folder)
        if (any(excluded.fullmatch(part) for part in relative.parts)
                or top_level_excluded.fullmatch(relative.parts[0])):
            continue
        is_allowed_dll = (path.suffix.lower() == '.dll' and path.is_file()
                          and (name, relative.as_posix()) in ALLOWED_DLLS)
        if (path.is_symlink() or not (path.is_file() or path.is_dir())
                or path.name.startswith('.') or '\\' in path.name or ':' in path.name
                or (path.suffix.lower() in blocked and not is_allowed_dll)):
            raise ValueError(f'Unsafe archive path {path}')
        if path.is_file():
            yield path


def pack(tag, dist):
    name, version = identity(tag)
    folder = locate(name, version)
    files = list(archive_files(folder, name))
    entry = metadata(folder, tag)
    dist.mkdir(parents=True, exist_ok=True)
    output = dist / f'{name}-{version}.tar.gz'
    with output.open('wb') as raw, gzip.GzipFile(filename='', mode='wb', fileobj=raw,
                                                mtime=0, compresslevel=9) as stream:
        with tarfile.open(fileobj=stream, mode='w|') as tar:
            for path in files:
                info = tarfile.TarInfo('package/' + path.relative_to(folder).as_posix())
                info.size = path.stat().st_size
                with path.open('rb') as data:
                    tar.addfile(info, data)
    with output.open('rb') as stream:
        entry.update(registry.check_artifact(stream), url=f'{BASE}/{tag}/{output.name}')
    (dist / f'{output.name}.sha256').write_text(f"{entry['sha256']}  {output.name}\n")
    return dict(schema=1, packages=[entry])


def promote(index, release, tag, replace=False):
    name, version = identity(tag)
    [entry] = release['packages']
    url = f'{BASE}/{tag}/{name}-{version}.tar.gz'
    if (entry['name'], entry['version'], entry['url']) != (name, version, url):
        raise ValueError('The receipt does not match the requested release')
    if registry.fetch(url) != dict(size=entry['size'], sha256=entry['sha256']):
        raise ValueError('The published archive does not match the receipt')
    replace_idx = None
    for idx, existing in enumerate(index['packages']):
        if (existing['name'], existing['version']) == (name, version):
            if existing == entry:
                return index
            if not replace:
                raise ValueError('Cannot replace a published package version')
            replace_idx = idx
            continue
        if existing['sha256'] == entry['sha256']:
            raise ValueError('Duplicate package archive')
    if replace_idx is not None:
        index['packages'][replace_idx] = entry
        return index
    index['packages'].append(entry)
    return index


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('command', choices=['pack', 'receipt', 'promote'])
    parser.add_argument('--tag', required=True)
    parser.add_argument('--dist', type=Path, default=Path('dist'))
    parser.add_argument('--replace', action='store_true',
                        help='Replace an existing published (name, version) catalog entry in place')
    args = parser.parse_args()
    identity(args.tag)
    if args.command in ['pack', 'receipt']:
        if args.replace:
            parser.error('--replace is only supported with promote')
        release = pack(args.tag, args.dist)
        if args.command == 'receipt':
            (args.dist / RECEIPT).write_bytes(registry.encode(release))
        print(json.dumps(release, indent=2))
    else:
        with urllib.request.urlopen(f'{BASE}/{args.tag}/{RECEIPT}', timeout=30) as response:
            release = registry.decode(response.read(1 << 20))
        parent, previous = registry.previous_index()
        index = promote(previous or dict(schema=1, packages=[]), release, args.tag,
                        replace=args.replace)
        registry.publish(index, parent, args.tag)


if __name__ == '__main__':
    main()
