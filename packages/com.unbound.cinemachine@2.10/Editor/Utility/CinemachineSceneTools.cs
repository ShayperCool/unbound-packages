// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace Cinemachine.Editor
{
    internal static class CinemachineSceneToolHelpers
    {
        public static GUIContent LoadToolIcon(string iconFileName, string tooltip)
        {
            string theme = EditorGUIUtility.isProSkin ? "Dark" : "Light";
            string path = ScriptableObjectUtility.CinemachineRealativeInstallPath + "/Editor/EditorResources/Handles/" + theme + "/" + iconFileName;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return new GUIContent(tex, tooltip);
        }

        public static void DrawLabel(Vector3 worldPos, string text)
        {
            Handles.Label(worldPos, text, EditorStyles.whiteMiniLabel);
        }
    }

    [EditorTool("Follow Offset Tool", typeof(CinemachineVirtualCamera))]
    internal class FollowOffsetTool : CinemachineTool
    {
        protected override GUIContent GetIcon()
        {
            return CinemachineSceneToolHelpers.LoadToolIcon("FollowOffset.png", "Adjust Follow Offset");
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (!(target is CinemachineVirtualCamera vcam) || vcam.Follow == null)
                return;
            var trans = vcam.GetCinemachineComponent<CinemachineTransposer>();
            if (trans == null)
                return;

            Quaternion refRot = trans.GetReferenceOrientation(vcam.State.ReferenceUp);
            Vector3 worldPos = vcam.Follow.position + refRot * trans.m_FollowOffset;
            EditorGUI.BeginChangeCheck();
            Vector3 newWorldPos = Handles.PositionHandle(worldPos, refRot);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(trans, "Change Follow Offset");
                trans.m_FollowOffset = Quaternion.Inverse(refRot) * (newWorldPos - vcam.Follow.position);
                EditorUtility.SetDirty(trans);
            }
        }
    }

    [EditorTool("Tracked Object Offset Tool", typeof(CinemachineVirtualCamera))]
    internal class TrackedObjectOffsetTool : CinemachineTool
    {
        protected override GUIContent GetIcon()
        {
            return CinemachineSceneToolHelpers.LoadToolIcon("TrackedObjectOffset.png", "Adjust Tracked Object Offset");
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (!(target is CinemachineVirtualCamera vcam))
                return;
            var composer = vcam.GetCinemachineComponent<CinemachineComposer>();
            if (composer != null && vcam.LookAt != null)
            {
                Vector3 worldPos = vcam.LookAt.position + vcam.LookAt.rotation * composer.m_TrackedObjectOffset;
                EditorGUI.BeginChangeCheck();
                Vector3 newPos = Handles.PositionHandle(worldPos, vcam.LookAt.rotation);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(composer, "Change Tracked Object Offset");
                    composer.m_TrackedObjectOffset = Quaternion.Inverse(vcam.LookAt.rotation) * (newPos - vcam.LookAt.position);
                    EditorUtility.SetDirty(composer);
                }
            }
        }
    }

    [EditorTool("Field of View Tool", typeof(CinemachineVirtualCamera))]
    internal class FoVTool : CinemachineTool
    {
        protected override GUIContent GetIcon()
        {
            return CinemachineSceneToolHelpers.LoadToolIcon("FOV.png", "Adjust Field of View / Orthographic Size");
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (!(target is CinemachineVirtualCamera vcam))
                return;
            Transform t = vcam.transform;
            float dist = Mathf.Max(1f, vcam.m_Lens.NearClipPlane + 2f);
            float halfH = vcam.m_Lens.Orthographic
                ? vcam.m_Lens.OrthographicSize
                : dist * Mathf.Tan(vcam.m_Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 handlePos = t.position + t.forward * dist + t.up * halfH;
            EditorGUI.BeginChangeCheck();
            Vector3 newPos = Handles.Slider(handlePos, t.up, HandleUtility.GetHandleSize(handlePos) * 0.1f, Handles.DotHandleCap, 0f);
            if (EditorGUI.EndChangeCheck())
            {
                float newHalfH = Mathf.Max(0.05f, Vector3.Dot(newPos - (t.position + t.forward * dist), t.up));
                Undo.RecordObject(vcam, "Adjust Lens");
                if (vcam.m_Lens.Orthographic)
                    vcam.m_Lens.OrthographicSize = newHalfH;
                else
                    vcam.m_Lens.FieldOfView = Mathf.Clamp(2f * Mathf.Atan(newHalfH / dist) * Mathf.Rad2Deg, 1f, 179f);
                EditorUtility.SetDirty(vcam);
            }
        }
    }

    [EditorTool("Far/Near Clip Tool", typeof(CinemachineVirtualCamera))]
    internal class FarNearClipTool : CinemachineTool
    {
        protected override GUIContent GetIcon()
        {
            return CinemachineSceneToolHelpers.LoadToolIcon("FarNearClip.png", "Adjust Near/Far Clip Planes");
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (!(target is CinemachineVirtualCamera vcam))
                return;
            Transform t = vcam.transform;
            Vector3 nearPos = t.position + t.forward * vcam.m_Lens.NearClipPlane;
            Vector3 farPos = t.position + t.forward * vcam.m_Lens.FarClipPlane;

            EditorGUI.BeginChangeCheck();
            Vector3 newNear = Handles.Slider(nearPos, t.forward, HandleUtility.GetHandleSize(nearPos) * 0.1f, Handles.ConeHandleCap, 0f);
            Vector3 newFar = Handles.Slider(farPos, t.forward, HandleUtility.GetHandleSize(farPos) * 0.1f, Handles.ConeHandleCap, 0f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(vcam, "Adjust Clip Planes");
                vcam.m_Lens.NearClipPlane = Mathf.Max(0.01f, Vector3.Dot(newNear - t.position, t.forward));
                vcam.m_Lens.FarClipPlane = Mathf.Max(vcam.m_Lens.NearClipPlane + 0.01f, Vector3.Dot(newFar - t.position, t.forward));
                EditorUtility.SetDirty(vcam);
            }
        }
    }
}
