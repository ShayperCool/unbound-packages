// MIT License - Clean-room Unbound Universal RP DOTS instancing pragma & include helper.
#ifndef UNIVERSAL_DOTS_PRAGMAS_INCLUDED
#define UNIVERSAL_DOTS_PRAGMAS_INCLUDED

#ifndef HAVE_VFX_MODIFICATION
    #pragma multi_compile _ DOTS_INSTANCING_ON
    #pragma target 4.5 DOTS_INSTANCING_ON
#endif

#if defined(DOTS_INSTANCING_ON)
    #define URP_DOTS_INSTANCING_ACTIVE 1
#else
    #define URP_DOTS_INSTANCING_ACTIVE 0
#endif


#endif
