// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class BrushModePrefab : BrushMode
    {
        [SerializeField]
        private PrefabPalette m_PrefabPalette;

        internal PlacementDirection placementDirection = PlacementDirection.SurfaceNormal;
        internal bool avoidOverlap = true;
        internal float minSpacing = 0.25f;
        internal bool parentToTarget = true;

        private readonly List<GameObject> m_PlacedInStroke = new List<GameObject>();
        private Vector3 m_LastPlacedPosition;
        private bool m_HasLastPlaced;

        internal override string UndoMessage => "Scatter Prefabs";
        internal override string ModeSettingsHeader => "Prefab Scatter Settings";
        internal override BrushTool Tool => BrushTool.Prefab;

        internal PrefabPalette prefabPalette
        {
            get => m_PrefabPalette;
            set => m_PrefabPalette = value;
        }

        internal override void OnEnable()
        {
            base.OnEnable();
            PostProcessPrefabs.onPrefabsDeleted += HandlePrefabsDeleted;
        }

        internal override void OnDisable()
        {
            PostProcessPrefabs.onPrefabsDeleted -= HandlePrefabsDeleted;
            base.OnDisable();
        }

        void HandlePrefabsDeleted(string[] deletedPaths)
        {
            if (m_PrefabPalette != null)
                m_PrefabPalette.RemoveNullEntries();
        }

        internal override void DrawGUI(BrushSettings brushSettings)
        {
            base.DrawGUI(brushSettings);

            m_PrefabPalette = (PrefabPalette)EditorGUILayout.ObjectField(
                "Prefab Palette",
                m_PrefabPalette,
                typeof(PrefabPalette),
                false);

            placementDirection = (PlacementDirection)EditorGUILayout.EnumPopup("Orientation", placementDirection);
            avoidOverlap = EditorGUILayout.Toggle("Avoid Overlap", avoidOverlap);
            minSpacing = EditorGUILayout.FloatField("Min Spacing", Mathf.Max(0.01f, minSpacing));
            parentToTarget = EditorGUILayout.Toggle("Parent To Surface", parentToTarget);
        }

        internal override void OnBrushBeginApply(BrushTarget target, BrushSettings settings)
        {
            m_PlacedInStroke.Clear();
            m_HasLastPlaced = false;
        }

        internal override void OnBrushApply(BrushTarget target, BrushSettings settings)
        {
            if (target == null || settings == null || m_PrefabPalette == null || m_PrefabPalette.prefabs == null)
                return;

            if (target.raycastHits.Count == 0 || m_PrefabPalette.prefabs.Count == 0)
                return;

            var hit = target.raycastHits[0];
            if (hit == null)
                return;

            if (m_HasLastPlaced && Vector3.Distance(hit.position, m_LastPlacedPosition) < minSpacing)
                return;

            PrefabAndSettings chosen = SelectWeightedPrefab();
            if (chosen == null || chosen.gameObject == null)
                return;

            Vector3 upAxis = placementDirection.ToVector3(hit.normal);
            Quaternion baseRot = Quaternion.FromToRotation(Vector3.up, upAxis);
            Quaternion finalRot = chosen.settings != null ? chosen.settings.SampleRotation(baseRot) : baseRot;
            Vector3 finalScale = chosen.settings != null
                ? chosen.settings.SampleScale(chosen.gameObject.transform.localScale)
                : chosen.gameObject.transform.localScale;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(chosen.gameObject);
            if (instance == null)
                instance = Object.Instantiate(chosen.gameObject);

            instance.transform.position = hit.position;
            instance.transform.rotation = finalRot;
            instance.transform.localScale = finalScale;

            if (avoidOverlap && OverlapsPlaced(instance))
            {
                Object.DestroyImmediate(instance);
                return;
            }

            if (parentToTarget && target.transform != null)
                instance.transform.SetParent(target.transform, true);

            Undo.RegisterCreatedObjectUndo(instance, UndoMessage);
            m_PlacedInStroke.Add(instance);
            m_LastPlacedPosition = hit.position;
            m_HasLastPlaced = true;
        }

        internal override void OnBrushFinishApply(BrushTarget target, BrushSettings settings)
        {
            m_PlacedInStroke.Clear();
            m_HasLastPlaced = false;
        }

        PrefabAndSettings SelectWeightedPrefab()
        {
            float totalWeight = 0f;
            for (int i = 0; i < m_PrefabPalette.prefabs.Count; i++)
            {
                var entry = m_PrefabPalette.prefabs[i];
                if (entry != null && entry.gameObject != null)
                    totalWeight += Mathf.Max(0.01f, entry.settings != null ? entry.settings.strength : 1f);
            }

            if (totalWeight <= 0f)
                return null;

            float pick = UnityEngine.Random.Range(0f, totalWeight);
            float running = 0f;
            for (int i = 0; i < m_PrefabPalette.prefabs.Count; i++)
            {
                var entry = m_PrefabPalette.prefabs[i];
                if (entry == null || entry.gameObject == null)
                    continue;
                running += Mathf.Max(0.01f, entry.settings != null ? entry.settings.strength : 1f);
                if (pick <= running)
                    return entry;
            }

            return null;
        }

        bool OverlapsPlaced(GameObject candidate)
        {
            if (!BoundsUtility.GetSphereBounds(candidate, out var candBounds))
                return false;

            for (int i = 0; i < m_PlacedInStroke.Count; i++)
            {
                var existing = m_PlacedInStroke[i];
                if (existing == null)
                    continue;
                if (BoundsUtility.GetSphereBounds(existing, out var existingBounds) &&
                    candBounds.Intersects(existingBounds))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
