using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.U2D
{
    [Serializable]
    public class SplineControlPoint
    {
        public Vector3 position;
        public Vector3 leftTangent;
        public Vector3 rightTangent;
        public ShapeTangentMode mode;
        public float height = 1f;
        public int spriteIndex;
        public bool corner;

        [SerializeField]
        private Corner m_CornerMode;

        public Corner cornerMode
        {
            get => m_CornerMode;
            set => m_CornerMode = value;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)2166136261u;
                hash = (hash ^ position.GetHashCode()) * 16777619;
                hash = (hash ^ leftTangent.GetHashCode()) * 16777619;
                hash = (hash ^ rightTangent.GetHashCode()) * 16777619;
                hash = (hash ^ ((int)mode).GetHashCode()) * 16777619;
                hash = (hash ^ height.GetHashCode()) * 16777619;
                hash = (hash ^ spriteIndex.GetHashCode()) * 16777619;
                hash = (hash ^ corner.GetHashCode()) * 16777619;
                hash = (hash ^ ((int)m_CornerMode).GetHashCode()) * 16777619;
                return hash;
            }
        }
    }

    [Serializable]
    public class Spline
    {
        private const string k_ErrorMessage = "Internal error: Point too close to neighbor";
        private const float k_Epsilon = 0.01f;

        [SerializeField]
        private bool m_IsOpenEnded;

        [SerializeField]
        private List<SplineControlPoint> m_ControlPoints = new List<SplineControlPoint>();

        public bool isOpenEnded
        {
            get => m_ControlPoints.Count < 3 || m_IsOpenEnded;
            set => m_IsOpenEnded = value;
        }

        public void Clear()
        {
            m_ControlPoints.Clear();
        }

        public int GetPointCount()
        {
            return m_ControlPoints.Count;
        }

        private bool IsPositionValidForInsert(int index, Vector3 point)
        {
            int count = m_ControlPoints.Count;
            if (count == 0)
                return true;

            if (isOpenEnded && (index == 0 || index == count))
                return true;

            int prev = index == 0 ? count - 1 : index - 1;
            if ((m_ControlPoints[prev].position - point).magnitude < k_Epsilon)
                return false;

            int next = index >= count ? 0 : index;
            if ((m_ControlPoints[next].position - point).magnitude < k_Epsilon)
                return false;

            return true;
        }

        private bool IsPositionValidForSet(int index, Vector3 point)
        {
            int count = m_ControlPoints.Count;
            if (count <= 1)
                return true;

            if (isOpenEnded && index == 0)
                return true;

            int prev = index == 0 ? count - 1 : index - 1;
            if (!(isOpenEnded && index == 0) && prev != index)
            {
                if ((m_ControlPoints[prev].position - point).magnitude < k_Epsilon)
                    return false;
            }

            int next = (index + 1) % count;
            if (!(isOpenEnded && index == count - 1) && next != index)
            {
                if ((m_ControlPoints[next].position - point).magnitude < k_Epsilon)
                    return false;
            }

            return true;
        }

        public void InsertPointAt(int index, Vector3 point)
        {
            if (!IsPositionValidForInsert(index, point))
                throw new ArgumentException(k_ErrorMessage);

            m_ControlPoints.Insert(index, new SplineControlPoint
            {
                position = point,
                height = 1f,
                cornerMode = Corner.Automatic
            });
        }

        public void RemovePointAt(int index)
        {
            if (m_ControlPoints.Count > 2)
                m_ControlPoints.RemoveAt(index);
        }

        public Vector3 GetPosition(int index)
        {
            return m_ControlPoints[index].position;
        }

        public void SetPosition(int index, Vector3 point)
        {
            if (!IsPositionValidForSet(index, point))
                throw new ArgumentException(k_ErrorMessage);

            m_ControlPoints[index].position = point;
        }

        public Vector3 GetLeftTangent(int index)
        {
            var cp = m_ControlPoints[index];
            return cp.mode == ShapeTangentMode.Linear ? Vector3.zero : cp.leftTangent;
        }

        public void SetLeftTangent(int index, Vector3 tangent)
        {
            var cp = m_ControlPoints[index];
            if (cp.mode == ShapeTangentMode.Linear)
                return;
            cp.leftTangent = tangent;
        }

        public Vector3 GetRightTangent(int index)
        {
            var cp = m_ControlPoints[index];
            return cp.mode == ShapeTangentMode.Linear ? Vector3.zero : cp.rightTangent;
        }

        public void SetRightTangent(int index, Vector3 tangent)
        {
            var cp = m_ControlPoints[index];
            if (cp.mode == ShapeTangentMode.Linear)
                return;
            cp.rightTangent = tangent;
        }

        public ShapeTangentMode GetTangentMode(int index)
        {
            return m_ControlPoints[index].mode;
        }

        public void SetTangentMode(int index, ShapeTangentMode mode)
        {
            m_ControlPoints[index].mode = mode;
        }

        public float GetHeight(int index)
        {
            return m_ControlPoints[index].height;
        }

        public void SetHeight(int index, float value)
        {
            m_ControlPoints[index].height = value;
        }

        public int GetSpriteIndex(int index)
        {
            return m_ControlPoints[index].spriteIndex;
        }

        public void SetSpriteIndex(int index, int value)
        {
            m_ControlPoints[index].spriteIndex = value;
        }

        public bool GetCorner(int index)
        {
            return GetCornerMode(index) != Corner.Disable;
        }

        public void SetCorner(int index, bool value)
        {
            var cp = m_ControlPoints[index];
            cp.corner = value;
            cp.cornerMode = value ? Corner.Automatic : Corner.Disable;
        }

        internal Corner GetCornerMode(int index)
        {
            var cp = m_ControlPoints[index];
            if (cp.cornerMode == Corner.Disable && cp.corner)
            {
                cp.corner = false;
                cp.cornerMode = Corner.Automatic;
                return Corner.Automatic;
            }
            return cp.cornerMode;
        }

        internal void SetCornerMode(int index, Corner value)
        {
            var cp = m_ControlPoints[index];
            cp.corner = false;
            cp.cornerMode = value;
        }

        internal SplineControlPoint GetControlPoint(int index)
        {
            return m_ControlPoints[index];
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)2166136261u;
                int count = m_ControlPoints.Count;
                for (int i = 0; i < count; i++)
                {
                    hash = (hash ^ m_ControlPoints[i].GetHashCode()) * 16777619;
                }
                hash = (hash ^ m_IsOpenEnded.GetHashCode()) * 16777619;
                return hash;
            }
        }
    }
}
