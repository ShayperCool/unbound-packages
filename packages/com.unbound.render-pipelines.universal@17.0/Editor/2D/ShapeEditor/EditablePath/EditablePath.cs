// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.Path2D
{
    [global::System.Serializable]
    internal partial class EditablePath
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.Universal.Path2D.ShapeType m_ShapeType;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.Universal.Path2D.IndexedSelection m_Selection;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.Rendering.Universal.Path2D.ControlPoint> m_ControlPoints;
        [global::UnityEngine.SerializeField]
        private bool m_IsOpenEnded;
    }

}
