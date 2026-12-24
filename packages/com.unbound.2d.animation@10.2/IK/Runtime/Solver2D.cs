using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using UnityEngine.U2D.Common;

namespace UnityEngine.U2D.IK
{
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public abstract class Solver2D : MonoBehaviour, IPreviewable
    {
        [SerializeField]
        private bool m_ConstrainRotation = true;

        [FormerlySerializedAs("m_RestoreDefaultPose")]
        [SerializeField]
        private bool m_SolveFromDefaultPose = true;

        [SerializeField]
        [Range(0f, 1f)]
        private float m_Weight = 1f;

        [NonSerialized]
        private List<Vector3> m_TargetPositions;

        [NonSerialized]
        private Matrix4x4 m_PlaneWorldToLocal;

        [NonSerialized]
        private Matrix4x4 m_PlaneLocalToWorld;

        [NonSerialized]
        private Vector3 m_PlaneForward = Vector3.forward;

        [NonSerialized]
        private bool m_HasCachedPlane;

        public int chainCount => GetChainCount();

        public bool constrainRotation
        {
            get => m_ConstrainRotation;
            set => m_ConstrainRotation = value;
        }

        public bool solveFromDefaultPose
        {
            get => m_SolveFromDefaultPose;
            set => m_SolveFromDefaultPose = value;
        }

        public bool isValid => Validate();

        public bool allChainsHaveTargets
        {
            get
            {
                int count = chainCount;
                if (count <= 0)
                    return false;
                for (int i = 0; i < count; i++)
                {
                    var chain = GetChain(i);
                    if (chain == null || chain.target == null)
                        return false;
                }
                return true;
            }
        }

        public float weight
        {
            get => m_Weight;
            set => m_Weight = Mathf.Clamp01(value);
        }

        protected virtual void OnValidate()
        {
            m_Weight = Mathf.Clamp01(m_Weight);
            if (!isValid)
                Initialize();
        }

        private bool Validate()
        {
            int count = chainCount;
            if (count <= 0)
                return false;

            for (int i = 0; i < count; i++)
            {
                var chain = GetChain(i);
                if (chain == null || !chain.isValid)
                    return false;
            }

            return DoValidate();
        }

        public void Initialize()
        {
            DoInitialize();
            int count = chainCount;
            for (int i = 0; i < count; i++)
            {
                var chain = GetChain(i);
                chain?.Initialize();
            }
        }

        private void Prepare()
        {
            Transform planeRoot = GetPlaneRootTransform();
            if (planeRoot != null)
            {
                m_PlaneWorldToLocal = planeRoot.worldToLocalMatrix;
                m_PlaneLocalToWorld = planeRoot.localToWorldMatrix;
                m_PlaneForward = planeRoot.forward;
                m_HasCachedPlane = true;
            }
            else
            {
                m_PlaneWorldToLocal = Matrix4x4.identity;
                m_PlaneLocalToWorld = Matrix4x4.identity;
                m_PlaneForward = Vector3.forward;
                m_HasCachedPlane = false;
            }

            int count = chainCount;
            for (int i = 0; i < count; i++)
                GetChain(i)?.PrepareLengths();

            DoPrepare();
        }

        public void UpdateIK(float globalWeight)
        {
            if (!allChainsHaveTargets)
                return;

            int count = chainCount;
            if (m_TargetPositions == null)
                m_TargetPositions = new List<Vector3>(count);
            else
                m_TargetPositions.Clear();

            for (int i = 0; i < count; i++)
                m_TargetPositions.Add(GetChain(i).target.position);

            UpdateIK(m_TargetPositions, globalWeight);
        }

        public void UpdateIK(List<Vector3> targetPositions, float globalWeight)
        {
            if (!isValid || targetPositions == null || targetPositions.Count < chainCount)
                return;

            float finalWeight = Mathf.Clamp01(m_Weight * globalWeight);
            if (finalWeight <= 0f)
                return;

            int count = chainCount;
            if (finalWeight < 1f)
            {
                for (int i = 0; i < count; i++)
                    GetChain(i).StoreLocalRotations();
            }

            if (m_SolveFromDefaultPose)
            {
                for (int i = 0; i < count; i++)
                    GetChain(i).RestoreDefaultPose(m_ConstrainRotation);
            }

            try
            {
                Prepare();
                DoUpdateIK(targetPositions);
            }
            finally
            {
                m_HasCachedPlane = false;
            }

            if (m_ConstrainRotation)
            {
                for (int i = 0; i < count; i++)
                {
                    var chain = GetChain(i);
                    if (chain.target != null && chain.effector != null)
                        chain.effector.rotation = chain.target.rotation;
                }
            }

            if (finalWeight < 1f)
            {
                for (int i = 0; i < count; i++)
                    GetChain(i).BlendFkToIk(finalWeight, m_ConstrainRotation);
            }
        }

        public void OnPreviewUpdate()
        {
        }

        protected virtual Transform GetPlaneRootTransform()
        {
            if (chainCount > 0)
            {
                var chain = GetChain(0);
                if (chain != null)
                    return chain.rootTransform;
            }
            return null;
        }

        protected Vector3 GetPointOnSolverPlane(Vector3 worldPosition)
        {
            if (m_HasCachedPlane)
                return m_PlaneWorldToLocal.MultiplyPoint3x4(worldPosition);
            Transform planeRoot = GetPlaneRootTransform();
            if (planeRoot != null)
                return planeRoot.InverseTransformPoint(worldPosition);
            return worldPosition;
        }

        protected Vector3 GetWorldPositionFromSolverPlanePoint(Vector2 planePoint)
        {
            if (m_HasCachedPlane)
                return m_PlaneLocalToWorld.MultiplyPoint3x4(new Vector3(planePoint.x, planePoint.y, 0f));
            Transform planeRoot = GetPlaneRootTransform();
            if (planeRoot != null)
                return planeRoot.TransformPoint(new Vector3(planePoint.x, planePoint.y, 0f));
            return new Vector3(planePoint.x, planePoint.y, 0f);
        }

        internal Vector3 GetPlaneForward()
        {
            if (m_HasCachedPlane)
                return m_PlaneForward;
            Transform planeRoot = GetPlaneRootTransform();
            return planeRoot != null ? planeRoot.forward : Vector3.forward;
        }

        private Vector3 PlaneVectorToWorld(Vector3 planeVector)
        {
            if (m_HasCachedPlane)
                return m_PlaneLocalToWorld.MultiplyVector(planeVector);
            Transform planeRoot = GetPlaneRootTransform();
            return planeRoot != null ? planeRoot.TransformVector(planeVector) : planeVector;
        }

        /// <summary>
        /// Rotates a bone around the solver plane normal so its direction toward <paramref name="child"/>
        /// in solver-plane local space aligns with (<paramref name="desiredPlaneX"/>, <paramref name="desiredPlaneY"/>).
        /// Applies the delta directly to <see cref="Transform.localRotation"/> in the bone's unscaled local frame so
        /// negative / mirrored ancestor scales (e.g. flipped 2D characters) and non-uniform scales remain exact.
        /// </summary>
        internal void RotateBoneToPlaneDirection(Transform bone, Transform child, float desiredPlaneX, float desiredPlaneY)
        {
            float desLenSq = desiredPlaneX * desiredPlaneX + desiredPlaneY * desiredPlaneY;
            if (desLenSq < 1e-10f)
                return;

            Vector3 p0 = GetPointOnSolverPlane(bone.position);
            Vector3 p1 = GetPointOnSolverPlane(child.position);
            float curX = p1.x - p0.x;
            float curY = p1.y - p0.y;
            float curLenSq = curX * curX + curY * curY;
            if (curLenSq < 1e-10f)
                return;

            Vector3 curWorld = PlaneVectorToWorld(new Vector3(curX, curY, 0f));
            Vector3 desWorld = PlaneVectorToWorld(new Vector3(desiredPlaneX, desiredPlaneY, 0f));
            ApplyWorldDirectionDelta(bone, curWorld, desWorld);
        }

        internal static Vector3 ProjectToWorldPlane(Transform root, Vector3 point)
        {
            Vector3 local = root.InverseTransformPoint(point);
            local.z = 0f;
            return root.TransformPoint(local);
        }

        private void ApplyWorldDirectionDelta(Transform bone, Vector3 curWorld, Vector3 desWorld)
        {
            Vector3 boneScale = bone.localScale;
            Vector3 u = Vector3.Scale(bone.InverseTransformVector(curWorld), boneScale);
            Vector3 v = Vector3.Scale(bone.InverseTransformVector(desWorld), boneScale);

            float uLenSq = u.sqrMagnitude;
            float vLenSq = v.sqrMagnitude;
            if (!float.IsFinite(uLenSq) || !float.IsFinite(vLenSq) || uLenSq < 1e-10f || vLenSq < 1e-10f)
                return;

            float invLen = 1f / MathF.Sqrt(uLenSq * vLenSq);
            float cosAngle = Vector3.Dot(u, v) * invLen;
            if (cosAngle >= 0.9999999f)
                return;

            Quaternion deltaLocal;
            if (cosAngle <= -0.999999f)
            {
                Vector3 axis = Vector3.forward;
                Vector3 px = Vector3.Scale(bone.InverseTransformVector(PlaneVectorToWorld(Vector3.right)), boneScale);
                Vector3 py = Vector3.Scale(bone.InverseTransformVector(PlaneVectorToWorld(Vector3.up)), boneScale);
                Vector3 pn = Vector3.Cross(px, py);
                if (pn.sqrMagnitude > 1e-10f)
                    axis = pn.normalized;
                deltaLocal = Quaternion.AngleAxis(180f, axis);
            }
            else
            {
                deltaLocal = Quaternion.FromToRotation(u, v);
            }

            bone.localRotation = bone.localRotation * deltaLocal;
        }

        protected virtual bool DoValidate() => true;
        protected virtual void DoInitialize() { }
        protected virtual void DoPrepare() { }
        protected abstract int GetChainCount();
        public abstract IKChain2D GetChain(int index);
        protected abstract void DoUpdateIK(List<Vector3> targetPositions);
    }
}
