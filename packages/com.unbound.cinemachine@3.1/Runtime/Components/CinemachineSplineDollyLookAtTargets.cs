using System;
using UnityEngine;
using UnityEngine.Splines;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineSplineDollyLookAtTargets : CinemachineComponentBase
    {
        public SplineData<Item> Targets = new SplineData<Item>();

        [Serializable]
        public partial struct Item
        {
            public Transform LookAt;
            public Vector3 Offset;
            public float Easing;

            public Vector3 WorldLookAt
            {
                get => LookAt != null ? LookAt.TransformPoint(Offset) : Offset;
                set => Offset = LookAt != null ? LookAt.InverseTransformPoint(value) : value;
            }
        }

        private CinemachineSplineDolly m_Dolly;

        public CinemachineSplineDollyLookAtTargets() { }

        public override bool IsValid => m_IsEnabled && Targets != null && Targets.Count > 0;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        public override void MutateCameraState(ref CameraState state, float deltaTime)
        {
            if (!IsValid)
                return;

            if (m_Dolly == null)
                m_Dolly = GetComponent<CinemachineSplineDolly>();
            if (m_Dolly == null || m_Dolly.Spline == null || m_Dolly.Spline.Spline == null)
                return;

            float t = SplineSettings.ToNormalized(m_Dolly.Spline, m_Dolly.CameraPosition, m_Dolly.PositionUnits);
            float queryIdx = SplineSettings.FromNormalized(m_Dolly.Spline, t, Targets.PathIndexUnit);
            Vector3 lookPos;
            int count = Targets.Count;
            if (count == 1)
            {
                lookPos = Targets[0].Value.WorldLookAt;
            }
            else if (queryIdx <= Targets[0].Index)
            {
                lookPos = Targets[0].Value.WorldLookAt;
            }
            else if (queryIdx >= Targets[count - 1].Index)
            {
                lookPos = Targets[count - 1].Value.WorldLookAt;
            }
            else
            {
                int idxA = 0;
                int idxB = count - 1;
                for (int i = 0; i < count - 1; i++)
                {
                    if (Targets[i].Index <= queryIdx && Targets[i + 1].Index >= queryIdx)
                    {
                        idxA = i;
                        idxB = i + 1;
                        break;
                    }
                }
                var a = Targets[idxA];
                var b = Targets[idxB];
                float span = b.Index - a.Index;
                float u = span > 1e-5f ? Mathf.Clamp01((queryIdx - a.Index) / span) : 0f;
                float ease = Mathf.Clamp01(a.Value.Easing);
                if (ease > 0f)
                {
                    float s = u * u * (3f - 2f * u);
                    u = Mathf.Lerp(u, s, ease);
                }
                lookPos = Vector3.Lerp(a.Value.WorldLookAt, b.Value.WorldLookAt, u);
            }

            state.ReferenceLookAt = lookPos;
            Vector3 dir = lookPos - state.RawPosition;
            if (dir.sqrMagnitude > Epsilon * Epsilon)
                state.RawOrientation = Quaternion.LookRotation(dir, state.ReferenceUp);
        }
    }
}
