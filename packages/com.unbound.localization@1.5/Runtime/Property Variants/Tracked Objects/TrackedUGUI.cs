// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.UI;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public partial class TrackedLayoutGroup : JsonSerializerTrackedObject
    {
        public TrackedLayoutGroup() { }

        protected override void PostApplyTrackedProperties()
        {
            if (Target is LayoutGroup lg && lg.transform is RectTransform rt)
                LayoutRebuilder.MarkLayoutForRebuild(rt);
        }
    }
}
