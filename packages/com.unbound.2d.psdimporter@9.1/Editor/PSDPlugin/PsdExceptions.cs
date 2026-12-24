#if UNITY_EDITOR
using System;

namespace PhotoshopFile
{
    internal enum PsdColorMode
    {
        Bitmap = 0,
        Grayscale = 1,
        Indexed = 2,
        RGB = 3,
        CMYK = 4,
        Multichannel = 7,
        Duotone = 8,
        Lab = 9
    }

    internal enum ImageCompression
    {
        Raw = 0,
        Rle = 1,
        Zip = 2,
        ZipPrediction = 3
    }

    [Serializable]
    internal class PsdInvalidException : Exception
    {
        public PsdInvalidException()
        {
        }

        public PsdInvalidException(string message)
            : base(message)
        {
        }

        public PsdInvalidException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }

    [Serializable]
    internal class RleException : Exception
    {
        public RleException()
        {
        }

        public RleException(string message)
            : base(message)
        {
        }

        public RleException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
#endif
