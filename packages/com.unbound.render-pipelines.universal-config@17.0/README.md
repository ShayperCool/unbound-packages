# Unbound Universal RP Config (`com.unbound.render-pipelines.universal-config`)

Clean-room MIT-licensed replacement for `com.unity.render-pipelines.universal-config` (17.0) built for the Unbound engine.

## Assemblies

- `Unity.RenderPipelines.Universal.Config.Runtime` (Runtime): `UnityEngine.Rendering.Universal.ShaderOptions` compile-time visible-light limit constants (`k_MaxVisibleLightCountLowEndMobile`, `k_MaxVisibleLightCountMobile`, `k_MaxVisibleLightCountDesktop`) annotated with `[UnityEngine.Rendering.GenerateHLSL]`.

## Clean-Room Shader Includes

- `Runtime/ShaderConfig.cs.hlsl`: Clean-room HLSL include header guarded by `SHADERCONFIG_CS_HLSL` defining `MAX_VISIBLE_LIGHT_COUNT_LOW_END_MOBILE`, `MAX_VISIBLE_LIGHT_COUNT_MOBILE`, and `MAX_VISIBLE_LIGHT_COUNT_DESKTOP`.
