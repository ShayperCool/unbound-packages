# Unbound Scriptable Build Pipeline (`com.unbound.scriptablebuildpipeline`)

Clean-room MIT-licensed replacement for `com.unity.scriptablebuildpipeline` (2.6) built for the Unbound engine.

## Assemblies

- `Unity.ScriptableBuildPipeline` (Runtime): `CompatibilityAssetBundleManifest`, `BundleDetails`, `AssemblyUtility`.
- `Unity.ScriptableBuildPipeline.Editor` (Editor): `ContentPipeline`, `CompatibilityBuildPipeline`, `BuildTasksRunner`, `BuildContext`, `InjectContextAttribute`, `DefaultBuildTasks`, built-in build tasks, write operations, `BuildLog`, `BuildCache`, `HashingMethods` (`MD4`, `SpookyHash`), `LinkXmlGenerator`, `FileCompressor`, deterministic identifiers, and progress trackers.
