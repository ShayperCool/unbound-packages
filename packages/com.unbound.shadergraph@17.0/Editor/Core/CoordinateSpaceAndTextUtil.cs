using System;
using System.Text;
using UnityEditor.Graphing;
using UnityEditor.ShaderGraph.Internal;

namespace UnityEditor.ShaderGraph.Internal
{
    public static class CoordinateSpaceExtensions
    {
        public static NeededCoordinateSpace ToNeededCoordinateSpace(this CoordinateSpace space)
        {
            switch (space)
            {
                case CoordinateSpace.Object: return NeededCoordinateSpace.Object;
                case CoordinateSpace.View: return NeededCoordinateSpace.View;
                case CoordinateSpace.World: return NeededCoordinateSpace.World;
                case CoordinateSpace.Tangent: return NeededCoordinateSpace.Tangent;
                case CoordinateSpace.AbsoluteWorld: return NeededCoordinateSpace.AbsoluteWorld;
                case CoordinateSpace.Screen: return NeededCoordinateSpace.Screen;
                default: return NeededCoordinateSpace.None;
            }
        }

        public static CoordinateSpace ToCoordinateSpace(this NeededCoordinateSpace space)
        {
            switch (space)
            {
                case NeededCoordinateSpace.Object: return CoordinateSpace.Object;
                case NeededCoordinateSpace.View: return CoordinateSpace.View;
                case NeededCoordinateSpace.World: return CoordinateSpace.World;
                case NeededCoordinateSpace.Tangent: return CoordinateSpace.Tangent;
                case NeededCoordinateSpace.AbsoluteWorld: return CoordinateSpace.AbsoluteWorld;
                case NeededCoordinateSpace.Screen: return CoordinateSpace.Screen;
                default: return CoordinateSpace.Object;
            }
        }

        public static string ToVariableName(this CoordinateSpace space, InterpolatorType type)
        {
            switch (type)
            {
                case InterpolatorType.Position:
                    switch (space)
                    {
                        case CoordinateSpace.Object: return "ObjectSpacePosition";
                        case CoordinateSpace.View: return "ViewSpacePosition";
                        case CoordinateSpace.World: return "WorldSpacePosition";
                        case CoordinateSpace.Tangent: return "TangentSpacePosition";
                        case CoordinateSpace.AbsoluteWorld: return "AbsoluteWorldSpacePosition";
                        case CoordinateSpace.Screen: return "ScreenPosition";
                    }
                    break;
                case InterpolatorType.Normal:
                    switch (space)
                    {
                        case CoordinateSpace.Object: return "ObjectSpaceNormal";
                        case CoordinateSpace.View: return "ViewSpaceNormal";
                        case CoordinateSpace.World: return "WorldSpaceNormal";
                        case CoordinateSpace.Tangent: return "TangentSpaceNormal";
                        case CoordinateSpace.AbsoluteWorld: return "WorldSpaceNormal";
                    }
                    break;
                case InterpolatorType.BiTangent:
                    switch (space)
                    {
                        case CoordinateSpace.Object: return "ObjectSpaceBiTangent";
                        case CoordinateSpace.View: return "ViewSpaceBiTangent";
                        case CoordinateSpace.World: return "WorldSpaceBiTangent";
                        case CoordinateSpace.Tangent: return "TangentSpaceBiTangent";
                        case CoordinateSpace.AbsoluteWorld: return "WorldSpaceBiTangent";
                    }
                    break;
                case InterpolatorType.Tangent:
                    switch (space)
                    {
                        case CoordinateSpace.Object: return "ObjectSpaceTangent";
                        case CoordinateSpace.View: return "ViewSpaceTangent";
                        case CoordinateSpace.World: return "WorldSpaceTangent";
                        case CoordinateSpace.Tangent: return "TangentSpaceTangent";
                        case CoordinateSpace.AbsoluteWorld: return "WorldSpaceTangent";
                    }
                    break;
                case InterpolatorType.ViewDirection:
                    switch (space)
                    {
                        case CoordinateSpace.Object: return "ObjectSpaceViewDirection";
                        case CoordinateSpace.View: return "ViewSpaceViewDirection";
                        case CoordinateSpace.World: return "WorldSpaceViewDirection";
                        case CoordinateSpace.Tangent: return "TangentSpaceViewDirection";
                        case CoordinateSpace.AbsoluteWorld: return "WorldSpaceViewDirection";
                    }
                    break;
                case InterpolatorType.PositionPredisplacement:
                    switch (space)
                    {
                        case CoordinateSpace.Object: return "ObjectSpacePositionPredisplacement";
                        case CoordinateSpace.View: return "ViewSpacePositionPredisplacement";
                        case CoordinateSpace.World: return "WorldSpacePositionPredisplacement";
                        case CoordinateSpace.Tangent: return "TangentSpacePositionPredisplacement";
                        case CoordinateSpace.AbsoluteWorld: return "AbsoluteWorldSpacePositionPredisplacement";
                    }
                    break;
            }
            return "WorldSpacePosition";
        }
    }
}

namespace UnityEditor.ShaderGraph
{
    public static class TextUtil
    {
        public static string PascalToLabel(this string pascalString)
        {
            if (string.IsNullOrEmpty(pascalString))
                return pascalString ?? string.Empty;

            bool needsSpaces = false;
            for (int i = 1; i < pascalString.Length; i++)
            {
                char prev = pascalString[i - 1];
                char cur = pascalString[i];
                if (char.IsUpper(cur) && (char.IsLower(prev) || (i + 1 < pascalString.Length && char.IsLower(pascalString[i + 1]))))
                {
                    needsSpaces = true;
                    break;
                }
            }

            if (!needsSpaces)
                return pascalString;

            var sb = new StringBuilder(pascalString.Length + 8);
            sb.Append(pascalString[0]);
            for (int i = 1; i < pascalString.Length; i++)
            {
                char prev = pascalString[i - 1];
                char cur = pascalString[i];
                if (char.IsUpper(cur) && prev != ' ' && (char.IsLower(prev) || (i + 1 < pascalString.Length && char.IsLower(pascalString[i + 1]))))
                {
                    sb.Append(' ');
                }
                sb.Append(cur);
            }
            return sb.ToString();
        }
    }

    public static class GenerationModeExtensions
    {
        public static bool IsPreview(this GenerationMode mode) => mode == GenerationMode.Preview;
    }

    public static class GenerationUtils
    {
        private static readonly string[] s_DefaultSharedTemplateDirectories =
        {
            "Packages/com.unity.shadergraph/Editor/Generation/Templates"
        };

        public static string FinalCustomEditorString(ICanChangeShaderGUI canChangeShaderGUI)
        {
            if (canChangeShaderGUI != null && canChangeShaderGUI.OverrideEnabled && !string.IsNullOrEmpty(canChangeShaderGUI.ShaderGUIOverride))
                return canChangeShaderGUI.ShaderGUIOverride;
            return "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI";
        }

        public static string[] GetDefaultSharedTemplateDirectories() => s_DefaultSharedTemplateDirectories;
    }
}
