# Unbound 2D Animation (`com.unbound.2d.animation`)

Clean-room MIT-licensed replacement for `com.unity.2d.animation` (10.2) built for the Unbound engine.

## Assemblies

- `Unity.2D.Animation.Runtime`: Skeletal sprite deformation (`SpriteSkin`, batched CPU/GPU deformation coordinator with reference-counted `SKINNED_SPRITE` keyword tracking), Sprite Swap (`SpriteLibraryAsset`, `SpriteLibrary`, `SpriteResolver`), and `SkeletonAsset`.
- `Unity.2D.IK.Runtime`: 2D Inverse Kinematics (`IKManager2D`, `Solver2D`, `IKChain2D`, `CCDSolver2D`, `FabrikSolver2D`, `LimbSolver2D`, `CCD2D`, `FABRIK2D`, `Limb`, `IKUtility`, `Solver2DMenuAttribute`).
- `Unity.2D.Animation.Editor`: Character & main skeleton data provider contracts, `.spriteLib` `SpriteLibrarySourceAssetFactory` and `SpriteLibrarySourceAssetImporter`, custom inspectors, and clean-room hidden Editor shaders.
- `Unity.2D.IK.Editor`: `Solver2DEditor` and 2D IK component inspectors.

## Clean-Room Assets

All shaders, Editor icons, UXML layouts, USS stylesheets, and component icon descriptors included in this package were authored procedurally from scratch for Unbound under the MIT license.
