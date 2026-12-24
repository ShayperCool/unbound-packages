# Unbound Addressables (`com.unbound.addressables`)

Clean-room MIT-licensed replacement for `com.unity.addressables` (2.9) built for the Unbound engine.

## Assemblies

- `Unity.ResourceManager` (Runtime): Reference-counted async operation engine (`ResourceManager`, `AsyncOperationHandle`, `AsyncOperationHandle<TObject>`, `AsyncOperationBase<TObject>`, `GroupOperation`, providers, and pooling allocators).
- `Unity.Addressables` (Runtime): `Addressables` facade, `AssetReference` family, `AssetLabelReference`, `IResourceLocator`, `ResourceLocationMap`, binary and JSON `ContentCatalogData`, and `ContentCatalogProvider`.
- `Unity.Addressables.Editor` (Editor): `AddressableAssetSettings`, `AddressableAssetGroup`, `AddressableAssetEntry`, group schemas, profiles, data builders, and analyze rules.
- `Unity.AutoGroupGenerator.Editor` (Editor): Automatic asset dependency graph and group layout editor utilities.

## Clean-Room Assets

All Editor PNG icons, UXML layouts, and USS stylesheets included in this package were authored procedurally from scratch for Unbound under the MIT license.
