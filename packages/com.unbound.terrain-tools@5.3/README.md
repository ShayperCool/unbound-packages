# Unbound Terrain Tools (`com.unbound.terrain-tools`)

Clean-room MIT-licensed replacement package compatible with `com.unity.terrain-tools` (`>=5.0.0 <6.0.0`).

## Contents
- `Runtime/Unity.TerrainTools.asmdef`: Runtime `TerrainGroup` component.
- `Editor/Unity.TerrainTools.Editor.asmdef`: Editor brush framework, GPU `FilterStack`, `NoiseLib`, `RTUtils`/`RTHandle`/`RTHandleCollection`, erosion compute pipelines, `DetailUtility`, `MeshUtils`, `OptimizeHeightRange`, and Terrain Toolbox.
- `Shaders/` & `Editor/TerrainTools/Compute/`: Clean-room HLSL/CG shaders, compute shaders, and noise/visualization includes.
- `ExampleAssets/NoiseSettings/`: Clean-room procedural noise presets.
