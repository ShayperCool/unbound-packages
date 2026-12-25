"""Verify com.unbound.purchasing Billing v7/v8/v9 track split and metadata invariants."""

import json
from pathlib import Path
import re
import sys
import unittest

TOOLS_DIR = Path(__file__).resolve().parent
ROOT = TOOLS_DIR.parent
PACKAGES = ROOT / 'packages'
SEMVER_RE = re.compile(r'^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')
BOUNDED_RANGE_RE = re.compile(
    r'^>=((?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)) '
    r'<((?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*))$'
)
BILLING_VERSION_RE = re.compile(r'public const string BillingLibraryVersion = "([^"]+)";')
MODULE_VERSION_RE = re.compile(r'public string Version => "([^"]+)";')
META_GUID_RE = re.compile(r'^guid:\s*([0-9a-f]{32})\s*$', re.M)
EXCLUDED_ARCHIVE_SEGMENT_RE = re.compile(
    r'^(?:tests?~?|qa|private|evidence|handoff|room[-_ ]?[ab]|logs?|'
    r'third[-_ ]?party|vendor|artifacts)(?:\.meta)?$',
    re.IGNORECASE,
)
BLOCKED_ARCHIVE_SUFFIXES = {
    '.exe', '.dll', '.dylib', '.so', '.pdb', '.zip', '.gz', '.log', '.tgz',
    '.pem', '.pfx', '.key', '.env', '.pyc',
}

if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

try:
    import release as release_tool
except ImportError:
    release_tool = None


def parse_semver(version: str) -> tuple[int, int, int]:
    match = SEMVER_RE.fullmatch(version)
    if not match:
        raise ValueError(f'Invalid semver: {version!r}')
    return tuple(int(part) for part in match.groups())


def matches_bounded_range(spec: str, version: str) -> bool:
    match = BOUNDED_RANGE_RE.fullmatch(spec)
    if not match:
        raise ValueError(f'Unsupported range syntax: {spec!r}')
    lower = parse_semver(match.group(1))
    upper = parse_semver(match.group(2))
    target = parse_semver(version)
    return lower <= target < upper


class PurchasingBillingTrackTests(unittest.TestCase):
    TRACKS = (
        ('com.unbound.purchasing@4.13', '4.13.0', '>=4.0.0 <4.14.0', '7.1.1'),
        ('com.unbound.purchasing@4.15', '4.15.1', '>=4.14.0 <5.0.0', '8.3.0'),
        ('com.unbound.purchasing@5.6', '5.6.2', '>=5.0.0 <6.0.0', '9.0.0'),
    )

    def _load_track(self, dirname: str):
        folder = PACKAGES / dirname
        self.assertTrue(folder.is_dir(), f'Expected package directory {folder}')
        pkg = json.loads((folder / 'package.json').read_text(encoding='utf-8'))
        compat = json.loads((folder / 'unbound-compat.json').read_text(encoding='utf-8'))
        resolver = (
            folder / 'Plugins/UnityPurchasing/Android/IAPResolver/IAPResolver.cs'
        ).read_text(encoding='utf-8')
        return folder, pkg, compat, resolver

    def test_tracks_declare_expected_versions_ranges_and_billing_libraries(self):
        for dirname, expected_ver, expected_range, expected_billing in self.TRACKS:
            with self.subTest(track=dirname):
                folder, pkg, compat, resolver = self._load_track(dirname)
                self.assertEqual(pkg['name'], 'com.unbound.purchasing')
                self.assertEqual(pkg['version'], expected_ver)
                self.assertEqual(pkg['license'], 'MIT')
                self.assertTrue((folder / 'LICENSE.md').is_file())
                self.assertTrue((folder / 'LICENSE.md').read_text(encoding='utf-8').strip())
                self.assertEqual(compat['schemaVersion'], 1)
                self.assertEqual(compat['replaces'], 'com.unity.purchasing')
                self.assertEqual(compat['compatVersion'], expected_ver)
                self.assertEqual(compat['supportedVersions'], expected_range)
                self.assertTrue(matches_bounded_range(expected_range, expected_ver))

                unbound_meta = pkg.get('unbound')
                self.assertIsNotNone(unbound_meta, f'Expected "unbound" metadata in {dirname}/package.json')
                self.assertEqual(unbound_meta.get('replaces'), 'com.unity.purchasing')
                self.assertEqual(unbound_meta.get('replacesVersionRange'), expected_range)

                billing_match = BILLING_VERSION_RE.search(resolver)
                self.assertIsNotNone(billing_match, f'BillingLibraryVersion missing in {dirname}')
                self.assertEqual(billing_match.group(1), expected_billing)

        # Verify v4 StandardPurchasingModule.Version matches each v4 package's version.
        for dirname, expected_ver in (
            ('com.unbound.purchasing@4.13', '4.13.0'),
            ('com.unbound.purchasing@4.15', '4.15.1'),
        ):
            mod_text = (
                PACKAGES / dirname / 'Runtime/Stores/StandardPurchasingModule.cs'
            ).read_text(encoding='utf-8')
            match = MODULE_VERSION_RE.search(mod_text)
            self.assertIsNotNone(match)
            self.assertEqual(match.group(1), expected_ver)

    def test_version_ranges_partition_v4_and_v5_without_overlap(self):
        ranges = []
        for dirname, _, _, _ in self.TRACKS:
            _, _, compat, _ = self._load_track(dirname)
            ranges.append((dirname, compat['supportedVersions']))

        cases = [
            ('4.0.0', 'com.unbound.purchasing@4.13'),
            ('4.12.2', 'com.unbound.purchasing@4.13'),
            ('4.13.0', 'com.unbound.purchasing@4.13'),
            ('4.13.2', 'com.unbound.purchasing@4.13'),
            ('4.14.0', 'com.unbound.purchasing@4.15'),
            ('4.14.2', 'com.unbound.purchasing@4.15'),
            ('4.15.0', 'com.unbound.purchasing@4.15'),
            ('4.15.1', 'com.unbound.purchasing@4.15'),
            ('4.99.9', 'com.unbound.purchasing@4.15'),
            ('5.0.0', 'com.unbound.purchasing@5.6'),
            ('5.3.1', 'com.unbound.purchasing@5.6'),
            ('5.4.2', 'com.unbound.purchasing@5.6'),
            ('5.6.2', 'com.unbound.purchasing@5.6'),
        ]
        for requested, expected_dir in cases:
            with self.subTest(requested=requested):
                matched = [d for d, spec in ranges if matches_bounded_range(spec, requested)]
                self.assertEqual(matched, [expected_dir])

    def test_meta_completeness_lowercase_guids_and_cross_track_uniqueness(self):
        track_guids: dict[str, list[str]] = {}
        compat_aliases: set[str] = set()

        for dirname, _, _, _ in self.TRACKS:
            folder, _, compat, _ = self._load_track(dirname)
            with self.subTest(track=dirname):
                missing_meta = []
                orphan_meta = []
                guids = []
                for path in sorted(folder.rglob('*')):
                    if path.name.endswith('.meta'):
                        target = path.with_name(path.name[:-5])
                        if not target.exists():
                            orphan_meta.append(str(path.relative_to(folder)))
                        match = META_GUID_RE.search(path.read_text(encoding='utf-8'))
                        self.assertIsNotNone(match, f'Missing lowercase 32-hex guid in {path}')
                        guids.append(match.group(1))
                    else:
                        meta = path.with_name(path.name + '.meta')
                        if not meta.exists():
                            missing_meta.append(str(path.relative_to(folder)))
                self.assertEqual(missing_meta, [], f'Missing .meta files in {dirname}')
                self.assertEqual(orphan_meta, [], f'Orphan .meta files in {dirname}')
                self.assertEqual(len(guids), len(set(guids)), f'Duplicate .meta GUIDs in {dirname}')
                track_guids[dirname] = guids

            for map_key in ('asmdefGuidMap', 'guidMap'):
                for alias_guid in compat.get(map_key, {}).keys():
                    compat_aliases.add(alias_guid.lower())

        guids_413 = set(track_guids['com.unbound.purchasing@4.13'])
        guids_415 = set(track_guids['com.unbound.purchasing@4.15'])
        guids_56 = set(track_guids['com.unbound.purchasing@5.6'])

        self.assertEqual(guids_415 & guids_413, set(), '@4.15 .meta GUIDs must not reuse @4.13 GUIDs')
        self.assertEqual(guids_415 & guids_56, set(), '@4.15 .meta GUIDs must not reuse @5.6 GUIDs')
        self.assertEqual(guids_415 & compat_aliases, set(), '@4.15 .meta GUIDs must not collide with compat aliases')

    def test_archive_tree_has_no_unsafe_paths(self):
        for dirname, _, _, _ in self.TRACKS:
            folder = PACKAGES / dirname
            with self.subTest(track=dirname):
                self.assertFalse(folder.is_symlink())
                shipped_count = 0
                for path in sorted(folder.rglob('*')):
                    relative = path.relative_to(folder)
                    if any(EXCLUDED_ARCHIVE_SEGMENT_RE.fullmatch(part) for part in relative.parts):
                        continue
                    self.assertFalse(path.is_symlink(), f'Symlink not allowed in {path}')
                    self.assertTrue(path.is_file() or path.is_dir(), f'Unsupported path type {path}')
                    self.assertFalse(path.name.startswith('.'), f'Dotfile not allowed in {path}')
                    self.assertNotIn('\\', path.name)
                    self.assertNotIn(':', path.name)
                    self.assertNotIn(path.suffix.lower(), BLOCKED_ARCHIVE_SUFFIXES, f'Blocked suffix in {path}')
                    if path.is_file():
                        shipped_count += 1
                self.assertGreater(shipped_count, 0)

    @unittest.skipIf(release_tool is None, 'tools/release.py dependencies (packaging, semantic_version) not installed')
    def test_release_tool_accepts_all_purchasing_tracks(self):
        for dirname, expected_ver, expected_range, _ in self.TRACKS:
            tag = f'com.unbound.purchasing@{expected_ver}'
            with self.subTest(tag=tag):
                name, version = release_tool.identity(tag)
                folder = release_tool.locate(name, version)
                self.assertEqual(folder.name, dirname)
                entry = release_tool.metadata(folder, tag)
                self.assertEqual(entry['supportedVersions'], expected_range)
                self.assertEqual(entry['compatVersion'], expected_ver)
                files = list(release_tool.archive_files(folder))
                self.assertGreater(len(files), 0)


if __name__ == '__main__':
    unittest.main()
