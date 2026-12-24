// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace Unity.AI.Navigation.Editor.Converter
{
    internal class RunItemContext
    {
        public ConverterItemInfo item { get; }
        public bool didFail { get; set; }
        public string info { get; set; }

        public RunItemContext(ConverterItemInfo item)
        {
            this.item = item;
        }
    }
}
