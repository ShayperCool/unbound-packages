// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal abstract class BrushModeSculpt : BrushModeMesh
    {
        internal PolyDirection direction = PolyDirection.BrushNormal;
        internal bool ignoreOpenEdges = false;

        internal override void DrawGUI(BrushSettings brushSettings)
        {
            base.DrawGUI(brushSettings);
            direction = (PolyDirection)EditorGUILayout.EnumPopup("Direction", direction);
            ignoreOpenEdges = EditorGUILayout.Toggle("Ignore Open Edges", ignoreOpenEdges);
            mirrorSettings = MirrorSettingsEditor.DrawGUI(mirrorSettings);
        }

        protected Vector3 ComputeVertexDirection(
            int vertexIndex,
            Vector3[] normals,
            Transform targetTransform,
            Vector3 worldBrushNormal)
        {
            switch (direction)
            {
                case PolyDirection.VertexNormal:
                    if (normals != null && (uint)vertexIndex < (uint)normals.Length && normals[vertexIndex].sqrMagnitude > 1e-8f)
                        return normals[vertexIndex].normalized;
                    return Vector3.up;
                case PolyDirection.Up:
                case PolyDirection.Right:
                case PolyDirection.Forward:
                    Vector3 worldAxis = direction.ToVector3();
                    return targetTransform != null
                        ? targetTransform.InverseTransformDirection(worldAxis).normalized
                        : worldAxis;
                default:
                    return targetTransform != null
                        ? targetTransform.InverseTransformDirection(worldBrushNormal).normalized
                        : worldBrushNormal.normalized;
            }
        }
    }
}
