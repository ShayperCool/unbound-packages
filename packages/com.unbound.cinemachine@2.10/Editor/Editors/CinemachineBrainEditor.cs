// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    [CustomEditor(typeof(CinemachineBrain))]
    [CanEditMultipleObjects]
    public sealed class CinemachineBrainEditor : BaseEditor<CinemachineBrain>
    {
        protected override List<string> GetExcludedPropertiesInInspector()
        {
            var excluded = base.GetExcludedPropertiesInInspector();
            GetExcludedPropertiesInInspector(excluded);
            return excluded;
        }

        protected override void GetExcludedPropertiesInInspector(List<string> excluded)
        {
            base.GetExcludedPropertiesInInspector(excluded);
        }

        public override void OnInspectorGUI()
        {
            BeginInspector();

            if (Target != null)
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    ICinemachineCamera live = Target.ActiveVirtualCamera;
                    EditorGUILayout.ObjectField(
                        "Live Camera",
                        live != null ? live.VirtualCameraGameObject : null,
                        typeof(GameObject),
                        true);
                    EditorGUILayout.TextField(
                        "Live Blend",
                        Target.ActiveBlend != null ? Target.ActiveBlend.Description : "(none)");
                }
            }

            DrawRemainingPropertiesInInspector();
        }

        [DrawGizmo(GizmoType.Active | GizmoType.InSelectionHierarchy | GizmoType.Pickable, typeof(CinemachineVirtualCameraBase))]
        public static void DrawVirtualCameraBaseGizmos(CinemachineVirtualCameraBase vcam, GizmoType selectionType)
        {
            if (vcam == null || !vcam.isActiveAndEnabled)
                return;

            bool isLive = CinemachineCore.Instance.IsLive(vcam);
            Color original = Gizmos.color;
            Gizmos.color = isLive ? Color.red : new Color(0.5f, 0.7f, 1f, 0.6f);

            CameraState state = vcam.State;
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(state.FinalPosition, state.FinalOrientation, Vector3.one);
            if (state.Lens.Orthographic)
            {
                float h = state.Lens.OrthographicSize * 2f;
                float w = h * state.Lens.Aspect;
                float depth = Mathf.Max(0.1f, state.Lens.FarClipPlane - state.Lens.NearClipPlane);
                Gizmos.DrawWireCube(new Vector3(0f, 0f, state.Lens.NearClipPlane + depth * 0.5f), new Vector3(w, h, depth));
            }
            else
            {
                Gizmos.DrawFrustum(Vector3.zero, state.Lens.FieldOfView, state.Lens.FarClipPlane, state.Lens.NearClipPlane, state.Lens.Aspect);
            }
            Gizmos.matrix = prevMatrix;
            Gizmos.color = original;
        }
    }
}
