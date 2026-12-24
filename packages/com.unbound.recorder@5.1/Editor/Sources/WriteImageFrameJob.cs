// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.IO;
using Unity.Collections;
using Unity.Jobs;

namespace UnityEditor.Recorder.FileFormats
{
    /// <summary>
    /// Helper struct representing an image write payload for disk export.
    /// </summary>
    internal struct WriteImageFrameJob
    {
        public string FilePath;
        public byte[] EncodedBytes;

        public void Execute()
        {
            if (string.IsNullOrEmpty(FilePath) || EncodedBytes == null || EncodedBytes.Length == 0)
                return;

            string dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(FilePath, EncodedBytes);
        }
    }
}
