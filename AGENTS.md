# AGENTS.md

## Hard rule: NEVER bump `com.unbound.*` package versions

- **NEVER bump `"version"` in `package.json` for any `com.unbound.*` package.**
  Keep `"version"` in `package.json` equal to the exact original Unity package version
  (`compatVersion` in `unbound-compat.json`, or the stable `X.Y.Z` base when `compatVersion`
  includes a `-preview` prerelease suffix).
- Do not create synthetic bumped patch versions, tags, GitHub Releases, or duplicate
  `(name, major.minor)` entries in `refs/heads/catalog`.
- When updating an already-published package pre-launch, **re-publish and replace it in place**
  under its original `<name>@<original-version>` tag:
  1. Commit and push the reviewed package changes on `main` (Conventional Commits) after running
     `python3 -B -m unittest discover -s tools`.
  2. Pack the updated tarball, checksum, and receipt:
     ```sh
     python3 -B tools/release.py receipt --tag <name>@<original-version> --dist <tmp-dir>
     ```
  3. Force-update the git tag to the reviewed `main` commit:
     ```sh
     git tag -f <name>@<original-version> HEAD
     git push -f origin refs/tags/<name>@<original-version>
     ```
  4. Replace the existing GitHub Release assets in place:
     ```sh
     gh release upload <name>@<original-version> <tmp-dir>/* --clobber \
       --repo ShayperCool/unbound-packages
     ```
  5. Replace the `refs/heads/catalog` entry in place (run sequentially to avoid catalog races):
     ```sh
     python3 -B tools/release.py promote --replace --tag <name>@<original-version>
     ```
     (Or dispatch the **Package release** workflow with `tag=<name>@<original-version>` and
     `replace=true`.)
- Keep `tools/release.py promote` strict by default: omit `--replace` for normal first-time
  releases so accidental overwrites still fail loudly.
