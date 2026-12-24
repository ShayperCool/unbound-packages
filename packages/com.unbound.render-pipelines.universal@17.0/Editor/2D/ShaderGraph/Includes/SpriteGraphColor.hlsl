#ifndef UNBOUND_URP_SPRITE_GRAPH_COLOR_INCLUDED
#define UNBOUND_URP_SPRITE_GRAPH_COLOR_INCLUDED

half4 SpriteGraphColor(SurfaceDescription surface)
{
    #if defined(URP_GRAPH_SPRITE_COLOR)
        return surface.SpriteColor;
    #else
        return half4(surface.BaseColor, surface.Alpha);
    #endif
}

#endif
