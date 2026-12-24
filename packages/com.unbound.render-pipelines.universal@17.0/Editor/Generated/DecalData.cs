namespace UnityEditor.Rendering.Universal.ShaderGraph
{
    internal sealed partial class UniversalDecalSubTarget
    {
        [System.Serializable]
        internal partial class DecalData
        {
            public bool affectsAlbedo;
            public bool affectsNormalBlend;
            public bool affectsNormal;
            public bool affectsMAOS;
            public bool affectsEmission;
            public int drawOrder;
            public bool supportLodCrossFade;
            public bool angleFade;
        }
    }
}
