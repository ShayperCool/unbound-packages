// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushModeSmooth : BrushModeSculpt
    {
        private Dictionary<int, List<int>> m_NeighborLookup;
        private HashSet<int> m_OpenEdgeVertices;
        private Vector3[] m_ScratchPositions;

        internal override string UndoMessage => "Smooth Mesh";
        internal override string ModeSettingsHeader => "Smooth Settings";
        internal override BrushTool Tool => BrushTool.Smooth;

        internal override void OnBrushBeginApply(BrushTarget target, BrushSettings settings)
        {
            base.OnBrushBeginApply(target, settings);
            if (target?.mesh != null)
            {
                m_NeighborLookup = PolyMeshUtility.GetSmoothSeamLookup(target.mesh);
                m_OpenEdgeVertices = ignoreOpenEdges ? PolyMeshUtility.GetOpenEdgeVertices(target.mesh) : null;
            }
        }

        internal override void OnBrushApply(BrushTarget target, BrushSettings settings)
        {
            if (target == null || !target.valid || settings == null)
                return;

            PolyMesh pm = target.mesh;
            Vector3[] verts = pm.vertices;
            if (verts == null || verts.Length == 0)
                return;

            if (m_NeighborLookup == null)
                m_NeighborLookup = PolyMeshUtility.GetSmoothSeamLookup(pm);

            if (ignoreOpenEdges && m_OpenEdgeVertices == null)
                m_OpenEdgeVertices = PolyMeshUtility.GetOpenEdgeVertices(pm);

            if (m_ScratchPositions == null || m_ScratchPositions.Length != verts.Length)
                m_ScratchPositions = new Vector3[verts.Length];
            System.Array.Copy(verts, m_ScratchPositions, verts.Length);

            float[] weights = target.GetAllWeights(settings, mirrorSettings);
            float strength = Mathf.Clamp01(settings.strength * 0.5f);
            bool modified = false;

            for (int i = 0; i < verts.Length; i++)
            {
                float w = weights[i];
                if (w <= 0.0001f)
                    continue;

                if (ignoreOpenEdges && m_OpenEdgeVertices != null && m_OpenEdgeVertices.Contains(i))
                    continue;

                if (!m_NeighborLookup.TryGetValue(i, out List<int> neighbors) || neighbors.Count == 0)
                    continue;

                Vector3 sum = Vector3.zero;
                for (int n = 0; n < neighbors.Count; n++)
                    sum += m_ScratchPositions[neighbors[n]];

                Vector3 avg = sum / neighbors.Count;
                verts[i] = Vector3.Lerp(m_ScratchPositions[i], avg, Mathf.Clamp01(w * strength));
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
            m_NeighborLookup = null;
            m_OpenEdgeVertices = null;
            m_ScratchPositions = null;
        }
    }
}
