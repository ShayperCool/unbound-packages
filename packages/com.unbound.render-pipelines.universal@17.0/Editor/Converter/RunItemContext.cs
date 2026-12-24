namespace UnityEditor.Rendering.Universal
{
    public struct RunItemContext
    {
        public ConverterItemInfo item { get; }
        public bool didFail { get; set; }
        public string info { get; set; }
        public bool hasConverted { get; set; }

        public RunItemContext(ConverterItemInfo item)
        {
            this.item = item;
            didFail = false;
            info = string.Empty;
            hasConverted = false;
        }
    }
}
