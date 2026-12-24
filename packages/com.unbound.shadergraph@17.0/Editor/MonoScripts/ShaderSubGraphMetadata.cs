using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    public sealed class ShaderSubGraphMetadata : ScriptableObject
    {
        public List<UnityEngine.Object> assetDependencies = new List<UnityEngine.Object>();
    }
}
