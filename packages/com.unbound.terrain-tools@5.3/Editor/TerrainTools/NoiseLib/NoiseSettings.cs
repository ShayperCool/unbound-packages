using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    internal class NoiseSettings : ScriptableObject
    {
        [Serializable]
        public class NoiseTransformSettings
        {
            public Vector3 translation = Vector3.zero;
            public Vector3 scale = Vector3.one;
            public Vector3 rotation = Vector3.zero;
            public bool flipScaleX;
            public bool flipScaleY;
            public bool flipScaleZ;

            public Matrix4x4 trs
            {
                get
                {
                    Vector3 s = new Vector3(
                        flipScaleX ? -scale.x : scale.x,
                        flipScaleY ? -scale.y : scale.y,
                        flipScaleZ ? -scale.z : scale.z);
                    return Matrix4x4.TRS(translation, Quaternion.Euler(rotation), s);
                }
            }
        }

        [Serializable]
        public class NoiseDomainSettings
        {
            public string noiseTypeName = "Perlin";
            public string fractalTypeName = "Fbm";
            public string noiseTypeParams = string.Empty;
            public string fractalTypeParams = string.Empty;
        }

        public NoiseTransformSettings transformSettings = new NoiseTransformSettings();
        public NoiseDomainSettings domainSettings = new NoiseDomainSettings();
        public bool useTextureForPositions;
        public Texture positionTexture;

        private static readonly int s_NoiseTranslationId = Shader.PropertyToID("_NoiseTranslation");
        private static readonly int s_NoiseScaleId = Shader.PropertyToID("_NoiseScale");
        private static readonly int s_NoiseRotationId = Shader.PropertyToID("_NoiseRotation");
        private static readonly int s_NoiseTransformId = Shader.PropertyToID("_NoiseTransform");
        private static readonly int s_NoiseTexId = Shader.PropertyToID("_NoiseTex");

        public void SetupMaterial(Material mat)
        {
            if (mat == null)
                return;

            NoiseTransformSettings tr = transformSettings ?? new NoiseTransformSettings();
            mat.SetVector(s_NoiseTranslationId, tr.translation);
            mat.SetVector(s_NoiseScaleId, tr.scale);
            mat.SetVector(s_NoiseRotationId, tr.rotation);
            mat.SetMatrix(s_NoiseTransformId, tr.trs);

            Utility.SetMaterialKeyword(mat, "USE_NOISE_TEXTURE", useTextureForPositions && positionTexture != null);
            if (useTextureForPositions && positionTexture != null)
            {
                mat.SetTexture(s_NoiseTexId, positionTexture);
            }

            string fName = domainSettings != null ? domainSettings.fractalTypeName : "None";
            string fParams = domainSettings != null ? domainSettings.fractalTypeParams : string.Empty;
            if (fName == "Fbm")
                FbmFractalType.instance.SetupMaterial(mat, fParams);
            else if (fName == "Strata")
                StrataFractalType.instance.SetupMaterial(mat, fParams);
        }
    }
}
