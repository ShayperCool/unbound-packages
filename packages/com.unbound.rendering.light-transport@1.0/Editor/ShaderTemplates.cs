using System.IO;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;

namespace UnityEditor.Rendering.UnifiedRayTracing
{
    internal class ShaderTemplates
    {
        internal class DoCreateUnifiedRayTracingShaders : EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile)
            {
                string dir = Path.GetDirectoryName(pathName);
                string baseName = Path.GetFileNameWithoutExtension(pathName);
                if (string.IsNullOrEmpty(dir))
                    dir = "Assets";

                string urtPath = Path.Combine(dir, baseName + ".urtshader");
                string template =
                    "#include \"Packages/com.unity.rendering.light-transport/Runtime/UnifiedRayTracing/Common.hlsl\"\n" +
                    "#include \"Packages/com.unity.rendering.light-transport/Runtime/UnifiedRayTracing/FetchGeometry.hlsl\"\n" +
                    "#include \"Packages/com.unity.rendering.light-transport/Runtime/UnifiedRayTracing/TraceRay.hlsl\"\n\n" +
                    "UNIFIED_RT_DECLARE_ACCEL_STRUCT(_AccelStruct);\n\n" +
                    "void RayGenExecute(UnifiedRT::DispatchInfo dispatchInfo)\n" +
                    "{\n" +
                    "}\n";

                File.WriteAllText(urtPath, template);
                AssetDatabase.ImportAsset(urtPath);
                Object asset = AssetDatabase.LoadAssetAtPath<Object>(urtPath);
                ProjectWindowUtil.ShowCreatedAsset(asset);
            }
        }
    }
}
