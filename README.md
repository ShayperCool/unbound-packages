# Unbound Packages

This repository defines the delivery contract for independently versioned Unbound
implementations. It starts with no package sources or published versions. Engine and
Hub installers are released from [ShayperCool/unbound](https://github.com/ShayperCool/unbound).
Original Unity packages stay with their upstream provider.

## Package layout

Keep implementations in `packages/<name>/` or `packages/<name>@<major>.<minor>/`.
The tag must match the name and version in exactly one `package.json`. Multiple matches
or no match stop packaging. Each directory must contain these files.

| File | Required metadata |
| --- | --- |
| `package.json` | `name` beginning with `com.unbound.`, stable `version`, current SPDX `license` identifier such as `MIT` or `Apache-2.0` and optional `dependencies` mapping names to versions |
| `unbound-compat.json` | `schemaVersion` 1, `replaces` naming a Unity package, `compatVersion`, canonical `supportedVersions` such as `>=1.0.0 <2.0.0` and optional `engine` range (default `>=6.0.7`) |
| `LICENSE.md` | Full license text covering the implementation |

Keep the implementation, license and required metadata together. Exclude caches, build
outputs, linked paths, private material, third-party sources and files from Unity. Keep
`com.unity.modules.*` dependencies in the manifest. Built-in modules cannot be replaced.
The packer skips test, QA and vendor directories. Review every archive for provenance and
private artifacts before release. Regular files are packed recursively under a
single `package/` archive root, with stable order, permissions and timestamps.

## Local verification

Use Python 3.12 or newer in a virtual environment. Tests operate on temporary metadata
fixtures. The following commands run locally.

```sh
python3 -m pip install -r requirements.txt
python3 -B -m unittest discover -s tools
```

Once reviewed sources exist, substitute the actual name and version in this example.

```sh
python3 -B tools/release.py pack --tag com.unbound.example@1.0.0 --dist dist
```

This writes a single gzip tarball and SHA-256 checksum to `dist/` and prints the proposed
index entry. Use the generated archive for integration and compatibility checks.

## Release process

Restrict who can push release tags and approve the `release` environment. Enable
immutable releases and protect the `catalog` branch. Allow the workflow to create
and fast-forward it. GitHub repository permissions protect both the archives and
the checksums used by Hub.

1. Complete package review, license checks and the required deterministic compile,
   runtime and visual comparisons across the full 28-project reference suite.
2. Push a `<name>@<version>` tag from the reviewed commit. The workflow creates a draft
   with the archive, checksum and receipt. Inspect the exact draft artifacts and
   finish all release checks before publishing manually.
3. After publication the workflow verifies the receipt, fetches the public archive
   and verifies its size and digest before updating the static index. It preserves earlier
   versions and refuses to modify a released version. If propagation delays or concurrent
   releases interrupted indexing, run **Package release** manually with the published tag.

## Hub contract

The Hub fetches [the index](https://raw.githubusercontent.com/ShayperCool/unbound-packages/catalog/index.json).
Hub reads the JSON document directly over HTTPS and verifies the size and SHA-256 digest
of every downloaded archive before unpacking it. The initial schema has the shape
`{"schema":1,"packages":[]}`. Each entry has these fields.

| Field | Meaning |
| --- | --- |
| `name`, `version`, `license`, `dependencies` | Metadata from `package.json` |
| `replaces`, `compatVersion`, `supportedVersions`, `engine` | Replacement and compatibility rules |
| `url` | `https://github.com/ShayperCool/unbound-packages/releases/download/<name>@<version>/<name>-<version>.tar.gz` |
| `size`, `sha256` | Archive size in bytes and lowercase SHA-256 hex digest |
