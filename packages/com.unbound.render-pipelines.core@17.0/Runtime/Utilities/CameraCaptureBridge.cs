// Clean-room CameraCaptureBridge implementation.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering
{
    public static partial class CameraCaptureBridge
    {
        private static readonly Dictionary<Camera, HashSet<Action<RenderTargetIdentifier, CommandBuffer>>> s_ActionDict =
            new Dictionary<Camera, HashSet<Action<RenderTargetIdentifier, CommandBuffer>>>();

        public static bool enabled { get; set; }

        public static IEnumerator<Action<RenderTargetIdentifier, CommandBuffer>> GetCaptureActions(Camera camera)
        {
            if (camera == null || !s_ActionDict.TryGetValue(camera, out var actions) || actions.Count == 0)
                return null;
            return actions.GetEnumerator();
        }

        public static void AddCaptureAction(Camera camera, Action<RenderTargetIdentifier, CommandBuffer> action)
        {
            if (camera == null || action == null)
                return;
            if (!s_ActionDict.TryGetValue(camera, out var actions))
            {
                actions = new HashSet<Action<RenderTargetIdentifier, CommandBuffer>>();
                s_ActionDict.Add(camera, actions);
            }
            actions.Add(action);
        }

        public static void RemoveCaptureAction(Camera camera, Action<RenderTargetIdentifier, CommandBuffer> action)
        {
            if (camera == null || action == null)
                return;
            if (s_ActionDict.TryGetValue(camera, out var actions))
                actions.Remove(action);
        }
    }
}
