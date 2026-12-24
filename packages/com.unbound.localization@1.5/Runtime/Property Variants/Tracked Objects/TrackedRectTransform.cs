// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public partial class TrackedRectTransform : TrackedTransform
    {
        public TrackedRectTransform() { }

        protected override void AddPropertyHandlers(Dictionary<string, Action<float>> handlers)
        {
            base.AddPropertyHandlers(handlers);
            if (handlers == null)
                return;
            handlers["m_AnchoredPosition.x"] = v => { if (Target is RectTransform r) { var p = r.anchoredPosition; p.x = v; r.anchoredPosition = p; } };
            handlers["m_AnchoredPosition.y"] = v => { if (Target is RectTransform r) { var p = r.anchoredPosition; p.y = v; r.anchoredPosition = p; } };
            handlers["m_SizeDelta.x"] = v => { if (Target is RectTransform r) { var s = r.sizeDelta; s.x = v; r.sizeDelta = s; } };
            handlers["m_SizeDelta.y"] = v => { if (Target is RectTransform r) { var s = r.sizeDelta; s.y = v; r.sizeDelta = s; } };
            handlers["m_AnchorMin.x"] = v => { if (Target is RectTransform r) { var a = r.anchorMin; a.x = v; r.anchorMin = a; } };
            handlers["m_AnchorMin.y"] = v => { if (Target is RectTransform r) { var a = r.anchorMin; a.y = v; r.anchorMin = a; } };
            handlers["m_AnchorMax.x"] = v => { if (Target is RectTransform r) { var a = r.anchorMax; a.x = v; r.anchorMax = a; } };
            handlers["m_AnchorMax.y"] = v => { if (Target is RectTransform r) { var a = r.anchorMax; a.y = v; r.anchorMax = a; } };
            handlers["m_Pivot.x"] = v => { if (Target is RectTransform r) { var p = r.pivot; p.x = v; r.pivot = p; } };
            handlers["m_Pivot.y"] = v => { if (Target is RectTransform r) { var p = r.pivot; p.y = v; r.pivot = p; } };
        }

        public override AsyncOperationHandle ApplyLocale(Locale variantLocale, Locale defaultLocale)
        {
            return base.ApplyLocale(variantLocale, defaultLocale);
        }
    }
}
