// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal abstract class BrushMode : ScriptableObject
    {
        [SerializeField]
        protected ZoomOverride tempComponent;

        internal abstract string UndoMessage { get; }
        internal abstract string ModeSettingsHeader { get; }
        internal abstract BrushTool Tool { get; }
        protected virtual string ModeSettingsHeaderTooltip => ModeSettingsHeader;

        internal MirrorSettings mirrorSettings = new MirrorSettings(BrushMirror.None, MirrorCoordinateSpace.World);
        private readonly List<PolySceneUtility.MirrorSample> m_GizmoMirrorSamples = new List<PolySceneUtility.MirrorSample>(8);

        internal virtual void OnEnable()
        {
            hideFlags = HideFlags.HideAndDontSave;
        }

        internal virtual void OnDisable()
        {
            DestroyTempComponent();
        }

        internal virtual void OnDestroy()
        {
            DestroyTempComponent();
        }

        internal virtual void DrawGUI(BrushSettings brushSettings)
        {
            EditorGUILayout.LabelField(new GUIContent(ModeSettingsHeader, ModeSettingsHeaderTooltip), PolyGUI.headerStyle);
        }

        internal virtual void OnBrushEnter(EditableObject target, BrushSettings settings)
        {
            if (target == null || target.gameObject == null)
                return;

            DestroyTempComponent();
            tempComponent = target.gameObject.AddComponent<ZoomOverride>();
            tempComponent.SetMesh(target.editMesh);
        }

        internal virtual void OnBrushMove(BrushTarget target, BrushSettings settings)
        {
            if (tempComponent != null && target != null && settings != null)
            {
                tempComponent.SetMesh(target.mesh);
                float[] w = target.GetAllWeights(settings, mirrorSettings);
                tempComponent.SetWeights(w, settings.normalizedStrength);
            }
        }

        internal virtual void OnBrushExit(EditableObject target)
        {
            DestroyTempComponent();
        }

        internal virtual void OnBrushBeginApply(BrushTarget target, BrushSettings settings)
        {
            if (target?.editableObject != null)
            {
                target.editableObject.EnsurePolybrushComponent();
                if (tempComponent != null)
                    tempComponent.SetMesh(target.mesh);
                if (target.editableObject.polybrushMesh != null)
                    Undo.RecordObject(target.editableObject.polybrushMesh, UndoMessage);
            }
        }

        internal abstract void OnBrushApply(BrushTarget target, BrushSettings settings);

        internal virtual void OnBrushFinishApply(BrushTarget target, BrushSettings settings)
        {
            target?.editableObject?.Apply(true, true);
        }

        internal virtual void RegisterUndo(BrushTarget target)
        {
            if (target?.editableObject?.polybrushMesh != null)
                Undo.RecordObject(target.editableObject.polybrushMesh, UndoMessage);
        }

        internal virtual void UndoRedoPerformed(EditableObject target)
        {
            if (target == null)
                return;

            target.RebindAfterUndoRedo();
            if (tempComponent != null && target.gameObject != null && tempComponent.gameObject == target.gameObject)
                tempComponent.SetMesh(target.editMesh);
        }

        internal virtual void DrawGizmos(BrushTarget target, BrushSettings settings)
        {
            if (target == null || settings == null)
                return;

            Color primary = PrefUtility.brushColor.value;
            Color mirrorCol = PrefUtility.brushMirrorColor.value;

            for (int i = 0; i < target.raycastHits.Count; i++)
            {
                var hit = target.raycastHits[i];
                if (hit == null)
                    continue;

                PolySceneUtility.GetMirrorSamples(hit.position, hit.normal, target.transform, mirrorSettings, m_GizmoMirrorSamples);
                if (m_GizmoMirrorSamples.Count > 0)
                {
                    var main = m_GizmoMirrorSamples[0];
                    PolyHandles.DrawBrushHandle(main.position, main.normal, settings.radius, settings.falloff, primary);
                }

                for (int m = 1; m < m_GizmoMirrorSamples.Count; m++)
                {
                    var sample = m_GizmoMirrorSamples[m];
                    PolyHandles.DrawBrushHandle(sample.position, sample.normal, settings.radius, settings.falloff, mirrorCol);
                }
            }
        }

        protected void DestroyTempComponent()
        {
            if (tempComponent != null)
            {
                DestroyImmediate(tempComponent);
                tempComponent = null;
            }
        }
    }
}
