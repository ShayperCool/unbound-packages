// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.AI.Navigation.Editor
{
    internal static class NavMeshSurfaceSelectionTracker
    {
        static readonly List<NavMeshSurface> s_SelectedSurfaces = new List<NavMeshSurface>();

        internal static IReadOnlyList<NavMeshSurface> selectedSurfaces => s_SelectedSurfaces;

        internal static void RefreshSelection()
        {
            s_SelectedSurfaces.Clear();
            var objects = Selection.gameObjects;
            if (objects == null)
                return;

            for (int i = 0; i < objects.Length; i++)
            {
                var go = objects[i];
                if (go == null)
                    continue;

                var surface = go.GetComponent<NavMeshSurface>();
                if (surface != null && !s_SelectedSurfaces.Contains(surface))
                    s_SelectedSurfaces.Add(surface);
            }
        }
    }
}
