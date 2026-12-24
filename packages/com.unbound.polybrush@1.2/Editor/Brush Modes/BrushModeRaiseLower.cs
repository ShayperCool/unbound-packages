// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushModeRaiseLower : BrushModeSculpt
    {
        private Vector3[] m_OriginalNormals;
        private HashSet<int> m_OpenEdgeVertices;

        internal override string UndoMessage => "Sculpt Mesh";
        internal override string ModeSettingsHeader => "Sculpt Settings";
        internal override BrushTool Tool => BrushTool.RaiseLower;

        internal override void OnBrushBeginApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushBeginApply(target, settings);

            if (target?.mesh?.vertices == null)
                return;

            m_OriginalNormals = target.mesh.normals != null && target.mesh.normals.Length == target.mesh.vertexCount
                ? Util.Duplicate(target.mesh.normals)
                : null;
            m_OpenEdgeVertices = ignoreOpenEdges ? PolyMeshUtility.GetOpenEdgeVertices(target.mesh) : null;
        }

        internal override void OnBrushApply(BrushTarget target, BrushSettings settings)
        {
            if (target == null || !target.valid || settings == null)
                return;

            PolyMesh pm = target.mesh;
            Vector3[] verts = pm.vertices;
            if (verts == null || verts.Length == 0)
                return;

            if (ignoreOpenEdges && m_OpenEdgeVertices == null)
                m_OpenEdgeVertices = PolyMeshUtility.GetOpenEdgeVertices(pm);

            float[] weights = target.GetAllWeights(settings, mirrorSettings);
            Vector3 hitNormal = target.raycastHits.Count > 0 ? target.raycastHits[0].normal : Vector3.up;
            float sign = (Event.current != null && Event.current.control) ? -1f : 1f;
            float step = settings.strength * 0.1f * sign;

            Vector3[] sourceNormals = m_OriginalNormals ?? pm.normals;
            Transform tr = target.transform;
            bool modified = false;

            for (int i = 0; i < verts.Length; i++)
            {
                float w = weights[i];
                if (w <= 0.0001f)
                    continue;

                if (ignoreOpenEdges && m_OpenEdgeVertices != null && m_OpenEdgeVertices.Contains(i))
                    continue;

                Vector3 dir = ComputeVertexDirection(i, sourceNormals, tr, hitNormal);
                verts[i] += dir * (w * step);
                modified = true;
            }

            if (modified)
            {
                pm.MarkGeometryDirty();
                pm.RecalculateNormals();
                target.editableObject.Apply(true, false);
            }
        }

        internal override void OnBrushFinishApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushFinishApply(target, settings);
            m_OriginalNormals = null;
            m_OpenEdgeVertices = null;
        }
    }
}
