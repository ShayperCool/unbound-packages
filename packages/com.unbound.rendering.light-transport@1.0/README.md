# Unbound Light Transport Library (`com.unbound.rendering.light-transport`)

Clean-room MIT-licensed replacement for `com.unity.rendering.light-transport` (1.0) built for the Unbound engine.

## Assemblies

- `Unity.Rendering.LightTransport.Runtime` (Runtime, excluding WebGL): Unified Ray Tracing (`RayTracingContext`, `AccelStructAdapter`, `GeometryPool`, `BlockAllocator`, `TerrainToMesh`, Compute BVH2 & Hardware backends) and Quasi-Random / Sobol Blue-Noise Sampling (`SobolData`, `SamplingResources`).
- `Unity.Rendering.LightTransport.Editor` (Editor): `.urtshader` `UnifiedRTShaderImporter` and `ShaderTemplates`.

## Clean-Room Assets

All shaders, compute kernels, HLSL include libraries, and procedural Sobol blue-noise lookup textures (`RankingTile256SPP.png`, `ScramblingTile256SPP.png`, `SobolOwenScrambled256.png`) were authored from scratch for Unbound under the MIT license.
