"""Metadata-only fixtures, simulated public archive responses."""

import io
import json
import os
from pathlib import Path
import sys
import tarfile
import tempfile
import unittest
from unittest.mock import patch

import release
import release_index as registry


class ReleaseTests(unittest.TestCase):
    tag = 'com.unbound.example@1.0.0'

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        source = patch.object(release, 'ROOT', root)
        source.start()
        self.addCleanup(source.stop)
        self.dist = root / 'dist'
        self.source = root / 'packages/com.unbound.example'
        self.source.mkdir(parents=True)
        (self.source / 'LICENSE.md').write_text('test license')
        self.manifest = self.source / 'package.json'
        self.manifest.write_text(json.dumps(dict(name='com.unbound.example', version='1.0.0',
            license='MIT', dependencies={'com.unity.modules.audio': '1.0.0'})))
        self.compat = self.source / 'unbound-compat.json'
        self.compat.write_text(json.dumps(dict(schemaVersion=1, replaces='com.unity.example',
            compatVersion='1.2.3', supportedVersions='>=1.0.0 <2.0.0')))

    def test_reproducible_hub_layout(self):
        first = release.pack(self.tag, self.dist)
        os.utime(self.manifest, (1000, 1000))
        self.manifest.chmod(0o755)
        self.assertEqual(first, release.pack(self.tag, self.dist))
        archive = self.dist / 'com.unbound.example-1.0.0.tar.gz'
        with tarfile.open(archive) as package:
            self.assertEqual(package.getnames(), ['package/LICENSE.md', 'package/package.json', 'package/unbound-compat.json'])
        [entry] = first['packages']
        self.assertEqual(entry['engine'], '>=6.0.7')
        self.assertEqual(entry['url'], f'{release.BASE}/{self.tag}/{archive.name}')
        self.assertEqual(entry['dependencies'], {'com.unity.modules.audio': '1.0.0'})
        self.assertEqual(archive.stat().st_size, entry['size'])
        self.assertEqual((self.dist / f'{archive.name}.sha256').read_text().split(),
                         [entry['sha256'], archive.name])

    def test_invalid_metadata_and_links(self):
        for tag in ['com.unity.example@1.0.0', 'com.unbound.invalid/../../x@1.0.0',
                    'com.unbound.example@latest', 'com.unbound.example@1.1.0']:
            with self.assertRaises(ValueError):
                release.pack(tag, self.dist)
        data = json.loads(self.compat.read_text())
        for change in [dict(replaces='com.unity.modules.audio'), dict(supportedVersions='2.x'),
                       dict(engine='invalid')]:
            self.compat.write_text(json.dumps(dict(data, **change)))
            with self.assertRaises(ValueError):
                release.pack(self.tag, self.dist)
        self.compat.write_text(json.dumps(data))
        (self.source / 'linked').symlink_to(self.manifest)
        with self.assertRaisesRegex(ValueError, 'Unsafe'):
            release.pack(self.tag, self.dist)

    def test_resolve_by_manifest_skip_internal_folders_and_reject_ambiguity(self):
        named = self.source.with_name('com.unbound.example@2.0')
        self.source.rename(named)
        first = release.pack(self.tag, self.dist)
        for name in ('Tests', 'Tests~', 'ThirdParty', 'QA', 'private'):
            (named / name).mkdir()
            (named / name / 'private.json').write_text('{}')
            (named / f'{name}.meta').touch()
        self.assertEqual(first, release.pack(self.tag, self.dist))
        self.source.mkdir()
        self.manifest.write_bytes((named / 'package.json').read_bytes())
        with self.assertRaisesRegex(ValueError, 'found 2'):
            release.pack(self.tag, self.dist)

    def test_preserve_nested_third_party_sources_and_exclude_top_level(self):
        (self.source / 'ThirdParty').mkdir()
        (self.source / 'ThirdParty' / 'private.json').write_text('{}')
        (self.source / 'ThirdParty.meta').touch()
        (self.source / 'vendor').mkdir()
        (self.source / 'vendor' / 'internal.txt').write_text('internal')
        nested = self.source / 'Runtime' / 'ThirdParty'
        nested.mkdir(parents=True)
        (nested / 'clipper.cs').write_text('namespace ClipperLib {}\n')
        (nested / 'clipper.cs.meta').touch()

        release.pack(self.tag, self.dist)
        archive = self.dist / 'com.unbound.example-1.0.0.tar.gz'
        with tarfile.open(archive) as package:
            names = package.getnames()
        self.assertIn('package/Runtime/ThirdParty/clipper.cs', names)
        self.assertIn('package/Runtime/ThirdParty/clipper.cs.meta', names)
        self.assertNotIn('package/ThirdParty/private.json', names)
        self.assertNotIn('package/ThirdParty.meta', names)
        self.assertNotIn('package/vendor/internal.txt', names)

    def test_license_requirements(self):
        data = json.loads(self.manifest.read_text())
        for license_id in ['', 'proprietary text', 'mit']:
            self.manifest.write_text(json.dumps(dict(data, license=license_id)))
            with self.assertRaisesRegex(ValueError, 'SPDX'):
                release.pack(self.tag, self.dist)
        self.manifest.write_text(json.dumps(dict(data, license='Apache-2.0')))
        self.assertEqual(release.pack(self.tag, self.dist)['packages'][0]['license'], 'Apache-2.0')
        (self.source / 'LICENSE.md').unlink()
        with self.assertRaisesRegex(ValueError, 'LICENSE'):
            release.pack(self.tag, self.dist)

    def test_verify_keep_versions_and_refuse_overwrite(self):
        doc = registry.decode(registry.encode(release.pack(self.tag, self.dist)))
        previous = dict(schema=1, packages=[dict(doc['packages'][0], version='0.9.0', sha256='0'*64)])
        file = self.dist / 'com.unbound.example-1.0.0.tar.gz'
        with patch.object(registry, 'fetch', return_value=registry.fetch(file.as_uri())):
            merged = release.promote(previous, doc, self.tag)
            release.promote(merged, doc, self.tag)
            self.assertEqual([r['version'] for r in merged['packages']], ['0.9.0', '1.0.0'])
            altered = json.loads(json.dumps(doc))
            altered['packages'][0]['engine'] = '>=9.0.0'
            with self.assertRaisesRegex(ValueError, 'Cannot replace'):
                release.promote(merged, altered, self.tag)
        with patch.object(registry, 'fetch', return_value={}):
            with self.assertRaisesRegex(ValueError, 'published archive'):
                release.promote(merged, doc, self.tag)

    def test_promote_replace_existing_version_and_default_rejection(self):
        first = registry.decode(registry.encode(release.pack(self.tag, self.dist)))
        file = self.dist / 'com.unbound.example-1.0.0.tar.gz'
        first_fetch = registry.fetch(file.as_uri())

        # Create an updated archive for the exact same (name, version).
        (self.source / 'Runtime').mkdir()
        (self.source / 'Runtime' / 'Updated.cs').write_text('public class Updated {}\n')
        updated = registry.decode(registry.encode(release.pack(self.tag, self.dist)))
        updated_fetch = registry.fetch(file.as_uri())
        self.assertNotEqual(first['packages'][0]['sha256'], updated['packages'][0]['sha256'])

        other_before = dict(first['packages'][0], version='0.9.0', sha256='0' * 64)
        other_after = dict(first['packages'][0], version='2.0.0', sha256='f' * 64)
        index = dict(schema=1, packages=[other_before, first['packages'][0], other_after])

        # Default (replace=False) must still reject replacing an existing version without mutating.
        with patch.object(registry, 'fetch', return_value=updated_fetch):
            with self.assertRaisesRegex(ValueError, 'Cannot replace'):
                release.promote(index, updated, self.tag)
            self.assertEqual(index['packages'][1], first['packages'][0])

            # With replace=True, replaces the existing (name, version) in place.
            replaced = release.promote(index, updated, self.tag, replace=True)
            self.assertEqual([p['version'] for p in replaced['packages']], ['0.9.0', '1.0.0', '2.0.0'])
            self.assertEqual(replaced['packages'][1], updated['packages'][0])

            # Idempotent re-promotion with identical entry works with and without replace.
            self.assertEqual(release.promote(replaced, updated, self.tag, replace=True), replaced)
            self.assertEqual(release.promote(replaced, updated, self.tag), replaced)

            # Still rejects duplicate sha256 against a different package/version without mutating.
            colliding = json.loads(json.dumps(first))
            colliding['packages'][0]['sha256'] = 'f' * 64
            with patch.object(registry, 'fetch',
                              return_value=dict(size=colliding['packages'][0]['size'], sha256='f' * 64)):
                with self.assertRaisesRegex(ValueError, 'Duplicate package archive'):
                    release.promote(replaced, colliding, self.tag, replace=True)
            self.assertEqual(replaced['packages'][1], updated['packages'][0])

        # Appending a brand new version also succeeds when replace=True.
        fresh = dict(schema=1, packages=[other_before])
        with patch.object(registry, 'fetch', return_value=first_fetch):
            appended = release.promote(fresh, first, self.tag, replace=True)
            self.assertEqual([p['version'] for p in appended['packages']], ['0.9.0', '1.0.0'])

    def test_cli_promote_replace_flag(self):
        doc = release.pack(self.tag, self.dist)
        receipt_bytes = registry.encode(doc)

        class _FakeResponse(io.BytesIO):
            def __enter__(self):
                return self

            def __exit__(self, *exc):
                return False

        with (patch.object(sys, 'argv', ['release.py', 'promote', '--tag', self.tag, '--replace']),
              patch.object(release.urllib.request, 'urlopen', return_value=_FakeResponse(receipt_bytes)),
              patch.object(registry, 'previous_index', return_value=('abc123', dict(schema=1, packages=[]))),
              patch.object(release, 'promote', return_value=doc) as mock_promote,
              patch.object(registry, 'publish') as mock_publish):
            release.main()
            mock_promote.assert_called_once_with(dict(schema=1, packages=[]), doc, self.tag, replace=True)
            mock_publish.assert_called_once_with(doc, 'abc123', self.tag)

        with (patch.object(sys, 'argv', ['release.py', 'promote', '--tag', self.tag]),
              patch.object(release.urllib.request, 'urlopen', return_value=_FakeResponse(receipt_bytes)),
              patch.object(registry, 'previous_index', return_value=('abc123', dict(schema=1, packages=[]))),
              patch.object(release, 'promote', return_value=doc) as mock_promote,
              patch.object(registry, 'publish')):
            release.main()
            mock_promote.assert_called_once_with(dict(schema=1, packages=[]), doc, self.tag, replace=False)

        with (patch.object(sys, 'argv', ['release.py', 'pack', '--tag', self.tag, '--replace']),
              patch('sys.stderr', new=io.StringIO())):
            with self.assertRaises(SystemExit) as ctx:
                release.main()
            self.assertEqual(ctx.exception.code, 2)

    def test_dll_allowlist(self):
        runtime = self.source / 'Runtime'
        runtime.mkdir()
        unknown = runtime / 'Unknown.dll'
        unknown.write_bytes(b'MZ')
        with self.assertRaisesRegex(ValueError, 'Unsafe'):
            release.pack(self.tag, self.dist)
        unknown.unlink()

        allowed_pkg = self.source.parent / 'com.unbound.newtonsoft-json'
        allowed_pkg.mkdir()
        (allowed_pkg / 'LICENSE.md').write_text('MIT')
        (allowed_pkg / 'package.json').write_text(json.dumps(dict(
            name='com.unbound.newtonsoft-json', version='3.2.1', license='MIT')))
        (allowed_pkg / 'unbound-compat.json').write_text(json.dumps(dict(
            schemaVersion=1, replaces='com.unity.nuget.newtonsoft-json',
            compatVersion='3.2.1', supportedVersions='>=3.0.0 <4.0.0')))
        (allowed_pkg / 'Runtime').mkdir()
        (allowed_pkg / 'Runtime' / 'Newtonsoft.Json.dll').write_bytes(b'MZ')
        packed = release.pack('com.unbound.newtonsoft-json@3.2.1', self.dist)
        self.assertEqual(packed['packages'][0]['name'], 'com.unbound.newtonsoft-json')
        archive = self.dist / 'com.unbound.newtonsoft-json-3.2.1.tar.gz'
        with tarfile.open(archive) as package:
            self.assertIn('package/Runtime/Newtonsoft.Json.dll', package.getnames())

    def test_prerelease_compat_and_supported_versions(self):
        data = json.loads(self.compat.read_text())
        self.compat.write_text(json.dumps(dict(
            data, compatVersion='0.70.0-preview.7', supportedVersions='>=0.0.1 <1.0.0')))
        entry = release.pack(self.tag, self.dist)['packages'][0]
        self.assertEqual(entry['compatVersion'], '0.70.0-preview.7')

        self.compat.write_text(json.dumps(dict(
            data, compatVersion='2.0.0-preview.25', supportedVersions='>=2.0.0-preview.1 <3.0.0')))
        entry = release.pack(self.tag, self.dist)['packages'][0]
        self.assertEqual(entry['supportedVersions'], '>=2.0.0-preview.1 <3.0.0')

        self.compat.write_text(json.dumps(dict(
            data, compatVersion='1.0.0-preview.1', supportedVersions='>=0.0.1 <1.0.0')))
        with self.assertRaisesRegex(ValueError, 'outside supportedVersions'):
            release.pack(self.tag, self.dist)


if __name__ == '__main__':
    unittest.main()
