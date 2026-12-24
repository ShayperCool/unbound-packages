# Unbound Shader Graph (`com.unbound.shadergraph`)

Clean-room MIT-licensed replacement for `com.unity.shadergraph` (17.0) built for the Unbound engine.

## Assemblies

- `Unity.RenderPipelines.ShaderGraph.ShaderGraphLibrary` (Runtime): Anchors the `ShaderGraphLibrary/` virtual HLSL include library (`Functions.hlsl`, `GeometricTools.hlsl`, `LODDitheringTransition.hlsl`, `ShaderConfig.cs.hlsl`, `ShaderVariables*.hlsl`, `Nature/SpeedTree*.hlsl`).
- `Unity.ShaderGraph.Utilities` (Editor): Internal enum, generation attribute, and `StringBuilder` helpers.
- `Unity.ShaderGraph.Editor` (Editor): Graph data model, JSON multi-object serialization, Target/SubTarget code generation framework, `ShaderGraphImporter` / `ShaderSubGraphImporter`, `ShaderGraphMetadata`, `ShaderGraphProjectSettings`, and material ShaderGUIs.

## Clean-Room Assets

All HLSL shader libraries, package shaders (`Hidden/BlitNoAlpha`, `Hidden/Checkerboard`, `Hidden/Shader Graph/FallbackError`), procedural Editor icons, USS stylesheets, UXML layouts, and default heatmap/subgraph assets were authored cleanly from scratch for Unbound under the MIT license.
