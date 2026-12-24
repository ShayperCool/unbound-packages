using System;
using System.Reflection;
using UnityEditor.ShaderGraph.Internal;

namespace UnityEditor.ShaderGraph
{
    /// <summary>
    /// Base class for Shader Graph nodes whose HLSL function signature and body are derived
    /// from a reflection-discovered C# method returning an HLSL function definition string.
    /// </summary>
    [Serializable]
    public abstract class CodeFunctionNode : AbstractMaterialNode, IGeneratesBodyCode, IGeneratesFunction
    {
        protected abstract MethodInfo GetFunctionToConvert();

        public virtual void GenerateNodeCode(ShaderStringBuilder sb, GenerationMode generationMode)
        {
            MethodInfo mi = GetFunctionToConvert();
            if (mi == null || sb == null)
                return;
            sb.AppendLine($"// {mi.Name}");
        }

        public virtual void GenerateNodeFunction(FunctionRegistry registry, GenerationMode generationMode)
        {
            MethodInfo mi = GetFunctionToConvert();
            if (mi == null || registry == null)
                return;

            ParameterInfo[] parameters = mi.GetParameters();
            object[] args = parameters.Length == 0 ? Array.Empty<object>() : new object[parameters.Length];
            if (mi.Invoke(null, args) is string body && !string.IsNullOrEmpty(body))
            {
                registry.ProvideFunction(mi.Name, sb => sb.AppendLines(body));
            }
        }
    }

    /// <summary>
    /// Clean-room Shader Graph editor preferences stored via EditorPrefs.
    /// </summary>
    public static class ShaderGraphPreferences
    {
        private const string kVariantLimitKey = "UnityEditor.ShaderGraph.VariantLimit";
        private const string kAutoAddRemoveBlocksKey = "UnityEditor.ShaderGraph.AutoAddRemoveBlocks";
        private const string kAllowDeprecatedBehaviorsKey = "UnityEditor.ShaderGraph.AllowDeprecatedBehaviors";
        private const string kZoomStepSizeKey = "UnityEditor.ShaderGraph.ZoomStepSize";

        public static int variantLimit
        {
            get => EditorPrefs.GetInt(kVariantLimitKey, 2048);
            set => EditorPrefs.SetInt(kVariantLimitKey, value);
        }

        public static bool autoAddRemoveBlocks
        {
            get => EditorPrefs.GetBool(kAutoAddRemoveBlocksKey, true);
            set => EditorPrefs.SetBool(kAutoAddRemoveBlocksKey, value);
        }

        public static bool allowDeprecatedBehaviors
        {
            get => EditorPrefs.GetBool(kAllowDeprecatedBehaviorsKey, false);
            set => EditorPrefs.SetBool(kAllowDeprecatedBehaviorsKey, value);
        }

        public static float zoomStepSize
        {
            get => EditorPrefs.GetFloat(kZoomStepSizeKey, 0.5f);
            set => EditorPrefs.SetFloat(kZoomStepSizeKey, value);
        }
    }
}
