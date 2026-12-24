using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Splines;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineSplineCart : MonoBehaviour, ISplineReferencer
    {
        [SerializeField]
        [FormerlySerializedAs("SplineSettings")]
        private SplineSettings m_SplineSettings;

        public UpdateMethods UpdateMethod = UpdateMethods.Update;
        public SplineAutoDolly AutomaticDolly;
        public Transform TrackingTarget;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("SplinePosition")]
        private float m_LegacyPosition;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("PositionUnits")]
        private PathIndexUnit m_LegacyUnits;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("Spline")]
        private SplineContainer m_LegacySpline;

        public enum UpdateMethods
        {
            Update = 0,
            FixedUpdate = 1,
            LateUpdate = 2,
        }

        public CinemachineSplineCart() { }

        public SplineSettings SplineSettings => m_SplineSettings;

        public SplineContainer Spline
        {
            get => m_SplineSettings.Spline;
            set => m_SplineSettings.Spline = value;
        }

        public float SplinePosition
        {
            get => m_SplineSettings.Position;
            set => m_SplineSettings.Position = value;
        }

        public PathIndexUnit PositionUnits
        {
            get => m_SplineSettings.Units;
            set => m_SplineSettings.ChangeUnitPreservePosition(value);
        }

        private void Update()
        {
            if (UpdateMethod == UpdateMethods.Update)
                StepCart(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (UpdateMethod == UpdateMethods.FixedUpdate)
                StepCart(Time.fixedDeltaTime);
        }

        private void LateUpdate()
        {
            if (UpdateMethod == UpdateMethods.LateUpdate)
                StepCart(Time.deltaTime);
        }

        private void StepCart(float dt)
        {
            var container = m_SplineSettings.Spline;
            if (container == null || container.Spline == null || container.Spline.Count == 0)
                return;

            if (AutomaticDolly.Enabled && AutomaticDolly.Method != null && dt >= 0f)
            {
                if (!AutomaticDolly.Method.RequiresTrackingTarget || TrackingTarget != null)
                {
                    m_SplineSettings.Position = AutomaticDolly.Method.GetSplinePosition(
                        this, TrackingTarget, container, m_SplineSettings.Position, m_SplineSettings.Units, dt);
                }
            }

            float t = SplineSettings.ToNormalized(container, m_SplineSettings.Position, m_SplineSettings.Units);
            container.Evaluate(t, out float3 pos, out float3 tan, out float3 up);
            transform.position = (Vector3)pos;
            Vector3 fwd = (Vector3)tan;
            Vector3 upV = (Vector3)up;
            if (!fwd.AlmostZero())
                transform.rotation = Quaternion.LookRotation(fwd.normalized, upV.AlmostZero() ? Vector3.up : upV.normalized);
        }
    }
}
