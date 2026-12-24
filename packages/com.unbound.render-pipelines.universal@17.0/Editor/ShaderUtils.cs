// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace Unity.Rendering.Universal
{
    public static partial class ShaderUtils
    {

        internal enum ShaderID
        {
            Unknown = -1,
            Lit = 0,
            SimpleLit = 1,
            Unlit = 2,
            TerrainLit = 3,
            ParticlesLit = 4,
            ParticlesSimpleLit = 5,
            ParticlesUnlit = 6,
            BakedLit = 7,
            SpeedTree7 = 8,
            SpeedTree7Billboard = 9,
            SpeedTree8 = 10,
            ComplexLit = 11,
            SG_Unlit = 1000,
            SG_Lit = 1001,
            SG_Decal = 1002,
            SG_SpriteUnlit = 1003,
            SG_SpriteLit = 1004,
            SG_SpriteCustomLit = 1005,
            SG_SixWaySmokeLit = 1006,
            SG_Fullscreen = 1007,
            SG_SpeedTree9 = 1008,
        }

        internal enum MaterialUpdateType
        {
            CreatedNewMaterial,
            ChangedAssignedShader,
            ModifiedShader,
            ModifiedMaterial,
        }

        internal static void UpdateMaterial(UnityEngine.Material material, MaterialUpdateType updateType, ShaderID shaderID = ShaderID.Unknown)
        {
            if (material == null)
                return;
            if (material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > 0.5f)
                material.EnableKeyword("_ALPHATEST_ON");
            else
                material.DisableKeyword("_ALPHATEST_ON");
        }
    }

}
