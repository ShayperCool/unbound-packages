// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor.Rendering.Universal.Path2D
{
    [global::System.Serializable]
    internal partial class ControlPoint
    {
        public global::UnityEngine.Vector3 position;
        public global::UnityEngine.Vector3 localLeftTangent;
        public global::UnityEngine.Vector3 localRightTangent;
        public global::UnityEditor.Rendering.Universal.Path2D.TangentMode tangentMode;
        public global::UnityEditor.Rendering.Universal.Path2D.TangentCache continuousCache;
        public global::UnityEditor.Rendering.Universal.Path2D.TangentCache brokenCache;
        public bool mirrorLeft;
    }

}
