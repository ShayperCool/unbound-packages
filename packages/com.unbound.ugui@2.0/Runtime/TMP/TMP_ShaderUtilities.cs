// Clean-room Unbound TMP ShaderUtilities (MIT License)
using UnityEngine;

namespace TMPro
{
    public static partial class ShaderUtilities
    {
        public static int ID_MainTex;
        public static int ID_FaceTex;
        public static int ID_FaceColor;
        public static int ID_FaceDilate;
        public static int ID_Shininess;
        public static int ID_OutlineOffset1;
        public static int ID_OutlineOffset2;
        public static int ID_OutlineOffset3;
        public static int ID_OutlineMode;
        public static int ID_IsoPerimeter;
        public static int ID_Softness;
        public static int ID_UnderlayColor;
        public static int ID_UnderlayOffsetX;
        public static int ID_UnderlayOffsetY;
        public static int ID_UnderlayDilate;
        public static int ID_UnderlaySoftness;
        public static int ID_UnderlayOffset;
        public static int ID_UnderlayIsoPerimeter;
        public static int ID_WeightNormal;
        public static int ID_WeightBold;
        public static int ID_OutlineTex;
        public static int ID_OutlineWidth;
        public static int ID_OutlineSoftness;
        public static int ID_OutlineColor;
        public static int ID_Outline2Color;
        public static int ID_Outline2Width;
        public static int ID_Padding;
        public static int ID_GradientScale;
        public static int ID_ScaleX;
        public static int ID_ScaleY;
        public static int ID_PerspectiveFilter;
        public static int ID_Sharpness;
        public static int ID_TextureWidth;
        public static int ID_TextureHeight;
        public static int ID_BevelAmount;
        public static int ID_GlowColor;
        public static int ID_GlowOffset;
        public static int ID_GlowPower;
        public static int ID_GlowOuter;
        public static int ID_GlowInner;
        public static int ID_LightAngle;
        public static int ID_EnvMap;
        public static int ID_EnvMatrix;
        public static int ID_EnvMatrixRotation;
        public static int ID_MaskCoord;
        public static int ID_ClipRect;
        public static int ID_MaskSoftnessX;
        public static int ID_MaskSoftnessY;
        public static int ID_VertexOffsetX;
        public static int ID_VertexOffsetY;
        public static int ID_UseClipRect;
        public static int ID_StencilID;
        public static int ID_StencilOp;
        public static int ID_StencilComp;
        public static int ID_StencilReadMask;
        public static int ID_StencilWriteMask;
        public static int ID_ShaderFlags;
        public static int ID_ScaleRatio_A;
        public static int ID_ScaleRatio_B;
        public static int ID_ScaleRatio_C;

        public static string Keyword_Bevel = "BEVEL_ON";
        public static string Keyword_Glow = "GLOW_ON";
        public static string Keyword_Underlay = "UNDERLAY_ON";
        public static string Keyword_Ratios = "RATIOS_OFF";
        public static string Keyword_MASK_SOFT = "MASK_SOFT";
        public static string Keyword_MASK_HARD = "MASK_HARD";
        public static string Keyword_MASK_TEX = "MASK_TEX";
        public static string Keyword_Outline = "OUTLINE_ON";

        public static string ShaderTag_ZTestMode = "unity_GUIZTestMode";
        public static string ShaderTag_CullMode = "_CullMode";

        public static bool isInitialized = false;

        static ShaderUtilities()
        {
            GetShaderPropertyIDs();
        }

        public static void GetShaderPropertyIDs()
        {
            if (isInitialized) return;
            isInitialized = true;

            ID_MainTex = Shader.PropertyToID("_MainTex");
            ID_FaceTex = Shader.PropertyToID("_FaceTex");
            ID_FaceColor = Shader.PropertyToID("_FaceColor");
            ID_FaceDilate = Shader.PropertyToID("_FaceDilate");
            ID_Shininess = Shader.PropertyToID("_FaceShininess");
            ID_OutlineOffset1 = Shader.PropertyToID("_OutlineOffset1");
            ID_OutlineOffset2 = Shader.PropertyToID("_OutlineOffset2");
            ID_OutlineOffset3 = Shader.PropertyToID("_OutlineOffset3");
            ID_OutlineMode = Shader.PropertyToID("_OutlineMode");
            ID_IsoPerimeter = Shader.PropertyToID("_IsoPerimeter");
            ID_Softness = Shader.PropertyToID("_Softness");
            ID_UnderlayColor = Shader.PropertyToID("_UnderlayColor");
            ID_UnderlayOffsetX = Shader.PropertyToID("_UnderlayOffsetX");
            ID_UnderlayOffsetY = Shader.PropertyToID("_UnderlayOffsetY");
            ID_UnderlayDilate = Shader.PropertyToID("_UnderlayDilate");
            ID_UnderlaySoftness = Shader.PropertyToID("_UnderlaySoftness");
            ID_UnderlayOffset = Shader.PropertyToID("_UnderlayOffset");
            ID_UnderlayIsoPerimeter = Shader.PropertyToID("_UnderlayIsoPerimeter");
            ID_WeightNormal = Shader.PropertyToID("_WeightNormal");
            ID_WeightBold = Shader.PropertyToID("_WeightBold");
            ID_OutlineTex = Shader.PropertyToID("_OutlineTex");
            ID_OutlineWidth = Shader.PropertyToID("_OutlineWidth");
            ID_OutlineSoftness = Shader.PropertyToID("_OutlineSoftness");
            ID_OutlineColor = Shader.PropertyToID("_OutlineColor");
            ID_Outline2Color = Shader.PropertyToID("_Outline2Color");
            ID_Outline2Width = Shader.PropertyToID("_Outline2Width");
            ID_Padding = Shader.PropertyToID("_Padding");
            ID_GradientScale = Shader.PropertyToID("_GradientScale");
            ID_ScaleX = Shader.PropertyToID("_ScaleX");
            ID_ScaleY = Shader.PropertyToID("_ScaleY");
            ID_PerspectiveFilter = Shader.PropertyToID("_PerspectiveFilter");
            ID_Sharpness = Shader.PropertyToID("_Sharpness");
            ID_TextureWidth = Shader.PropertyToID("_TextureWidth");
            ID_TextureHeight = Shader.PropertyToID("_TextureHeight");
            ID_BevelAmount = Shader.PropertyToID("_Bevel");
            ID_GlowColor = Shader.PropertyToID("_GlowColor");
            ID_GlowOffset = Shader.PropertyToID("_GlowOffset");
            ID_GlowPower = Shader.PropertyToID("_GlowPower");
            ID_GlowOuter = Shader.PropertyToID("_GlowOuter");
            ID_GlowInner = Shader.PropertyToID("_GlowInner");
            ID_LightAngle = Shader.PropertyToID("_LightAngle");
            ID_EnvMap = Shader.PropertyToID("_Cube");
            ID_EnvMatrix = Shader.PropertyToID("_EnvMatrix");
            ID_EnvMatrixRotation = Shader.PropertyToID("_EnvMatrixRotation");
            ID_MaskCoord = Shader.PropertyToID("_ClipRect");
            ID_ClipRect = Shader.PropertyToID("_ClipRect");
            ID_MaskSoftnessX = Shader.PropertyToID("_MaskSoftnessX");
            ID_MaskSoftnessY = Shader.PropertyToID("_MaskSoftnessY");
            ID_VertexOffsetX = Shader.PropertyToID("_VertexOffsetX");
            ID_VertexOffsetY = Shader.PropertyToID("_VertexOffsetY");
            ID_UseClipRect = Shader.PropertyToID("_UseClipRect");
            ID_StencilID = Shader.PropertyToID("_Stencil");
            ID_StencilOp = Shader.PropertyToID("_StencilOp");
            ID_StencilComp = Shader.PropertyToID("_StencilComp");
            ID_StencilReadMask = Shader.PropertyToID("_StencilReadMask");
            ID_StencilWriteMask = Shader.PropertyToID("_StencilWriteMask");
            ID_ShaderFlags = Shader.PropertyToID("_ShaderFlags");
            ID_ScaleRatio_A = Shader.PropertyToID("_ScaleRatioA");
            ID_ScaleRatio_B = Shader.PropertyToID("_ScaleRatioB");
            ID_ScaleRatio_C = Shader.PropertyToID("_ScaleRatioC");
        }

        private static void SetRatioIfChanged(Material mat, int propId, float value)
        {
            if (mat.HasProperty(propId) && mat.GetFloat(propId) != value)
                mat.SetFloat(propId, value);
        }

        internal static bool HasRatiosOff(Material mat)
        {
            if (mat.IsKeywordEnabled(Keyword_Ratios))
                return true;
            var keywords = mat.shaderKeywords;
            if (keywords != null)
            {
                for (int i = 0; i < keywords.Length; i++)
                {
                    if (keywords[i] == Keyword_Ratios)
                        return true;
                }
            }
            return false;
        }

        public static void UpdateShaderRatios(Material mat)
        {
            if (!isInitialized) GetShaderPropertyIDs();
            if (mat == null || !mat.HasProperty(ID_GradientScale))
                return;

            UpdateShaderRatiosCore(mat, HasRatiosOff(mat));
        }

        internal static void UpdateShaderRatiosCore(Material mat, bool ratiosOff)
        {
            if (!isInitialized) GetShaderPropertyIDs();
            if (mat == null || !mat.HasProperty(ID_GradientScale))
                return;

            if (ratiosOff)
            {
                SetRatioIfChanged(mat, ID_ScaleRatio_A, 1f);
                SetRatioIfChanged(mat, ID_ScaleRatio_B, 1f);
                SetRatioIfChanged(mat, ID_ScaleRatio_C, 1f);
                return;
            }

            float gradScale = mat.GetFloat(ID_GradientScale);
            if (gradScale <= 0f)
                return;

            float weightNormal = mat.HasProperty(ID_WeightNormal) ? mat.GetFloat(ID_WeightNormal) : 0f;
            float weightBold = mat.HasProperty(ID_WeightBold) ? mat.GetFloat(ID_WeightBold) : 0f;
            float weight = Mathf.Max(weightNormal, weightBold) / 4f;

            float faceDilate = mat.HasProperty(ID_FaceDilate) ? mat.GetFloat(ID_FaceDilate) : 0f;
            float outlineWidth = mat.HasProperty(ID_OutlineWidth) ? mat.GetFloat(ID_OutlineWidth) : 0f;
            float outlineSoftness = mat.HasProperty(ID_OutlineSoftness) ? mat.GetFloat(ID_OutlineSoftness) : 0f;

            float range = gradScale - 1f;
            float tA = Mathf.Max(1f, weight + faceDilate + outlineWidth + outlineSoftness);
            float ratioA = range / (gradScale * tA);
            SetRatioIfChanged(mat, ID_ScaleRatio_A, ratioA);

            float remainingRange = Mathf.Max(0f, range * (1f - weight - faceDilate));

            if (mat.HasProperty(ID_GlowOuter))
            {
                float glowOffset = mat.HasProperty(ID_GlowOffset) ? mat.GetFloat(ID_GlowOffset) : 0f;
                float glowOuter = mat.GetFloat(ID_GlowOuter);
                float tB = Mathf.Max(1f, glowOffset + glowOuter);
                float ratioB = remainingRange / (gradScale * tB);
                SetRatioIfChanged(mat, ID_ScaleRatio_B, ratioB);
            }
            else
            {
                SetRatioIfChanged(mat, ID_ScaleRatio_B, 1f);
            }

            if (mat.HasProperty(ID_UnderlayOffsetX) || mat.HasProperty(ID_UnderlayOffsetY) ||
                mat.HasProperty(ID_UnderlayDilate) || mat.HasProperty(ID_UnderlaySoftness))
            {
                float offsetX = mat.HasProperty(ID_UnderlayOffsetX) ? Mathf.Abs(mat.GetFloat(ID_UnderlayOffsetX)) : 0f;
                float offsetY = mat.HasProperty(ID_UnderlayOffsetY) ? Mathf.Abs(mat.GetFloat(ID_UnderlayOffsetY)) : 0f;
                float underlayDilate = mat.HasProperty(ID_UnderlayDilate) ? mat.GetFloat(ID_UnderlayDilate) : 0f;
                float underlaySoftness = mat.HasProperty(ID_UnderlaySoftness) ? mat.GetFloat(ID_UnderlaySoftness) : 0f;
                float tC = Mathf.Max(1f, Mathf.Max(offsetX, offsetY) + underlayDilate + underlaySoftness);
                float ratioC = remainingRange / (gradScale * tC);
                SetRatioIfChanged(mat, ID_ScaleRatio_C, ratioC);
            }
            else
            {
                SetRatioIfChanged(mat, ID_ScaleRatio_C, 1f);
            }
        }

        public static Vector4 GetFontExtent(Material material)
        {
            return Vector4.zero;
        }

        public static bool IsMaskingEnabled(Material material)
        {
            if (material == null || !material.HasProperty(ID_ClipRect))
                return false;
            return material.IsKeywordEnabled(Keyword_MASK_SOFT) ||
                   material.IsKeywordEnabled(Keyword_MASK_HARD) ||
                   material.IsKeywordEnabled(Keyword_MASK_TEX);
        }

        public static float GetPadding(Material material, bool enableExtraPadding, bool isBold)
        {
            if (!isInitialized) GetShaderPropertyIDs();
            if (material == null || !material.HasProperty(ID_GradientScale))
                return 0f;

            return GetPaddingCore(material, enableExtraPadding, HasRatiosOff(material));
        }

        internal static float GetPaddingCore(Material material, bool enableExtraPadding, bool ratiosOff)
        {
            if (!isInitialized) GetShaderPropertyIDs();
            if (material == null || !material.HasProperty(ID_GradientScale))
                return 0f;

            float gradScale = material.GetFloat(ID_GradientScale);
            if (gradScale <= 0f)
                return 0f;

            UpdateShaderRatiosCore(material, ratiosOff);

            const float baseBorder = 1.25f;
            if (enableExtraPadding || ratiosOff)
                return gradScale + baseBorder;

            float scaleRatioA = material.HasProperty(ID_ScaleRatio_A) ? material.GetFloat(ID_ScaleRatio_A) : 1f;
            float faceDilate = material.HasProperty(ID_FaceDilate) ? material.GetFloat(ID_FaceDilate) : 0f;
            float outlineWidth = material.HasProperty(ID_OutlineWidth) ? material.GetFloat(ID_OutlineWidth) : 0f;
            float outlineSoftness = material.HasProperty(ID_OutlineSoftness) ? material.GetFloat(ID_OutlineSoftness) : 0f;

            float uniformPad = faceDilate * scaleRatioA * gradScale;
            float padding = Mathf.Max(0f, uniformPad + (outlineWidth + outlineSoftness) * scaleRatioA * gradScale);

            if (material.IsKeywordEnabled(Keyword_Glow) && material.HasProperty(ID_GlowOuter))
            {
                float scaleRatioB = material.HasProperty(ID_ScaleRatio_B) ? material.GetFloat(ID_ScaleRatio_B) : 1f;
                float glowOffset = material.HasProperty(ID_GlowOffset) ? material.GetFloat(ID_GlowOffset) : 0f;
                float glowOuter = material.GetFloat(ID_GlowOuter);
                float glowPad = uniformPad + (glowOffset + glowOuter) * scaleRatioB * gradScale;
                if (glowPad > padding)
                    padding = glowPad;
            }

            if (material.IsKeywordEnabled(Keyword_Underlay))
            {
                float scaleRatioC = material.HasProperty(ID_ScaleRatio_C) ? material.GetFloat(ID_ScaleRatio_C) : 1f;
                float offsetX = material.HasProperty(ID_UnderlayOffsetX) ? Mathf.Abs(material.GetFloat(ID_UnderlayOffsetX)) : 0f;
                float offsetY = material.HasProperty(ID_UnderlayOffsetY) ? Mathf.Abs(material.GetFloat(ID_UnderlayOffsetY)) : 0f;
                float underlayDilate = material.HasProperty(ID_UnderlayDilate) ? material.GetFloat(ID_UnderlayDilate) : 0f;
                float underlaySoftness = material.HasProperty(ID_UnderlaySoftness) ? material.GetFloat(ID_UnderlaySoftness) : 0f;
                float underlayPad = uniformPad + (Mathf.Max(offsetX, offsetY) + underlayDilate + underlaySoftness) * scaleRatioC * gradScale;
                if (underlayPad > padding)
                    padding = underlayPad;
            }

            return padding + baseBorder;
        }

        public static float GetPadding(Material[] materials, bool enableExtraPadding, bool isBold)
        {
            if (materials == null || materials.Length == 0) return 0f;
            float maxPad = 0f;
            for (int i = 0; i < materials.Length; i++)
                maxPad = Mathf.Max(maxPad, GetPadding(materials[i], enableExtraPadding, isBold));
            return maxPad;
        }
    }
}
