// Clean-room Editor-only OpenImageIO managed wrapper for Unbound (Apache-2.0).
// Native libOpenImageIO C-bridge binaries are not bundled; to perform EXR/OIIO disk I/O
// in Editor recording workflows, provide an upstream-built native OIIOBindings library
// linked against OpenImageIO (https://github.com/AcademySoftwareFoundation/OpenImageIO).

using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;

namespace UnityEditor.Bindings.OpenImageIO
{
    public class OiioWrapper
    {
        private const string NativeLibName = "OIIOBindings";

        [StructLayout(LayoutKind.Sequential)]
        public struct Attribute
        {
            public FixedString4096Bytes key;
            public FixedString4096Bytes value;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ImageHeader
        {
            public IntPtr data;
            public uint width;
            public uint height;
            public uint channelsCount;
            public IntPtr attributes;
            public uint attributesCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SubImagesList
        {
            public IntPtr data;
            public uint subImagesCount;
        }

        public OiioWrapper()
        {
        }

        [DllImport(NativeLibName, EntryPoint = "ReadImage", CallingConvention = CallingConvention.Cdecl)]
        private static extern SubImagesList NativeReadImage(FixedString4096Bytes filePath);

        [DllImport(NativeLibName, EntryPoint = "WriteImage", CallingConvention = CallingConvention.Cdecl)]
        private static extern unsafe int NativeWriteImage(FixedString4096Bytes filePath, uint nImages, ImageHeader* headers);

        [DllImport(NativeLibName, EntryPoint = "FreeAllocatedMemory", CallingConvention = CallingConvention.Cdecl)]
        private static extern int NativeFreeAllocatedMemory(SubImagesList list);

        public static SubImagesList ReadImage(FixedString4096Bytes filePath)
        {
            try
            {
                return NativeReadImage(filePath);
            }
            catch (DllNotFoundException ex)
            {
                throw new DllNotFoundException(
                    "com.unbound.openimageio: native OpenImageIO bridge library ('OIIOBindings') is not installed. " +
                    "Build libOIIOBindings against upstream OpenImageIO (Apache-2.0) to enable Editor EXR/OIIO disk reads.",
                    ex);
            }
        }

        public static unsafe int WriteImage(FixedString4096Bytes filePath, uint nImages, ImageHeader* headers)
        {
            try
            {
                return NativeWriteImage(filePath, nImages, headers);
            }
            catch (DllNotFoundException ex)
            {
                throw new DllNotFoundException(
                    "com.unbound.openimageio: native OpenImageIO bridge library ('OIIOBindings') is not installed. " +
                    "Build libOIIOBindings against upstream OpenImageIO (Apache-2.0) to enable Editor EXR/OIIO disk writes.",
                    ex);
            }
        }

        public static int FreeAllocatedMemory(SubImagesList list)
        {
            if (list.data == IntPtr.Zero && list.subImagesCount == 0)
                return 0;

            try
            {
                return NativeFreeAllocatedMemory(list);
            }
            catch (DllNotFoundException ex)
            {
                throw new DllNotFoundException(
                    "com.unbound.openimageio: native OpenImageIO bridge library ('OIIOBindings') is not installed.",
                    ex);
            }
        }

        public static T[] IntPtrToManagedArray<T>(IntPtr pointerToArr, uint arrayCount) where T : struct
        {
            if (arrayCount == 0)
                return Array.Empty<T>();
            if (pointerToArr == IntPtr.Zero)
                throw new ArgumentNullException(nameof(pointerToArr));

            int count = checked((int)arrayCount);
            int stride = Marshal.SizeOf<T>();
            T[] result = new T[count];
            long baseAddr = pointerToArr.ToInt64();
            for (int i = 0; i < count; i++)
            {
                result[i] = Marshal.PtrToStructure<T>(new IntPtr(baseAddr + (long)i * stride));
            }
            return result;
        }

        public static Texture2D Tex2DFromImageHeader(ImageHeader subImgHeader)
        {
            int width = checked((int)subImgHeader.width);
            int height = checked((int)subImgHeader.height);
            TextureFormat format = subImgHeader.channelsCount switch
            {
                1 => TextureFormat.RFloat,
                2 => TextureFormat.RGFloat,
                _ => TextureFormat.RGBAFloat,
            };

            Texture2D tex = new Texture2D(width, height, format, false, true);
            if (subImgHeader.data == IntPtr.Zero || width == 0 || height == 0)
                return tex;

            int pixelCount = checked(width * height);
            int srcChannels = Math.Max(1, checked((int)subImgHeader.channelsCount));
            float[] raw = IntPtrToManagedArray<float>(subImgHeader.data, checked((uint)(pixelCount * srcChannels)));
            Color[] pixels = new Color[pixelCount];
            for (int i = 0; i < pixelCount; i++)
            {
                int offset = i * srcChannels;
                float r = raw[offset];
                float g = srcChannels > 1 ? raw[offset + 1] : r;
                float b = srcChannels > 2 ? raw[offset + 2] : (srcChannels == 1 ? r : 0f);
                float a = srcChannels > 3 ? raw[offset + 3] : 1f;
                pixels[i] = new Color(r, g, b, a);
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }
    }
}
