// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    public struct CameraState
    {
        public enum BlendHintValue
        {
            Nothing = 0,
            NoPosition = 1,
            NoOrientation = 2,
            NoTransform = 3,
            SphericalPositionBlend = 4,
            CylindricalPositionBlend = 8,
            RadialAimBlend = 16,
            IgnoreLookAtTarget = 32,
            NoLens = 64
        }

        public struct CustomBlendable
        {
            public UnityEngine.Object m_Custom;
            public float m_Weight;

            public CustomBlendable(UnityEngine.Object custom, float weight)
            {
                m_Custom = custom;
                m_Weight = weight;
            }
        }

        public static Vector3 kNoPoint = new Vector3(float.NaN, float.NaN, float.NaN);

        public LensSettings Lens;
        public Vector3 ReferenceUp;
        public Vector3 ReferenceLookAt;
        public Vector3 RawPosition;
        public Quaternion RawOrientation;
        public Vector3 PositionDampingBypass;
        public float ShotQuality;
        public Vector3 PositionCorrection;
        public Quaternion OrientationCorrection;
        public BlendHintValue BlendHint;

        private CustomBlendable mCustom0;
        private CustomBlendable mCustom1;
        private CustomBlendable mCustom2;
        private CustomBlendable mCustom3;
        private List<CustomBlendable> m_CustomOverflow;
        private int m_NumCustomBlendables;

        public bool HasLookAt => !ReferenceLookAt.IsNaN();

        public Vector3 CorrectedPosition => RawPosition + PositionCorrection;

        public Quaternion CorrectedOrientation => RawOrientation * OrientationCorrection;

        public Vector3 FinalPosition => RawPosition + PositionCorrection;

        public Quaternion FinalOrientation
        {
            get
            {
                if (Mathf.Abs(Lens.Dutch) > UnityVectorExtensions.Epsilon)
                    return CorrectedOrientation * Quaternion.AngleAxis(Lens.Dutch, Vector3.forward);
                return CorrectedOrientation;
            }
        }

        public readonly int NumCustomBlendables => m_NumCustomBlendables;

        public static CameraState Default
        {
            get
            {
                CameraState state = new CameraState
                {
                    Lens = LensSettings.Default,
                    ReferenceUp = Vector3.up,
                    ReferenceLookAt = kNoPoint,
                    RawPosition = Vector3.zero,
                    RawOrientation = Quaternion.identity,
                    PositionDampingBypass = Vector3.zero,
                    ShotQuality = 1f,
                    PositionCorrection = Vector3.zero,
                    OrientationCorrection = Quaternion.identity,
                    BlendHint = BlendHintValue.Nothing
                };
                return state;
            }
        }

        public CustomBlendable GetCustomBlendable(int index)
        {
            switch (index)
            {
                case 0: return mCustom0;
                case 1: return mCustom1;
                case 2: return mCustom2;
                case 3: return mCustom3;
                default: return m_CustomOverflow[index - 4];
            }
        }

        private int FindCustomBlendable(UnityEngine.Object custom)
        {
            if (m_NumCustomBlendables > 0 && mCustom0.m_Custom == custom) return 0;
            if (m_NumCustomBlendables > 1 && mCustom1.m_Custom == custom) return 1;
            if (m_NumCustomBlendables > 2 && mCustom2.m_Custom == custom) return 2;
            if (m_NumCustomBlendables > 3 && mCustom3.m_Custom == custom) return 3;
            if (m_CustomOverflow != null)
            {
                for (int i = 0; i < m_CustomOverflow.Count; ++i)
                    if (m_CustomOverflow[i].m_Custom == custom)
                        return i + 4;
            }
            return -1;
        }

        public void AddCustomBlendable(CustomBlendable b)
        {
            int index = FindCustomBlendable(b.m_Custom);
            if (index >= 0)
            {
                b.m_Weight += GetCustomBlendable(index).m_Weight;
            }
            else
            {
                index = m_NumCustomBlendables++;
            }

            switch (index)
            {
                case 0: mCustom0 = b; break;
                case 1: mCustom1 = b; break;
                case 2: mCustom2 = b; break;
                case 3: mCustom3 = b; break;
                default:
                    if (m_CustomOverflow == null)
                        m_CustomOverflow = new List<CustomBlendable>();
                    int overflowIdx = index - 4;
                    if (overflowIdx < m_CustomOverflow.Count)
                        m_CustomOverflow[overflowIdx] = b;
                    else
                        m_CustomOverflow.Add(b);
                    break;
            }
        }

        public static CameraState Lerp(CameraState stateA, CameraState stateB, float t)
        {
            t = Mathf.Clamp01(t);
            float adjustedT = t;

            CameraState state = new CameraState();

            if ((stateA.BlendHint & stateB.BlendHint & BlendHintValue.NoPosition) != 0)
                state.BlendHint |= BlendHintValue.NoPosition;
            if ((stateA.BlendHint & stateB.BlendHint & BlendHintValue.NoOrientation) != 0)
                state.BlendHint |= BlendHintValue.NoOrientation;
            if ((stateA.BlendHint & stateB.BlendHint & BlendHintValue.NoLens) != 0)
                state.BlendHint |= BlendHintValue.NoLens;

            if (((stateA.BlendHint | stateB.BlendHint) & BlendHintValue.SphericalPositionBlend) != 0)
                state.BlendHint |= BlendHintValue.SphericalPositionBlend;
            if (((stateA.BlendHint | stateB.BlendHint) & BlendHintValue.CylindricalPositionBlend) != 0)
                state.BlendHint |= BlendHintValue.CylindricalPositionBlend;

            // Lens
            if ((stateA.BlendHint & BlendHintValue.NoLens) != 0)
                state.Lens = stateB.Lens;
            else if ((stateB.BlendHint & BlendHintValue.NoLens) != 0)
                state.Lens = stateA.Lens;
            else
                state.Lens = LensSettings.Lerp(stateA.Lens, stateB.Lens, t);

            // ReferenceUp
            if (stateA.ReferenceUp == stateB.ReferenceUp)
            {
                state.ReferenceUp = stateA.ReferenceUp;
            }
            else
            {
                state.ReferenceUp = Vector3.Slerp(stateA.ReferenceUp, stateB.ReferenceUp, t);
                if (state.ReferenceUp.AlmostZero())
                    state.ReferenceUp = Vector3.up;
            }

            // Shot quality
            state.ShotQuality = Mathf.Lerp(stateA.ShotQuality, stateB.ShotQuality, t);

            // ReferenceLookAt
            state.ReferenceLookAt = kNoPoint;
            if (((stateA.BlendHint | stateB.BlendHint) & BlendHintValue.IgnoreLookAtTarget) == 0)
            {
                if (stateA.HasLookAt && stateB.HasLookAt)
                    state.ReferenceLookAt = Vector3.Lerp(stateA.ReferenceLookAt, stateB.ReferenceLookAt, t);
                else if (stateA.HasLookAt)
                    state.ReferenceLookAt = stateA.ReferenceLookAt;
                else if (stateB.HasLookAt)
                    state.ReferenceLookAt = stateB.ReferenceLookAt;
            }

            // Position
            if ((stateA.BlendHint & BlendHintValue.NoPosition) != 0)
            {
                state.RawPosition = stateB.RawPosition;
                state.PositionCorrection = stateB.PositionCorrection;
            }
            else if ((stateB.BlendHint & BlendHintValue.NoPosition) != 0)
            {
                state.RawPosition = stateA.RawPosition;
                state.PositionCorrection = stateA.PositionCorrection;
            }
            else
            {
                state.PositionCorrection = Vector3.Lerp(stateA.PositionCorrection, stateB.PositionCorrection, t);
                if (state.HasLookAt && ((stateA.BlendHint | stateB.BlendHint) & (BlendHintValue.SphericalPositionBlend | BlendHintValue.CylindricalPositionBlend)) != 0)
                {
                    Vector3 posA = stateA.RawPosition;
                    Vector3 posB = stateB.RawPosition;
                    Vector3 target = state.ReferenceLookAt;
                    Vector3 vA = posA - target;
                    Vector3 vB = posB - target;
                    if (((stateA.BlendHint | stateB.BlendHint) & BlendHintValue.CylindricalPositionBlend) != 0)
                    {
                        Vector3 up = state.ReferenceUp;
                        Vector3 hA = vA.ProjectOntoPlane(up);
                        Vector3 hB = vB.ProjectOntoPlane(up);
                        Vector3 h = UnityVectorExtensions.SlerpWithReferenceUp(hA, hB, t, up);
                        float y = Mathf.Lerp(Vector3.Dot(vA, up), Vector3.Dot(vB, up), t);
                        state.RawPosition = target + h + up * y;
                    }
                    else
                    {
                        state.RawPosition = target + UnityVectorExtensions.SlerpWithReferenceUp(vA, vB, t, state.ReferenceUp);
                    }
                }
                else
                {
                    state.RawPosition = Vector3.Lerp(stateA.RawPosition, stateB.RawPosition, t);
                }
            }

            // Orientation
            if ((stateA.BlendHint & BlendHintValue.NoOrientation) != 0)
            {
                state.RawOrientation = stateB.RawOrientation;
                state.OrientationCorrection = stateB.OrientationCorrection;
            }
            else if ((stateB.BlendHint & BlendHintValue.NoOrientation) != 0)
            {
                state.RawOrientation = stateA.RawOrientation;
                state.OrientationCorrection = stateA.OrientationCorrection;
            }
            else
            {
                state.OrientationCorrection = stateA.OrientationCorrection == stateB.OrientationCorrection
                    ? stateA.OrientationCorrection
                    : Quaternion.Slerp(stateA.OrientationCorrection, stateB.OrientationCorrection, t);
                if (state.HasLookAt && ((stateA.BlendHint | stateB.BlendHint) & BlendHintValue.RadialAimBlend) == 0
                    && ((stateA.BlendHint | stateB.BlendHint) & (BlendHintValue.SphericalPositionBlend | BlendHintValue.CylindricalPositionBlend)) != 0)
                {
                    Vector3 dir = state.ReferenceLookAt - state.FinalPosition;
                    if (!dir.AlmostZero())
                    {
                        Quaternion qTarget = Quaternion.LookRotation(dir, state.ReferenceUp);
                        Quaternion qA = stateA.RawOrientation;
                        Quaternion qB = stateB.RawOrientation;
                        Quaternion offsetA = Quaternion.Inverse(Quaternion.LookRotation(
                            (stateA.ReferenceLookAt - stateA.FinalPosition).AlmostZero() ? (qA * Vector3.forward) : (stateA.ReferenceLookAt - stateA.FinalPosition),
                            stateA.ReferenceUp)) * qA;
                        Quaternion offsetB = Quaternion.Inverse(Quaternion.LookRotation(
                            (stateB.ReferenceLookAt - stateB.FinalPosition).AlmostZero() ? (qB * Vector3.forward) : (stateB.ReferenceLookAt - stateB.FinalPosition),
                            stateB.ReferenceUp)) * qB;
                        state.RawOrientation = qTarget * Quaternion.Slerp(offsetA, offsetB, t);
                    }
                    else
                    {
                        state.RawOrientation = stateA.RawOrientation == stateB.RawOrientation
                            ? stateA.RawOrientation
                            : UnityQuaternionExtensions.SlerpWithReferenceUp(
                                stateA.RawOrientation, stateB.RawOrientation, adjustedT, state.ReferenceUp);
                    }
                }
                else
                {
                    state.RawOrientation = stateA.RawOrientation == stateB.RawOrientation
                        ? stateA.RawOrientation
                        : UnityQuaternionExtensions.SlerpWithReferenceUp(
                            stateA.RawOrientation, stateB.RawOrientation, adjustedT, state.ReferenceUp);
                }
            }

            // Custom blendables
            for (int i = 0; i < stateA.NumCustomBlendables; ++i)
            {
                CustomBlendable b = stateA.GetCustomBlendable(i);
                b.m_Weight *= (1f - t);
                if (b.m_Weight > UnityVectorExtensions.Epsilon)
                    state.AddCustomBlendable(b);
            }
            for (int i = 0; i < stateB.NumCustomBlendables; ++i)
            {
                CustomBlendable b = stateB.GetCustomBlendable(i);
                b.m_Weight *= t;
                if (b.m_Weight > UnityVectorExtensions.Epsilon)
                    state.AddCustomBlendable(b);
            }

            return state;
        }
    }
}
