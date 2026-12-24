using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    public partial struct CameraState
    {
        public LensSettings Lens;
        public Vector3 ReferenceUp;
        public Vector3 ReferenceLookAt;
        public Vector3 RawPosition;
        public Quaternion RawOrientation;
        public Vector3 PositionCorrection;
        public Quaternion OrientationCorrection;
        public float ShotQuality;
        public BlendHints BlendHint;
        public Quaternion RotationDampingBypass;

        internal CustomBlendableItems m_CustomBlendables;

        public static readonly Vector3 kNoPoint = new Vector3(float.NaN, float.NaN, float.NaN);

        public enum BlendHints
        {
            Nothing = 0,
            SphericalPositionBlend = 1,
            CylindricalPositionBlend = 2,
            ScreenSpaceAimWhenTargetsDiffer = 4,
            InheritPosition = 8,
            IgnoreLookAtTarget = 16,
            FreezeWhenBlendingOut = 32,
            NoPosition = 65536,
            NoOrientation = 131072,
            NoTransform = 196608,
            NoLens = 262144,
        }

        public partial struct CustomBlendableItems
        {
            public partial struct Item
            {
                public UnityEngine.Object Custom;
                public float Weight;
            }

            internal Item m_Item0;
            internal Item m_Item1;
            internal Item m_Item2;
            internal Item m_Item3;
            internal List<Item> m_Overflow;
            internal int m_NumItems;

            internal int NumItems => m_NumItems;

            internal Item GetItem(int index)
            {
                switch (index)
                {
                    case 0: return m_Item0;
                    case 1: return m_Item1;
                    case 2: return m_Item2;
                    case 3: return m_Item3;
                    default:
                        return m_Overflow != null && index - 4 < m_Overflow.Count ? m_Overflow[index - 4] : default;
                }
            }

            internal void Add(Item b)
            {
                int idx = FindIndex(b.Custom);
                if (idx >= 0)
                {
                    var cur = GetItem(idx);
                    cur.Weight += b.Weight;
                    SetItem(idx, cur);
                    return;
                }
                SetItem(m_NumItems++, b);
            }

            internal int FindIndex(UnityEngine.Object custom)
            {
                for (int i = 0; i < m_NumItems; i++)
                {
                    if (ReferenceEquals(GetItem(i).Custom, custom))
                        return i;
                }
                return -1;
            }

            private void SetItem(int index, Item item)
            {
                switch (index)
                {
                    case 0: m_Item0 = item; break;
                    case 1: m_Item1 = item; break;
                    case 2: m_Item2 = item; break;
                    case 3: m_Item3 = item; break;
                    default:
                        if (m_Overflow == null) m_Overflow = new List<Item>(4);
                        int oi = index - 4;
                        while (m_Overflow.Count <= oi) m_Overflow.Add(default);
                        m_Overflow[oi] = item;
                        break;
                }
            }
        }

        public static CameraState Default => new CameraState
        {
            Lens = LensSettings.Default,
            ReferenceUp = Vector3.up,
            ReferenceLookAt = kNoPoint,
            RawPosition = Vector3.zero,
            RawOrientation = Quaternion.identity,
            PositionCorrection = Vector3.zero,
            OrientationCorrection = Quaternion.identity,
            ShotQuality = 1f,
            BlendHint = BlendHints.Nothing,
            RotationDampingBypass = Quaternion.identity,
        };

        public void AddCustomBlendable(CustomBlendableItems.Item b)
        {
            m_CustomBlendables.Add(b);
        }

        public static CameraState Lerp(in CameraState stateA, in CameraState stateB, float t)
        {
            t = Mathf.Clamp01(t);
            CameraState state = Default;
            state.BlendHint = t < 0.5f ? stateA.BlendHint : stateB.BlendHint;

            bool noLensA = (stateA.BlendHint & BlendHints.NoLens) != 0;
            bool noLensB = (stateB.BlendHint & BlendHints.NoLens) != 0;
            if (noLensA && !noLensB) state.Lens = stateB.Lens;
            else if (noLensB && !noLensA) state.Lens = stateA.Lens;
            else state.Lens = LensSettings.Lerp(stateA.Lens, stateB.Lens, t);

            state.ReferenceUp = Vector3.Slerp(stateA.ReferenceUp, stateB.ReferenceUp, t);
            if (state.ReferenceUp.AlmostZero()) state.ReferenceUp = Vector3.up;

            // Interpolate position (respecting Spherical / Cylindrical blend hints when shared LookAt exists)
            bool hasLookAtA = stateA.HasLookAt();
            bool hasLookAtB = stateB.HasLookAt();
            if (hasLookAtA && hasLookAtB)
                state.ReferenceLookAt = Vector3.Lerp(stateA.ReferenceLookAt, stateB.ReferenceLookAt, t);
            else if (hasLookAtA)
                state.ReferenceLookAt = stateA.ReferenceLookAt;
            else if (hasLookAtB)
                state.ReferenceLookAt = stateB.ReferenceLookAt;

            Vector3 posA = stateA.GetCorrectedPosition();
            Vector3 posB = stateB.GetCorrectedPosition();
            bool noPosA = (stateA.BlendHint & BlendHints.NoPosition) != 0;
            bool noPosB = (stateB.BlendHint & BlendHints.NoPosition) != 0;

            if (noPosA && !noPosB)
            {
                state.RawPosition = posB;
            }
            else if (noPosB && !noPosA)
            {
                state.RawPosition = posA;
            }
            else if (hasLookAtA && hasLookAtB && ((stateA.BlendHint | stateB.BlendHint) & (BlendHints.SphericalPositionBlend | BlendHints.CylindricalPositionBlend)) != 0)
            {
                Vector3 pivot = state.ReferenceLookAt;
                Vector3 vA = posA - pivot;
                Vector3 vB = posB - pivot;
                if (((stateA.BlendHint | stateB.BlendHint) & BlendHints.CylindricalPositionBlend) != 0)
                {
                    Vector3 up = state.ReferenceUp;
                    float hA = Vector3.Dot(vA, up);
                    float hB = Vector3.Dot(vB, up);
                    Vector3 pA = vA - up * hA;
                    Vector3 pB = vB - up * hB;
                    state.RawPosition = pivot + UnityVectorExtensions.SlerpWithReferenceUp(pA, pB, t, up) + up * Mathf.Lerp(hA, hB, t);
                }
                else
                {
                    state.RawPosition = pivot + UnityVectorExtensions.SlerpWithReferenceUp(vA, vB, t, state.ReferenceUp);
                }
            }
            else
            {
                state.RawPosition = Vector3.Lerp(posA, posB, t);
            }

            // Orientation
            Quaternion rotA = stateA.GetCorrectedOrientation();
            Quaternion rotB = stateB.GetCorrectedOrientation();
            bool noRotA = (stateA.BlendHint & BlendHints.NoOrientation) != 0;
            bool noRotB = (stateB.BlendHint & BlendHints.NoOrientation) != 0;
            if (noRotA && !noRotB)
                state.RawOrientation = rotB;
            else if (noRotB && !noRotA)
                state.RawOrientation = rotA;
            else
                state.RawOrientation = UnityQuaternionExtensions.SlerpWithReferenceUp(rotA, rotB, t, state.ReferenceUp);

            state.PositionCorrection = Vector3.zero;
            state.OrientationCorrection = Quaternion.identity;
            state.ShotQuality = Mathf.Lerp(stateA.ShotQuality, stateB.ShotQuality, t);

            // Blend custom blendables (zero-alloc when <= 4 items)
            float wA = 1f - t;
            int nA = stateA.m_CustomBlendables.NumItems;
            for (int i = 0; i < nA; i++)
            {
                var item = stateA.m_CustomBlendables.GetItem(i);
                item.Weight *= wA;
                if (item.Weight > 0.0001f)
                    state.AddCustomBlendable(item);
            }
            int nB = stateB.m_CustomBlendables.NumItems;
            for (int i = 0; i < nB; i++)
            {
                var item = stateB.m_CustomBlendables.GetItem(i);
                item.Weight *= t;
                if (item.Weight > 0.0001f)
                    state.AddCustomBlendable(item);
            }

            return state;
        }
    }
}
