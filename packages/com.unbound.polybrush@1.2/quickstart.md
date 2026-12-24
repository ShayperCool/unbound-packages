# Unbound Polybrush Quickstart

Open the Polybrush window from **Tools > Polybrush > Polybrush Window** to sculpt meshes, smooth vertices, paint vertex colors, paint texture blend weights, or scatter prefabs across scene geometry.

## Mesh Storage Modes
- **Mesh**: Writes modified mesh data directly to `MeshFilter.sharedMesh` (or `SkinnedMeshRenderer.sharedMesh`).
- **Additional Vertex Stream**: Preserves the original `MeshFilter.sharedMesh` and applies sculpted/painted channels through `MeshRenderer.additionalVertexStreams`.

Use **Tools > Polybrush > Bake Vertex Streams** to export baked mesh assets.
