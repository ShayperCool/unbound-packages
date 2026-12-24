// Clean-room scalar fallback wave/thread helpers for ShaderLibrary/ThreadingEmuImpl.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_THREADINGEMUIMPL_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_THREADINGEMUIMPL_HLSL_INCLUDED

uint UnboundWaveGetLaneCount() { return 1u; }
uint UnboundWaveGetLaneIndex() { return 0u; }
bool UnboundWaveIsFirstLane()  { return true; }

#endif
