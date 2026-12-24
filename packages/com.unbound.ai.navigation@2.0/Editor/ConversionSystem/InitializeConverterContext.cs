// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;

namespace Unity.AI.Navigation.Editor.Converter
{
    internal class InitializeConverterContext
    {
        internal List<ConverterItemDescriptor> items { get; } = new List<ConverterItemDescriptor>();

        public void AddAssetToConvert(ConverterItemDescriptor item)
        {
            items.Add(item);
        }
    }
}
