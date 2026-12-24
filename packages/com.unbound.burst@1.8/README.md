# Unbound Burst (`com.unbound.burst` 1.8)

Clean-room, MIT-licensed managed-first implementation of the `com.unity.burst` 1.8 public API for Unbound.

## Highlights
- Complete `Unity.Burst`, `Unity.Burst.CompilerServices`, and `Unity.Burst.Intrinsics` runtime API surface.
- Zero-allocation hot paths for cached `FunctionPointer<T>.Invoke`, `SharedStatic<T>.Data`, `BurstRuntime.GetHashCode32/64<T>()`, `Hint`, `Common.umul128`, vector union types (`v64`/`v128`/`v256`), and SIMD intrinsics.
- Hardware-accelerated managed `X86.*` intrinsics via `System.Runtime.Intrinsics` with exact portable scalar fallbacks.
- Full `SharedStatic<T>` integration with `Unity.Burst.LowLevel.BurstCompilerService.GetOrCreateSharedMemory`.
- Editor settings/menu compatibility (`Unity.Burst.Editor`) and isolated contract assemblies.
