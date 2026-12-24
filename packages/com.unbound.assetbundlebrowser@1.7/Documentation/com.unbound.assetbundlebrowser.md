# Unbound AssetBundle Browser (`com.unbound.assetbundlebrowser`)

Clean-room Editor tooling for viewing, validating, editing, building, and inspecting AssetBundles.

## Opening the Window

Open **Window > AssetBundle Browser** in the Editor.

## Tabs

- **Configure:** Manage AssetBundle hierarchies, folders, variants, asset assignments, dependency analysis, and duplication/conflict diagnostics.
- **Build:** Configure build target, output directory, compression mode, and `BuildAssetBundleOptions`, then build AssetBundles through the active `ABDataSource`.
- **Inspect:** Load and inspect built AssetBundle files or folders in Edit Mode with variant-safe automatic unloading.

## Custom Data Sources

Implement `AssetBundleBrowser.AssetBundleDataSource.ABDataSource` and expose `public static List<ABDataSource> CreateDataSources()` to register custom bundle sources automatically.
