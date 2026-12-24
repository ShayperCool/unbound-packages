// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.PropertyVariants.TrackedProperties;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public partial class TrackedMeshFilter : TrackedObject
    {
        public TrackedMeshFilter() { }

        public override bool CanTrackProperty(string propertyPath) => propertyPath == "m_Mesh";

        public override AsyncOperationHandle ApplyLocale(Locale variantLocale, Locale defaultLocale)
        {
            if (Target is MeshFilter mf && variantLocale != null)
            {
                var prop = GetTrackedProperty("m_Mesh");
                if (prop is UnityObjectProperty uop &&
                    uop.GetValue(variantLocale.Identifier, defaultLocale != null ? defaultLocale.Identifier : default, out var obj) &&
                    obj is Mesh mesh)
                {
                    mf.sharedMesh = mesh;
                }
                else if (prop is LocalizedAssetProperty lap && lap.LocalizedObject is LocalizedMesh lm && !lm.IsEmpty)
                {
                    var op = lm.LoadAssetAsync();
                    if (op.IsDone)
                    {
                        mf.sharedMesh = op.Result;
                    }
                    else
                    {
                        op.Completed += h => { if (mf != null) mf.sharedMesh = h.Result; };
                        return op;
                    }
                }
            }
            PostApplyTrackedProperties();
            return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
        }
    }
}
