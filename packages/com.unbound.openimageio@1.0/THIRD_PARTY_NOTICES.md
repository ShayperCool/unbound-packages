# Third-Party Notices

This package provides an independent, clean-room Editor-only C# wrapper compatible with
the `Unity.Bindings.OpenImageIO.Editor` API surface, licensed under Apache-2.0.

- **Referenced Upstream Project:** OpenImageIO (Academy Software Foundation)
- **Upstream Repository:** https://github.com/AcademySoftwareFoundation/OpenImageIO
- **Upstream License:** Apache License 2.0 (see `LICENSE.md`)
- **Native Binaries Status:** Editor-only package (never shipped in runtime player builds).
  No proprietary native binaries are bundled. To execute Editor-side EXR/OIIO disk read/write
  calls (e.g. from Recorder AOV export), compile the native `OIIOBindings` C-ABI shim from
  upstream OpenImageIO (Apache-2.0) for your host Editor platform.
