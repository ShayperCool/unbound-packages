#if VFX_HAS_PHYSICS
namespace UnityEngine.VFX.Utility
{
    [VFXBinder("Physics/Raycast")]
    internal class VFXRaycastBinder : VFXSpaceableBinder
    {
        public enum Space
        {
            Local = 0,
            World = 1
        }

        [VFXPropertyBinding("UnityEditor.VFX.Position", "UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_TargetPosition = "TargetPosition";

        [VFXPropertyBinding("UnityEditor.VFX.DirectionType", "UnityEngine.Vector3"), SerializeField]
        protected ExposedProperty m_TargetNormal = "TargetNormal";

        [VFXPropertyBinding("System.Boolean"), SerializeField]
        protected ExposedProperty m_TargetHit = "TargetHit";

        public GameObject RaycastSource = null;
        public Vector3 RaycastDirection = Vector3.forward;
        public Space RaycastDirectionSpace = Space.Local;
        public LayerMask Layers = -1;
        public float MaxDistance = 100.0f;

        private ExposedProperty m_TargetPositionPos;
        private ExposedProperty m_TargetNormalDir;

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateSubProperties();
        }

        private void OnValidate() => UpdateSubProperties();

        private void UpdateSubProperties()
        {
            m_TargetPositionPos = m_TargetPosition != null ? m_TargetPosition + "_position" : null;
            m_TargetNormalDir = m_TargetNormal != null ? m_TargetNormal + "_direction" : null;
        }

        public override bool IsValid(VisualEffect component)
        {
            if (m_TargetPositionPos == null)
                UpdateSubProperties();
            return RaycastSource != null
                && m_TargetPosition != null && m_TargetNormal != null && m_TargetHit != null
                && (component.HasVector3((int)m_TargetPosition) || component.HasVector3((int)m_TargetPositionPos))
                && (component.HasVector3((int)m_TargetNormal) || component.HasVector3((int)m_TargetNormalDir))
                && component.HasBool((int)m_TargetHit);
        }

        public override void UpdateBinding(VisualEffect component)
        {
            Vector3 origin = RaycastSource.transform.position;
            Vector3 dir = RaycastDirectionSpace == Space.Local
                ? RaycastSource.transform.TransformDirection(RaycastDirection)
                : RaycastDirection;
            bool hit = Physics.Raycast(origin, dir, out var info, MaxDistance, Layers);
            component.SetBool((int)m_TargetHit, hit);
            if (hit)
            {
                Vector3 pt = base.Space == BinderSpace.Local ? component.transform.InverseTransformPoint(info.point) : info.point;
                Vector3 nm = base.Space == BinderSpace.Local ? component.transform.InverseTransformDirection(info.normal) : info.normal;
                if (component.HasVector3((int)m_TargetPosition))
                    component.SetVector3((int)m_TargetPosition, pt);
                else if (m_TargetPositionPos != null && component.HasVector3((int)m_TargetPositionPos))
                    component.SetVector3((int)m_TargetPositionPos, pt);
                if (component.HasVector3((int)m_TargetNormal))
                    component.SetVector3((int)m_TargetNormal, nm);
                else if (m_TargetNormalDir != null && component.HasVector3((int)m_TargetNormalDir))
                    component.SetVector3((int)m_TargetNormalDir, nm);
            }
        }
    }
}
#endif
