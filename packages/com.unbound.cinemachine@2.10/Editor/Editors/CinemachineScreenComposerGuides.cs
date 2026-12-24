// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    public class CinemachineScreenComposerGuides
    {
        public const float kGuideBarWidthPx = 3f;
        public static bool sDraggableGameWindowGuides = true;

        public delegate Rect RectGetter();
        public delegate void RectSetter(Rect r);
        public delegate SerializedObject ObjectGetter();

        public RectGetter GetHardGuide;
        public RectGetter GetSoftGuide;
        public RectSetter SetHardGuide;
        public RectSetter SetSoftGuide;
        public ObjectGetter Target;

        public void SetNewBounds(Rect oldHard, Rect oldSoft, Rect newHard, Rect newSoft)
        {
            if (oldSoft != newSoft && SetSoftGuide != null)
                SetSoftGuide(newSoft);
            if (oldHard != newHard && SetHardGuide != null)
                SetHardGuide(newHard);
        }

        public void OnGUI_DrawGuides(bool isLive, Camera outputCamera, LensSettings lens, bool showHardGuides)
        {
            if (!isLive || outputCamera == null || GetSoftGuide == null || GetHardGuide == null)
                return;

            Rect screenRect = outputCamera.pixelRect;
            Rect soft = GetSoftGuide();
            Rect hard = GetHardGuide();

            Color softColor = new Color(0.2f, 0.7f, 1f, 0.2f);
            Color hardColor = new Color(1f, 0.25f, 0.25f, 0.2f);

            Rect softPx = new Rect(
                screenRect.x + soft.x * screenRect.width,
                screenRect.y + soft.y * screenRect.height,
                soft.width * screenRect.width,
                soft.height * screenRect.height);
            EditorGUI.DrawRect(softPx, softColor);

            if (showHardGuides)
            {
                Rect hardPx = new Rect(
                    screenRect.x + hard.x * screenRect.width,
                    screenRect.y + hard.y * screenRect.height,
                    hard.width * screenRect.width,
                    hard.height * screenRect.height);
                EditorGUI.DrawRect(new Rect(hardPx.xMin, hardPx.yMin, hardPx.width, kGuideBarWidthPx), hardColor);
                EditorGUI.DrawRect(new Rect(hardPx.xMin, hardPx.yMax - kGuideBarWidthPx, hardPx.width, kGuideBarWidthPx), hardColor);
                EditorGUI.DrawRect(new Rect(hardPx.xMin, hardPx.yMin, kGuideBarWidthPx, hardPx.height), hardColor);
                EditorGUI.DrawRect(new Rect(hardPx.xMax - kGuideBarWidthPx, hardPx.yMin, kGuideBarWidthPx, hardPx.height), hardColor);
            }
        }
    }
}
