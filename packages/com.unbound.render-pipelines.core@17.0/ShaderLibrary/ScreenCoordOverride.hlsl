// Clean-room screen-coordinate override macros for ShaderLibrary/ScreenCoordOverride.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SCREENCOORDOVERRIDE_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SCREENCOORDOVERRIDE_HLSL_INCLUDED

#if defined(SCREEN_COORD_OVERRIDE)
    float4 _ScreenCoordScaleBias;
    float4 _ScreenSizeOverride;
    #define SCREEN_COORD_APPLY_SCALEBIAS(uv)  ((uv) * _ScreenCoordScaleBias.xy + _ScreenCoordScaleBias.zw)
    #define SCREEN_COORD_REMOVE_SCALEBIAS(uv) (((uv) - _ScreenCoordScaleBias.zw) / _ScreenCoordScaleBias.xy)
#else
    #define SCREEN_COORD_APPLY_SCALEBIAS(uv)  (uv)
    #define SCREEN_COORD_REMOVE_SCALEBIAS(uv) (uv)
#endif

#endif
