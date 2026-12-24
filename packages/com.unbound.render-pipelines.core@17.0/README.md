# com.unbound.render-pipelines.core (17.0)

Clean-room MIT-licensed replacement for `com.unity.render-pipelines.core` (`17.0.4`).

Provides:
- Zero-allocation Volume system (`VolumeManager`, `Volume`, `VolumeProfile`, `VolumeStack`, `VolumeParameter<T>`)
- Scalable `RTHandleSystem`, `RTHandles`, `BufferedRTHandleSystem`, `DynamicResolutionHandler`
- Native Render Pass `RenderGraph` with O(V+E) backward-reachability pass culling, transient RT pooling, and `ContextContainer`
- `Blitter`, `CoreUtils`, `ConstantBuffer<T>`, `DynamicArray<T>`, object/collection pools, `ProfilingSampler`/`ProfilingScope`
- GPU Resident Drawer runtime types, Adaptive Probe Volumes surface, and clean-room core HLSL `ShaderLibrary/`

## Core 17 rendering checks

The package tests use GPU readbacks on Vulkan and OpenGL Core. The comparison
provider is Core 17 on the same runtime with the 6000.0.71f1 project profile.
The measurements describe that combination. They do not establish Editor
equivalence or full-scene parity.

- The [STP manual](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/stp/stp-upscaler.html)
  and [motion vector manual](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/features/motion-vectors.html)
  describe temporal accumulation and screen motion. The projection index,
  signed root quantization and history weighting are measured or inferred
  details. Explicit views supplied a zero-based sample index. Legacy mono
  submissions supplied the one-based camera frame. The tests exercise both.
  Two independent eight-frame readbacks of four moving and stationary bands
  at each scale supply the phase references in STPReconstructionTests.
  Error is measured against the corresponding shifted analytic signal over
  the interior of each band. Each 32 by 8 tile covers a complete period.
- [World position reconstruction](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/writing-shaders-urp-reconstruct-world-position.html)
  starts from screen UV and device depth. The homogeneous overload accepts
  clip coordinates directly. ColorTransferTests compares both routes with
  non-unit clip w. The [tone mapping manual](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing-tonemapping.html)
  identifies the grading modes. Component-wise ACEScc, the SDR fit and the
  output shoulder were checked separately against FP32 readbacks. A texture
  with distinct mip colors distinguishes implicit bias from fixed LOD.
- The [DOTS property macros](https://docs.unity3d.com/6000.0/Documentation/Manual/dots-instancing-shaders-macros.html)
  distinguish a shared raw value from a defaulted material value. The
  [batch layout](https://docs.unity3d.com/6000.0/Documentation/Manual/batch-renderer-group-creating-batches.html)
  uses byte offsets, a 64-byte zero page and column-packed affine matrices.
  ResidentDrawerTests checks asymmetric transforms, previous matrices,
  duplicate submission order, ambient coefficients and material fallback.

### Direct resident submissions

A pipeline with a raw-buffer batch target can retain a GPUResidentBatcher per
mesh, submesh, material and pass. The owner supplies validated instance data
and metadata, sets the draw state, and records any changed word ranges and
visible indices into the same command buffer as the post-cull draw. Index
values refer to the producer's source arrays. Keep the batch alive through
execution, then dispose it when the owner releases the mesh or pipeline.
An empty list issues no draw. OpenGL Core's constant-buffer batch target
keeps ordinary rendering active, as observed with the reference provider.

This path requires a pipeline producer for culled batches. It does not
enumerate scene renderers, take over their LOD selection, or implement
indirect occlusion. The [resident drawer manual](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/gpu-resident-drawer.html)
describes those broader integration requirements. A command-buffer-only
submission refreshes ambient state without synthesizing scene draws.
