#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public static partial class FileUtils
    {
        public static void EnsureDirectoryExist(System.String filePath) {  }
        public static System.Collections.IEnumerator LoadFromFileAsync<T>(System.String filePath, System.Action<T> onComplete, System.Int32 bytesPerStep = 1048576) { return default; }
        public static System.String LoadFromFile(System.String filePath) { return default; }
        public static System.Collections.IEnumerator SaveToFileAsync(System.String serializedData, System.String filePath, System.Action<System.Boolean> onComplete = null, System.Int32 bytesPerStep = 1048576) { return default; }
        public static void SaveToFile(System.String filePath, System.String data) {  }
    }
}
