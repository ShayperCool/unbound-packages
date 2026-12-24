// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.AI.Navigation
{
    public partial class NavMeshLink
    {
        [Obsolete("costOverride has been deprecated. Use costModifier instead. (UnityUpgradable) -> costModifier")]
        public float costOverride
        {
            get => costModifier;
            set => costModifier = value;
        }

        [Obsolete("biDirectional has been deprecated. Use bidirectional instead. (UnityUpgradable) -> bidirectional")]
        public bool biDirectional
        {
            get => bidirectional;
            set => bidirectional = value;
        }

        [Obsolete("autoUpdatePositions has been deprecated. Use autoUpdate instead. (UnityUpgradable) -> autoUpdate")]
        public bool autoUpdatePositions
        {
            get => autoUpdate;
            set => autoUpdate = value;
        }

        [Obsolete("UpdatePositions() has been deprecated. Use UpdateLink() instead. (UnityUpgradable) -> UpdateLink(*)")]
        public void UpdatePositions()
        {
            UpdateLink();
        }
    }
}
