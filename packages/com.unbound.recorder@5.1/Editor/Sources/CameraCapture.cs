// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder.Input
{
    internal static class CameraCapture
    {
        public static Camera FindCamera(ImageSource source, string cameraTag)
        {
            switch (source)
            {
                case ImageSource.MainCamera:
                    return Camera.main;

                case ImageSource.TaggedCamera:
                    if (!string.IsNullOrEmpty(cameraTag))
                    {
                        try
                        {
                            var go = GameObject.FindWithTag(cameraTag);
                            if (go != null)
                            {
                                var cam = go.GetComponent<Camera>();
                                if (cam != null)
                                    return cam;
                            }
                        }
                        catch (UnityException)
                        {
                            // Tag does not exist in TagManager
                        }
                    }
                    return null;

                case ImageSource.ActiveCamera:
                default:
                    if (Camera.main != null && Camera.main.isActiveAndEnabled)
                        return Camera.main;
                    var all = Camera.allCameras;
                    Camera best = null;
                    for (int i = 0; i < all.Length; i++)
                    {
                        var c = all[i];
                        if (c == null || !c.isActiveAndEnabled || c.targetTexture != null)
                            continue;
                        if (best == null || c.depth >= best.depth)
                            best = c;
                    }
                    return best;
            }
        }

        public static void RenderCameraToTarget(Camera camera, RenderTexture target, bool captureAlpha)
        {
            if (camera == null || target == null)
                return;

            var prevTarget = camera.targetTexture;
            var prevClearFlags = camera.clearFlags;
            var prevBg = camera.backgroundColor;

            try
            {
                camera.targetTexture = target;
                if (captureAlpha)
                {
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    var bg = prevBg;
                    bg.a = 0.0f;
                    camera.backgroundColor = bg;
                }
                camera.Render();
            }
            finally
            {
                camera.targetTexture = prevTarget;
                camera.clearFlags = prevClearFlags;
                camera.backgroundColor = prevBg;
            }
        }
    }
}
