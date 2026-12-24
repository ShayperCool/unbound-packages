using System;
using System.IO;
using System.IO.Compression;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public class FileCompressor
    {
        public FileCompressor()
        {
        }

        public static bool Compress(string directoryPath, string archiveFilePath)
        {
            if (string.IsNullOrEmpty(directoryPath) || string.IsNullOrEmpty(archiveFilePath))
                return false;
            if (!Directory.Exists(directoryPath))
                return false;

            try
            {
                string parent = Path.GetDirectoryName(archiveFilePath);
                if (!string.IsNullOrEmpty(parent))
                    Directory.CreateDirectory(parent);

                if (File.Exists(archiveFilePath))
                    File.Delete(archiveFilePath);

                ZipFile.CreateFromDirectory(directoryPath, archiveFilePath, CompressionLevel.Optimal, includeBaseDirectory: false);
                return File.Exists(archiveFilePath);
            }
            catch (Exception ex)
            {
                BuildLogger.LogError($"FileCompressor.Compress failed: {ex.Message}");
                return false;
            }
        }

        public static bool Decompress(string archiveFilePath, string directoryPath)
        {
            if (string.IsNullOrEmpty(archiveFilePath) || string.IsNullOrEmpty(directoryPath))
                return false;
            if (!File.Exists(archiveFilePath))
                return false;

            try
            {
                Directory.CreateDirectory(directoryPath);
                ZipFile.ExtractToDirectory(archiveFilePath, directoryPath, overwriteFiles: true);
                return true;
            }
            catch (Exception ex)
            {
                BuildLogger.LogError($"FileCompressor.Decompress failed: {ex.Message}");
                return false;
            }
        }
    }
}
