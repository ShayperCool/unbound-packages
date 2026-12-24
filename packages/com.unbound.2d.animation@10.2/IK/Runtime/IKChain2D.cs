using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace UnityEngine.U2D.IK
{
    [Serializable]
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public class IKChain2D
    {
        [FormerlySerializedAs("m_Target")]
        [SerializeField]
        private Transform m_EffectorTransform;

        [FormerlySerializedAs("m_Effector")]
        [SerializeField]
        private Transform m_TargetTransform;

        [SerializeField]
        private int m_TransformCount;

        [SerializeField]
        private Transform[] m_Transforms;

        [SerializeField]
        private Quaternion[] m_DefaultLocalRotations;

        [SerializeField]
        private Quaternion[] m_StoredLocalRotations;

        protected float[] m_Lengths;

        public Transform effector
        {
            get => m_EffectorTransform;
            set => m_EffectorTransform = value;
        }

        public Transform target
        {
            get => m_TargetTransform;
            set => m_TargetTransform = value;
        }

        public Transform[] transforms => m_Transforms;

        public Transform rootTransform
        {
            get
            {
                if (m_Transforms != null && m_Transforms.Length > 0 && m_Transforms.Length == m_TransformCount)
                    return m_Transforms[0];
                return null;
            }
        }

        public int transformCount
        {
            get => m_TransformCount;
            set => m_TransformCount = Math.Max(0, value);
        }

        public bool isValid => Validate();

        public float[] lengths
        {
            get
            {
                if (isValid)
                {
                    PrepareLengths();
                    return m_Lengths;
                }
                return null;
            }
        }

        private bool Validate()
        {
            if (m_EffectorTransform == null)
                return false;
            if (m_TransformCount < 2)
                return false;
            if (m_Transforms == null || m_Transforms.Length != m_TransformCount)
                return false;
            if (m_Transforms[m_TransformCount - 1] != m_EffectorTransform)
                return false;

            for (int i = 0; i < m_TransformCount; i++)
            {
                if (m_Transforms[i] == null)
                    return false;
            }

            for (int i = m_TransformCount - 1; i > 0; i--)
            {
                if (m_Transforms[i].parent != m_Transforms[i - 1])
                    return false;
            }

            if (m_TargetTransform != null && IKUtility.IsDescendentOf(m_TargetTransform, m_Transforms[0]))
                return false;

            return true;
        }

        public void Initialize()
        {
            if (m_EffectorTransform == null || m_TransformCount < 2)
                return;

            int maxCount = IKUtility.GetMaxChainCount(this);
            if (m_TransformCount > maxCount)
                m_TransformCount = maxCount;
            if (m_TransformCount < 2)
                return;

            if (m_Transforms == null || m_Transforms.Length != m_TransformCount)
                m_Transforms = new Transform[m_TransformCount];

            Transform cur = m_EffectorTransform;
            for (int i = m_TransformCount - 1; i >= 0; i--)
            {
                m_Transforms[i] = cur;
                cur = cur != null ? cur.parent : null;
            }

            if (m_DefaultLocalRotations == null || m_DefaultLocalRotations.Length != m_TransformCount)
                m_DefaultLocalRotations = new Quaternion[m_TransformCount];
            if (m_StoredLocalRotations == null || m_StoredLocalRotations.Length != m_TransformCount)
                m_StoredLocalRotations = new Quaternion[m_TransformCount];

            for (int i = 0; i < m_TransformCount; i++)
            {
                if (m_Transforms[i] != null)
                {
                    Quaternion lr = m_Transforms[i].localRotation;
                    m_DefaultLocalRotations[i] = lr;
                    m_StoredLocalRotations[i] = lr;
                }
            }

            PrepareLengths();
        }

        internal float[] preparedLengths => m_Lengths;

        internal void PrepareLengths()
        {
            if (m_Transforms == null || m_Transforms.Length < 2)
                return;

            int segCount = m_Transforms.Length - 1;
            if (m_Lengths == null || m_Lengths.Length != segCount)
                m_Lengths = new float[segCount];

            for (int i = 0; i < segCount; i++)
            {
                if (m_Transforms[i] != null && m_Transforms[i + 1] != null)
                {
                    // Sprite depth separates drawing layers and is not part of the segment.
                    Vector3 offset = m_Transforms[i + 1].localPosition;
                    offset.z = 0f;
                    m_Lengths[i] = m_Transforms[i].TransformVector(offset).magnitude;
                }
                else
                    m_Lengths[i] = 0f;
            }
        }

        public void RestoreDefaultPose(bool targetRotationIsConstrained)
        {
            if (m_Transforms == null)
                return;

            if (m_DefaultLocalRotations == null || m_DefaultLocalRotations.Length != m_TransformCount)
            {
                m_DefaultLocalRotations = new Quaternion[m_TransformCount];
                int capLimit = Math.Min(m_TransformCount, m_Transforms.Length);
                for (int i = 0; i < capLimit; i++)
                {
                    if (m_Transforms[i] != null)
                        m_DefaultLocalRotations[i] = m_Transforms[i].localRotation;
                }
                return;
            }

            int count = targetRotationIsConstrained ? m_TransformCount : m_TransformCount - 1;
            int limit = Math.Min(count, Math.Min(m_Transforms.Length, m_DefaultLocalRotations.Length));
            for (int i = 0; i < limit; i++)
            {
                if (m_Transforms[i] != null)
                    m_Transforms[i].localRotation = m_DefaultLocalRotations[i];
            }
        }

        public void StoreLocalRotations()
        {
            if (m_Transforms == null)
                return;

            if (m_StoredLocalRotations == null || m_StoredLocalRotations.Length != m_TransformCount)
                m_StoredLocalRotations = new Quaternion[m_TransformCount];

            int limit = Math.Min(m_TransformCount, m_Transforms.Length);
            for (int i = 0; i < limit; i++)
            {
                if (m_Transforms[i] != null)
                    m_StoredLocalRotations[i] = m_Transforms[i].localRotation;
            }
        }

        public void BlendFkToIk(float finalWeight, bool targetRotationIsConstrained)
        {
            if (m_Transforms == null || m_StoredLocalRotations == null)
                return;

            float w = Mathf.Clamp01(finalWeight);
            int count = targetRotationIsConstrained ? m_TransformCount : m_TransformCount - 1;
            int limit = Math.Min(count, Math.Min(m_Transforms.Length, m_StoredLocalRotations.Length));
            for (int i = 0; i < limit; i++)
            {
                if (m_Transforms[i] != null)
                    m_Transforms[i].localRotation = Quaternion.Slerp(m_StoredLocalRotations[i], m_Transforms[i].localRotation, w);
            }
        }
    }
}
