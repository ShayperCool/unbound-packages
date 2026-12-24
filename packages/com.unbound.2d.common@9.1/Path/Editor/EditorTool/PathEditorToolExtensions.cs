using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal static class PathEditorToolExtensions
    {
        public static void CycleTangentMode<T>(this PathEditorTool<T> pathEditorTool) where T : ScriptablePath
        {
            if (pathEditorTool == null || pathEditorTool.target == null)
                return;

            T path = pathEditorTool.GetPath(pathEditorTool.target);
            if (path == null || path.selection == null || path.selection.Count == 0)
                return;

            path.undoObject?.RegisterUndo("Cycle Tangent Mode");
            int[] selected = path.selection.elements;
            for (int i = 0; i < selected.Length; i++)
            {
                int idx = selected[i];
                if (idx < 0 || idx >= path.pointCount) continue;
                TangentMode next = (TangentMode)(((int)path.GetPoint(idx).tangentMode + 1) % 3);
                path.SetTangentMode(idx, next);
            }
            pathEditorTool.SetPath(pathEditorTool.target);
        }

        public static void MirrorTangent<T>(this PathEditorTool<T> pathEditorTool) where T : ScriptablePath
        {
            if (pathEditorTool == null || pathEditorTool.target == null)
                return;

            T path = pathEditorTool.GetPath(pathEditorTool.target);
            if (path == null || path.selection == null || path.selection.Count == 0)
                return;

            path.undoObject?.RegisterUndo("Mirror Tangent");
            int[] selected = path.selection.elements;
            for (int i = 0; i < selected.Length; i++)
            {
                int idx = selected[i];
                if (idx < 0 || idx >= path.pointCount) continue;
                path.MirrorTangent(idx);
            }
            pathEditorTool.SetPath(pathEditorTool.target);
        }
    }
}
