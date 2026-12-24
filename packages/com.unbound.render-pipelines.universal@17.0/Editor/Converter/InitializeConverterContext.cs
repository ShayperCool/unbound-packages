using System.Collections.Generic;

namespace UnityEditor.Rendering.Universal
{
    public struct InitializeConverterContext
    {
        internal List<ConverterItemDescriptor> items;

        public void AddAssetToConvert(ConverterItemDescriptor desc)
        {
            if (items == null)
                items = new List<ConverterItemDescriptor>();
            items.Add(desc);
        }
    }
}
