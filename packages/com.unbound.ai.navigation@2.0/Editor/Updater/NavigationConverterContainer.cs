// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using Unity.AI.Navigation.Editor.Converter;

namespace Unity.AI.Navigation.Updater
{
    internal sealed class NavigationConverterContainer : SystemConverterContainer
    {
        public override string name => "Navigation Updater";
        public override string info => "Converts legacy navigation scenes and OffMeshLink components to AI Navigation 2.0 components.";
    }
}
