# Unbound 2D Common (`com.unbound.2d.common`)

Clean-room MIT-licensed replacement for `com.unity.2d.common` (9.1) built for the Unbound engine.

## Assemblies

- `Unity.2D.Common.Runtime` (Runtime): 2D planar straight-line graph sanitization, constrained Delaunay triangulation, adaptive area refinement, Laplacian smoothing, convex bounding hull (`UTess`), and unmanaged auto-growing container (`Array<T>`).
- `Unity.InternalAPIEngineBridge.001` (Runtime): Engine bridge forwarding sprite deformation buffers, local AABB updates, IMGUI clip queries, bit-exact float/int conversions, and Editor UIElements pseudo-state helpers.
- `Unity.2D.Common.Editor` (Editor): `ImagePacker` rectangle/RGBA buffer bin packer and blitter, `TextureGeneratorHelper` and typed settings models, `InspectorUtils`, `SettingsWindowUtils`, and `VisualElementExtensions`.
- `Unity.InternalAPIEditorBridge.001` (Editor): Editor bridge for sprite outline generation, shortcut contexts, lock tracking, asset previews, animation state queries, and texture platform settings helpers.
- `Unity.2D.Common.Path.Editor` (Editor): Editable 2D path/spline/polygon models, `ScriptablePath`, Scene-view `PathEditorTool<T>`, inspectors, and `Handles`-based drawing abstractions.
- `ScriptablePacker` (Editor): Custom `ScriptablePacker` implementation and default packer asset.

## Clean-Room Assets

All Editor icons and scriptable assets included in this package were authored procedurally from scratch for Unbound under the MIT license.
