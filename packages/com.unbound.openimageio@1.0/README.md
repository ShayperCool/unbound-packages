# com.unbound.openimageio

Clean-room Editor-only Unbound replacement package for `com.unity.bindings.openimageio` (`>=1.0.0 <2.0.0`).
Licensed under Apache-2.0.

## Scope & Native Binaries

`com.unity.bindings.openimageio` is strictly Editor-only (referenced by `com.unity.recorder` for AOV/EXR frame writing; stripped on player builds).
This package provides the clean-room `Unity.Bindings.OpenImageIO.Editor` assembly and `OiioWrapper` API surface without bundling any proprietary binaries.
Managed helpers (`IntPtrToManagedArray<T>`, `Tex2DFromImageHeader`) work out of the box; native disk I/O (`ReadImage`, `WriteImage`, `FreeAllocatedMemory`) invokes an optional upstream-built `OIIOBindings` shared library linked against OpenImageIO (Apache-2.0) and throws an explicit `DllNotFoundException` if absent.
