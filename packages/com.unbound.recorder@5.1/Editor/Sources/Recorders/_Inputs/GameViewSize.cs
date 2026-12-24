// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    internal static class GameViewSize
    {
        public static void GetGameRenderSize(out int width, out int height)
        {
            Vector2 size = Handles.GetMainGameViewSize();
            width = Mathf.Max(1, Mathf.RoundToInt(size.x));
            height = Mathf.Max(1, Mathf.RoundToInt(size.y));
        }
    }
}
