#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.SerializableAttribute]
    public partial class JsonReport
    {
        [System.SerializableAttribute]
        internal partial class ListWrapper
        {
        }

        [System.SerializableAttribute]
        internal partial class StringWrapper
        {
            [UnityEngine.SerializeField]
            internal System.String Value;
        }

        public System.String Data;
        public System.String Summary;
        public JsonReport(System.String summary, System.String data) {  }
        public static void SaveJsonReport(System.Type reporter, System.String summary, System.Object data) {  }
        public static void SaveJsonReport(System.Type reporter, System.String filename, System.String summary, System.Object data) {  }
    }
}
