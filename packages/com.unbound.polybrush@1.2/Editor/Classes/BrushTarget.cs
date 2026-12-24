// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushTarget
    {
        internal EditableObject editableObject { get; private set; }
        internal GameObject gameObject => editableObject?.gameObject;
        internal Transform transform => editableObject?.gameObject != null ? editableObject.gameObject.transform : null;
        internal PolyMesh mesh => editableObject?.editMesh;

        internal List<PolyRaycastHit> raycastHits { get; } = new List<PolyRaycastHit>();
        internal float[] weights { get; private set; }
        internal bool valid => editableObject != null && editableObject.IsValid();

        private float[] m_ScratchWeights;
        private readonly List<PolySceneUtility.MirrorSample> m_MirrorSamples = new List<PolySceneUtility.MirrorSample>(8);

        internal BrushTarget(EditableObject editableObject)
        {
            this.editableObject = editableObject;
            int count = editableObject?.editMesh != null ? editableObject.editMesh.vertexCount : 0;
            weights = count > 0 ? new float[count] : System.Array.Empty<float>();
        }

        internal void ClearRaycastHits()
        {
            raycastHits.Clear();
        }

        internal void AddRaycastHit(PolyRaycastHit hit)
        {
            if (hit != null)
                raycastHits.Add(hit);
        }

        internal float[] GetAllWeights(BrushSettings settings, MirrorSettings mirror)
        {
            if (editableObject == null || editableObject.editMesh == null || settings == null)
                return System.Array.Empty<float>();

            int vCount = editableObject.editMesh.vertexCount;
            if (weights == null || weights.Length != vCount)
                weights = new float[vCount];
            else
                System.Array.Clear(weights, 0, vCount);

            for (int h = 0; h < raycastHits.Count; h++)
            {
                var hit = raycastHits[h];
                if (hit == null)
                    continue;

                PolySceneUtility.GetMirrorSamples(hit.position, hit.normal, transform, mirror, m_MirrorSamples);
                for (int p = 0; p < m_MirrorSamples.Count; p++)
                {
                    PolySceneUtility.CalculateVertexWeights(editableObject, m_MirrorSamples[p].position, settings, ref m_ScratchWeights, false);
                    if (m_ScratchWeights != null)
                    {
                        int len = Mathf.Min(vCount, m_ScratchWeights.Length);
                        for (int i = 0; i < len; i++)
                        {
                            if (m_ScratchWeights[i] > weights[i])
                                weights[i] = m_ScratchWeights[i];
                        }
                    }
                }
            }

            return weights;
        }
    }
}
