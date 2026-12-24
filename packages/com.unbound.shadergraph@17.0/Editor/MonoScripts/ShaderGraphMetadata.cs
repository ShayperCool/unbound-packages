using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    public sealed class ShaderGraphMetadata : ScriptableObject
    {
        public string outputNodeTypeName;
        public List<UnityEngine.Object> assetDependencies = new List<UnityEngine.Object>();
        public List<MinimalCategoryData> categoryDatas = new List<MinimalCategoryData>();
    }
}
