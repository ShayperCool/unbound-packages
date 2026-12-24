// Clean-room ShaderVariablesProbeVolumes constant buffer struct matching SPEC_V8_3D.md Section 2.1.4.
using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;

namespace UnityEngine.Rendering
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct ShaderVariablesProbeVolumes
    {
        public Vector4 _Offset_LayerCount;
        public Vector4 _MinLoadedCellInEntries_IndirectionEntryDim;
        public Vector4 _MaxLoadedCellInEntries_RcpIndirectionEntryDim;
        public Vector4 _PoolDim_MinBrickSize;
        public Vector4 _RcpPoolDim_XY;
        public Vector4 _MinEntryPos_Noise;
        public uint4 _EntryCount_X_XY_LeakReduction;
        public Vector4 _Biases_NormalizationClamp;
        public Vector4 _FrameIndex_Weights;
        public uint4 _ProbeVolumeLayerMask;
    }
}
