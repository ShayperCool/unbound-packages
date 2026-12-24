using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [AddComponentMenu("2D Animation/Limb Solver 2D")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/2DIK.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.IKLimb.png")]
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    [Solver2DMenuAttribute("Limb")]
    public sealed class LimbSolver2D : Solver2D
    {
        [SerializeField]
        private IKChain2D m_Chain = new IKChain2D();

        [SerializeField]
        private bool m_Flip;

        [NonSerialized]
        private Vector3[] m_Positions = new Vector3[3];

        [NonSerialized]
        private float[] m_Angles = new float[2];

        public bool flip
        {
            get => m_Flip;
            set => m_Flip = value;
        }

        protected override int GetChainCount() => 1;

        public override IKChain2D GetChain(int index) => m_Chain;

        protected override bool DoValidate()
        {
            return m_Chain != null && m_Chain.transformCount == 3;
        }

        protected override void DoInitialize()
        {
            m_Chain.transformCount = 3;
        }

        protected override void DoPrepare()
        {
            Transform[] ts = m_Chain.transforms;
            if (ts == null || ts.Length < 3)
                return;

            if (m_Positions == null || m_Positions.Length != 3)
                m_Positions = new Vector3[3];
            if (m_Angles == null || m_Angles.Length != 2)
                m_Angles = new float[2];

            for (int i = 0; i < 3; i++)
                m_Positions[i] = ts[i].position;
        }

        private static float Heading(Vector3 direction)
        {
            direction.z = 0f;
            return Vector3.SignedAngle(Vector3.right, direction, Vector3.forward);
        }

        protected override void DoUpdateIK(List<Vector3> targetPositions)
        {
            Transform[] ts = m_Chain.transforms;
            Vector3 localTarget = ts[0].InverseTransformPoint(targetPositions[0]);
            localTarget.z = 0f;
            Vector3 goal = ts[0].TransformPoint(localTarget);
            if (!Limb.Solve(goal, m_Chain.preparedLengths, m_Positions, ref m_Angles))
                return;

            // Measure the bend in world units, then aim each joint in its own local frame.
            float upper = Heading(localTarget) - Heading(ts[1].localPosition) + (m_Flip ? -m_Angles[0] : m_Angles[0]);
            ts[0].localRotation *= Quaternion.AngleAxis(upper, Vector3.forward);
            float lower = Heading(ts[1].InverseTransformPoint(goal)) - Heading(ts[2].localPosition);
            ts[1].localRotation *= Quaternion.AngleAxis(lower, Vector3.forward);
        }
    }
}
