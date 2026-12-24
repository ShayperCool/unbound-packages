// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal abstract class BrushModeMesh : BrushMode
    {
        protected OverlayRenderer overlayRenderer => tempComponent as OverlayRenderer;

        internal override void OnBrushEnter(EditableObject target, BrushSettings settings)
        {
            if (target == null || target.gameObject == null)
                return;

            DestroyTempComponent();
            var overlay = target.gameObject.AddComponent<OverlayRenderer>();
            overlay.SetMesh(target.editMesh);
            overlay.SetGradient(PrefUtility.brushGradient);
            tempComponent = overlay;
        }

        internal override void OnBrushMove(BrushTarget target, BrushSettings settings)
        {
            if (target == null || settings == null)
                return;

            float[] weights = target.GetAllWeights(settings, mirrorSettings);
            if (overlayRenderer != null)
            {
                overlayRenderer.SetMesh(target.mesh);
                overlayRenderer.SetWeights(weights, settings.normalizedStrength);
            }
        }

        internal override void OnBrushExit(EditableObject target)
        {
            DestroyTempComponent();
        }
    }
}
