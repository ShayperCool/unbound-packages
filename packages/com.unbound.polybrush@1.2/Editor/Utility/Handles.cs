// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class PolyHandles
    {
        internal static void DrawBrushHandle(Vector3 position, Vector3 normal, float radius, float falloff, Color color)
        {
            Color prev = Handles.color;
            Vector3 n = normal.sqrMagnitude > 1e-6f ? normal.normalized : Vector3.up;

            Handles.color = color;
            Handles.DrawWireDisc(position, n, radius);

            float innerRadius = radius * (1f - Mathf.Clamp01(falloff));
            if (innerRadius > 0.0001f && innerRadius < radius)
            {
                Color innerColor = color;
                innerColor.a *= 0.55f;
                Handles.color = innerColor;
                Handles.DrawWireDisc(position, n, innerRadius);
            }

            float normalLen = Mathf.Max(0.15f, radius * 0.35f);
            Handles.color = color;
            Handles.DrawLine(position, position + n * normalLen);

            Handles.color = prev;
        }
    }
}
