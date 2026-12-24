using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [AddComponentMenu("2D Animation/Fabrik Solver 2D")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/2DIK.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.IKFabrik.png")]
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    [Solver2DMenuAttribute("Chain (FABRIK)")]
    public sealed class FabrikSolver2D : Solver2D
    {
        private const float kMinTolerance = 0.001f;
        private const float kMaxTolerance = 0.1f;
        private const int kMinIterations = 1;
        private const int kMaxIterations = 50;

        [SerializeField]
        private IKChain2D m_Chain = new IKChain2D();

        [SerializeField]
        [Range(kMinIterations, kMaxIterations)]
        private int m_Iterations = 10;

        [SerializeField]
        [Range(kMinTolerance, kMaxTolerance)]
        private float m_Tolerance = 0.01f;

        [NonSerialized]
        private Vector2[] m_Positions;

        [NonSerialized]
        private float[] m_Lengths;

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

        protected override void OnValidate()
        {
            m_Iterations = Mathf.Clamp(m_Iterations, kMinIterations, kMaxIterations);
            m_Tolerance = Mathf.Clamp(m_Tolerance, kMinTolerance, kMaxTolerance);
            base.OnValidate();
        }

        protected override int GetChainCount() => 1;

        public override IKChain2D GetChain(int index) => m_Chain;

        protected override void DoPrepare()
        {
            int count = m_Chain.transformCount;
            if (m_Positions == null || m_Positions.Length != count)
                m_Positions = new Vector2[count];
            if (m_Lengths == null || m_Lengths.Length != count - 1)
                m_Lengths = new float[count - 1];

            Transform[] ts = m_Chain.transforms;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = GetPointOnSolverPlane(ts[i].position);
                m_Positions[i] = new Vector2(p.x, p.y);
            }

            for (int i = 0; i < count - 1; i++)
                m_Lengths[i] = Vector2.Distance(m_Positions[i], m_Positions[i + 1]);
        }

        protected override void DoUpdateIK(List<Vector3> targetPositions)
        {
            Vector3 tp = GetPointOnSolverPlane(targetPositions[0]);
            Vector2 targetPlane = new Vector2(tp.x, tp.y);

            if (!FABRIK2D.Solve(targetPlane, m_Iterations, m_Tolerance, m_Lengths, ref m_Positions))
                return;

            Transform[] ts = m_Chain.transforms;
            int count = m_Chain.transformCount;
            for (int i = 0; i < count - 1; i++)
            {
                Vector2 desiredPlaneDir = m_Positions[i + 1] - m_Positions[i];
                RotateBoneToPlaneDirection(ts[i], ts[i + 1], desiredPlaneDir.x, desiredPlaneDir.y);
            }
        }
    }
}
