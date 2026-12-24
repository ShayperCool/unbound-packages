using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [AddComponentMenu("2D Animation/CCD Solver 2D")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/2DIK.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.IKCCD.png")]
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    [Solver2DMenuAttribute("Chain (CCD)")]
    public sealed class CCDSolver2D : Solver2D
    {
        private const float kMinTolerance = 0.001f;
        private const float kMaxTolerance = 0.1f;
        private const int kMinIterations = 1;
        private const int kMaxIterations = 50;
        private const float kMaxVelocity = 1f;

        [SerializeField]
        private IKChain2D m_Chain = new IKChain2D();

        [SerializeField]
        [Range(kMinIterations, kMaxIterations)]
        private int m_Iterations = 10;

        [SerializeField]
        [Range(kMinTolerance, kMaxTolerance)]
        private float m_Tolerance = 0.01f;

        [SerializeField]
        [Range(0f, 1f)]
        private float m_Velocity = 0.5f;

        [NonSerialized]
        private Vector3[] m_Positions;

        public int iterations
        {
            get => m_Iterations;
            set => m_Iterations = Mathf.Clamp(value, kMinIterations, kMaxIterations);
        }

        public float tolerance
        {
            get => m_Tolerance;
            set => m_Tolerance = Mathf.Clamp(value, kMinTolerance, kMaxTolerance);
        }

        public float velocity
        {
            get => m_Velocity;
            set => m_Velocity = Mathf.Clamp01(value);
        }

        protected override void OnValidate()
        {
            m_Iterations = Mathf.Clamp(m_Iterations, kMinIterations, kMaxIterations);
            m_Tolerance = Mathf.Clamp(m_Tolerance, kMinTolerance, kMaxTolerance);
            m_Velocity = Mathf.Clamp(m_Velocity, 0f, kMaxVelocity);
            base.OnValidate();
        }

        protected override int GetChainCount() => 1;

        public override IKChain2D GetChain(int index) => m_Chain;

        protected override void DoPrepare()
        {
            int count = m_Chain.transformCount;
            if (m_Positions == null || m_Positions.Length != count)
                m_Positions = new Vector3[count];

            Transform[] ts = m_Chain.transforms;
            for (int i = 0; i < count; i++)
                m_Positions[i] = ProjectToWorldPlane(ts[0], ts[i].position);
        }

        protected override void DoUpdateIK(List<Vector3> targetPositions)
        {
            Transform[] ts = m_Chain.transforms;
            Vector3 target = ProjectToWorldPlane(ts[0], targetPositions[0]);
            // The component maps the velocity slider to 1%..100% per iteration.
            float step = Mathf.Lerp(0.01f, 1f, m_Velocity);
            if (!CCD2D.Solve(target, GetPlaneForward(), m_Iterations, m_Tolerance, step, ref m_Positions))
                return;

            for (int i = 0; i < m_Chain.transformCount - 1; i++)
            {
                Vector3 local = ts[i].InverseTransformPoint(m_Positions[i + 1]);
                Vector3 child = ts[i + 1].localPosition;
                local.z = child.z = 0f;
                ts[i].localRotation *= Quaternion.AngleAxis(Vector3.SignedAngle(child, local, Vector3.forward), Vector3.forward);
            }
        }
    }
}
