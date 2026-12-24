using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;
#if ENABLE_URP_14_0_0_OR_NEWER
using UnityEditor.Rendering.Universal;
#endif

namespace UnityEditor.U2D
{
    [CustomEditor(typeof(PixelPerfectCamera))]
    internal class PixelPerfectCameraEditor : Editor
    {
        private static class Labels
        {
            public static readonly GUIContent AssetsPPU = new GUIContent(
                "Assets Pixels Per Unit",
                "The amount of pixels that make up one unit of the Scene. Match this value to your Sprite Pixels Per Unit.");

            public static readonly GUIContent RefResolution = new GUIContent(
                "Reference Resolution",
                "The original resolution your assets are designed for.");

            public static readonly GUIContent RefResolutionX = new GUIContent("X");
            public static readonly GUIContent RefResolutionY = new GUIContent("Y");

            public static readonly GUIContent UpscaleRT = new GUIContent(
                "Upscale Render Texture",
                "Render the scene at a low resolution and upscale the resulting render texture to screen.");

            public static readonly GUIContent PixelSnapping = new GUIContent(
                "Pixel Snapping",
                "Snap sprite renderers to the art-pixel grid during rendering without changing their Transform positions.");

            public static readonly GUIContent CropFrame = new GUIContent(
                "Crop Frame",
                "Crop the viewport with black bars to match the reference resolution.");

            public static readonly GUIContent CropFrameX = new GUIContent("X");
            public static readonly GUIContent CropFrameY = new GUIContent("Y");

            public static readonly GUIContent StretchFill = new GUIContent(
                "Stretch Fill",
                "Expand the cropped viewport to fill the screen while preserving the reference aspect ratio.");

            public static readonly GUIContent RunInEditMode = new GUIContent(
                "Run In Edit Mode",
                "Preview Pixel Perfect Camera effects directly in the Game view while in Edit Mode.");

            public static readonly GUIContent CurrentPixelRatio = new GUIContent(
                "Current Pixel Ratio",
                "Current integer scaling factor applied to art pixels.");

            public const string SrpWarningMessage =
                "Pixel Perfect Camera (Built-in) is not compatible with Scriptable Render Pipelines. " +
                "Use the Universal Render Pipeline Pixel Perfect Camera component instead.";
        }

        private SerializedProperty m_AssetsPPU;
        private SerializedProperty m_RefResolutionX;
        private SerializedProperty m_RefResolutionY;
        private SerializedProperty m_UpscaleRT;
        private SerializedProperty m_PixelSnapping;
        private SerializedProperty m_CropFrameX;
        private SerializedProperty m_CropFrameY;
        private SerializedProperty m_StretchFill;

        private Vector2 m_LastGameViewSize;
        private PixelPerfectCameraInternal m_PreviewInternal;
        private readonly Vector3[] m_PlayBoundsLine = new Vector3[5];

        private void OnEnable()
        {
            m_AssetsPPU = serializedObject.FindProperty("m_AssetsPPU");
            m_RefResolutionX = serializedObject.FindProperty("m_RefResolutionX");
            m_RefResolutionY = serializedObject.FindProperty("m_RefResolutionY");
            m_UpscaleRT = serializedObject.FindProperty("m_UpscaleRT");
            m_PixelSnapping = serializedObject.FindProperty("m_PixelSnapping");
            m_CropFrameX = serializedObject.FindProperty("m_CropFrameX");
            m_CropFrameY = serializedObject.FindProperty("m_CropFrameY");
            m_StretchFill = serializedObject.FindProperty("m_StretchFill");

            if (target is PixelPerfectCamera ppc)
                m_PreviewInternal = new PixelPerfectCameraInternal(ppc);
        }

        public override void OnInspectorGUI()
        {
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                EditorGUILayout.HelpBox(Labels.SrpWarningMessage, MessageType.Warning);
#if ENABLE_URP_14_0_0_OR_NEWER
                if (GUILayout.Button("Upgrade Pixel Perfect Camera"))
                {
                    bool confirmed = EditorUtility.DisplayDialog(
                        "Upgrade Pixel Perfect Camera",
                        "Upgrade the selected Pixel Perfect Camera component(s) to Universal Render Pipeline?",
                        "Upgrade",
                        "Cancel");
                    if (confirmed)
                        U2DToURPPixelPerfectConverter.UpgradePixelPerfectCamera(targets);
                }
#endif
                return;
            }

            PixelPerfectCamera ppc = target as PixelPerfectCamera;
            if (ppc == null)
                return;

            serializedObject.Update();

            EditorGUILayout.PropertyField(m_AssetsPPU, Labels.AssetsPPU);
            if (m_AssetsPPU.intValue < 1)
                m_AssetsPPU.intValue = 1;

            DrawReferenceResolutionFields();

            EditorGUILayout.PropertyField(m_UpscaleRT, Labels.UpscaleRT);
            if (!m_UpscaleRT.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_PixelSnapping, Labels.PixelSnapping);
                EditorGUI.indentLevel--;
            }

            DrawCropFrameFields();
            if (m_CropFrameX.boolValue && m_CropFrameY.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_StretchFill, Labels.StretchFill);
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();

            bool disableEditPreviewToggle = EditorApplication.isPlaying || !ppc.isActiveAndEnabled;
            EditorGUI.BeginDisabledGroup(disableEditPreviewToggle);
            bool nextRunInEditMode = GUILayout.Toggle(ppc.runInEditMode, Labels.RunInEditMode, "Button");
            if (nextRunInEditMode != ppc.runInEditMode)
            {
                ppc.runInEditMode = nextRunInEditMode;
                if (nextRunInEditMode)
                {
                    Camera cam = ppc.GetComponent<Camera>();
                    if (cam != null)
                        cam.Render();
                }
                else
                {
                    ppc.OnDisable();
                }
            }
            EditorGUI.EndDisabledGroup();

            if (ppc.isActiveAndEnabled && (EditorApplication.isPlaying || ppc.runInEditMode))
            {
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.LabelField(Labels.CurrentPixelRatio, new GUIContent(string.Format("{0}:1", ppc.pixelRatio)));
                EditorGUI.EndDisabledGroup();
            }
        }

        private void DrawReferenceResolutionFields()
        {
            Rect lineRect = EditorGUILayout.GetControlRect(true);
            Rect fieldRect = EditorGUI.PrefixLabel(lineRect, Labels.RefResolution);

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            int prevIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUIUtility.labelWidth = 14.0f;

            float halfWidth = (fieldRect.width - 4.0f) * 0.5f;
            Rect xRect = new Rect(fieldRect.x, fieldRect.y, halfWidth, fieldRect.height);
            Rect yRect = new Rect(fieldRect.x + halfWidth + 4.0f, fieldRect.y, halfWidth, fieldRect.height);

            EditorGUI.PropertyField(xRect, m_RefResolutionX, Labels.RefResolutionX);
            EditorGUI.PropertyField(yRect, m_RefResolutionY, Labels.RefResolutionY);

            if (m_RefResolutionX.intValue < 1)
                m_RefResolutionX.intValue = 1;
            if (m_RefResolutionY.intValue < 1)
                m_RefResolutionY.intValue = 1;

            EditorGUIUtility.labelWidth = prevLabelWidth;
            EditorGUI.indentLevel = prevIndent;
        }

        private void DrawCropFrameFields()
        {
            Rect lineRect = EditorGUILayout.GetControlRect(true);
            Rect fieldRect = EditorGUI.PrefixLabel(lineRect, Labels.CropFrame);

            float prevLabelWidth = EditorGUIUtility.labelWidth;
            int prevIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUIUtility.labelWidth = 14.0f;

            float halfWidth = (fieldRect.width - 4.0f) * 0.5f;
            Rect xRect = new Rect(fieldRect.x, fieldRect.y, halfWidth, fieldRect.height);
            Rect yRect = new Rect(fieldRect.x + halfWidth + 4.0f, fieldRect.y, halfWidth, fieldRect.height);

            EditorGUI.PropertyField(xRect, m_CropFrameX, Labels.CropFrameX);
            EditorGUI.PropertyField(yRect, m_CropFrameY, Labels.CropFrameY);

            EditorGUIUtility.labelWidth = prevLabelWidth;
            EditorGUI.indentLevel = prevIndent;
        }

        public override bool RequiresConstantRepaint()
        {
            PixelPerfectCamera ppc = target as PixelPerfectCamera;
            if (ppc == null || !ppc.enabled)
                return false;

            Vector2 gameViewSize = Handles.GetMainGameViewSize();
            if (gameViewSize != m_LastGameViewSize)
            {
                m_LastGameViewSize = gameViewSize;
                return true;
            }

            return false;
        }

        private void OnSceneGUI()
        {
            PixelPerfectCamera ppc = target as PixelPerfectCamera;
            if (ppc == null || !ppc.isActiveAndEnabled)
                return;

            Camera cam = ppc.GetComponent<Camera>();
            if (cam == null)
                return;

            Vector2 gameViewSize = Handles.GetMainGameViewSize();
            int screenWidth = (int)gameViewSize.x;
            int screenHeight = (int)gameViewSize.y;
            if (screenWidth <= 0 || screenHeight <= 0)
                return;

            if (m_PreviewInternal == null)
                m_PreviewInternal = new PixelPerfectCameraInternal(ppc);

            m_PreviewInternal.CalculateCameraProperties(screenWidth, screenHeight);

            float playHalfHeight = m_PreviewInternal.orthoSize;
            float playAspect = (m_PreviewInternal.pixelRect != Rect.zero && m_PreviewInternal.pixelRect.height > 0.0f)
                ? (m_PreviewInternal.pixelRect.width / m_PreviewInternal.pixelRect.height)
                : ((float)screenWidth / screenHeight);
            float playHalfWidth = playHalfHeight * playAspect;

            Vector3 center = cam.transform.position;

            Color savedColor = Handles.color;
            Handles.color = Color.green;

            // Solid green rectangle: effective visible play-mode area
            m_PlayBoundsLine[0] = new Vector3(center.x - playHalfWidth, center.y - playHalfHeight, center.z);
            m_PlayBoundsLine[1] = new Vector3(center.x + playHalfWidth, center.y - playHalfHeight, center.z);
            m_PlayBoundsLine[2] = new Vector3(center.x + playHalfWidth, center.y + playHalfHeight, center.z);
            m_PlayBoundsLine[3] = new Vector3(center.x - playHalfWidth, center.y + playHalfHeight, center.z);
            m_PlayBoundsLine[4] = m_PlayBoundsLine[0];
            Handles.DrawPolyLine(m_PlayBoundsLine);

            // Dotted green rectangle: exact reference resolution bounds
            float refHalfWidth = (ppc.refResolutionX * 0.5f) / ppc.assetsPPU;
            float refHalfHeight = (ppc.refResolutionY * 0.5f) / ppc.assetsPPU;

            Vector3 bl = new Vector3(center.x - refHalfWidth, center.y - refHalfHeight, center.z);
            Vector3 br = new Vector3(center.x + refHalfWidth, center.y - refHalfHeight, center.z);
            Vector3 tr = new Vector3(center.x + refHalfWidth, center.y + refHalfHeight, center.z);
            Vector3 tl = new Vector3(center.x - refHalfWidth, center.y + refHalfHeight, center.z);

            const float dottedSpacing = 2.5f;
            Handles.DrawDottedLine(bl, br, dottedSpacing);
            Handles.DrawDottedLine(br, tr, dottedSpacing);
            Handles.DrawDottedLine(tr, tl, dottedSpacing);
            Handles.DrawDottedLine(tl, bl, dottedSpacing);

            Handles.color = savedColor;
        }
    }
}
