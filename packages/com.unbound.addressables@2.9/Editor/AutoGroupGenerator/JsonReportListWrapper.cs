#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public partial class JsonReport
    {
        [System.Serializable]
        internal partial class ListWrapper<T>
        {
            [UnityEngine.SerializeField]
            internal System.Collections.Generic.List<T> items;
        }
    }
}
