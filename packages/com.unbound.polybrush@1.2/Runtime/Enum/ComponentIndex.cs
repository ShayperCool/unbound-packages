// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal enum ComponentIndex
    {
        R = 0,
        X = 0,
        G = 1,
        Y = 1,
        B = 2,
        Z = 2,
        A = 3,
        W = 3
    }

    internal enum ComponentIndexType
    {
        Vector = 0,
        Color = 1,
        Index = 2
    }

    internal static class ComponentIndexUtility
    {
        internal static readonly GUIContent[] ComponentIndexPopupDescriptions =
        {
            new GUIContent("X (R)"),
            new GUIContent("Y (G)"),
            new GUIContent("Z (B)"),
            new GUIContent("W (A)")
        };

        internal static readonly int[] ComponentIndexPopupValues = { 0, 1, 2, 3 };

        internal static uint ToFlag(this ComponentIndex index)
        {
            int idx = (int)index + 1;
            return idx < 3 ? (uint)idx : (idx == 3 ? 4u : 8u);
        }

        internal static string GetString(this ComponentIndex component, ComponentIndexType type = ComponentIndexType.Vector)
        {
            switch (type)
            {
                case ComponentIndexType.Color:
                    switch ((int)component)
                    {
                        case 0: return "R";
                        case 1: return "G";
                        case 2: return "B";
                        case 3: return "A";
                        default: return "R";
                    }
                case ComponentIndexType.Index:
                    return ((int)component).ToString();
                default:
                    switch ((int)component)
                    {
                        case 0: return "X";
                        case 1: return "Y";
                        case 2: return "Z";
                        case 3: return "W";
                        default: return "X";
                    }
            }
        }
    }
}
