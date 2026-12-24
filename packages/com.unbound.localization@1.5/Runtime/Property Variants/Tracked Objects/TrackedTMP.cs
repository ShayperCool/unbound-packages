// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using TMPro;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public partial class TrackedTmpDropdown : JsonSerializerTrackedObject
    {
        public TrackedTmpDropdown() { }

        protected override void PostApplyTrackedProperties()
        {
            if (Target is TMP_Dropdown dd)
                dd.RefreshShownValue();
        }
    }
}
