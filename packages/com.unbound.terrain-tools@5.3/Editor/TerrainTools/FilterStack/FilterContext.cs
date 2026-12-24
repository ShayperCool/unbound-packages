using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools
{
    public class FilterContext : IDisposable
    {
        public static class Keywords
        {
            public static readonly string Heightmap = "_Heightmap";
            public static readonly string Splatmap = "_Splatmap";
            public static readonly string TerrainScale = "_TerrainScale";
        }

        private bool m_Disposed;

        public GraphicsFormat targetFormat { get; }
        public Vector3 brushPos { get; }
        public float brushSize { get; }
        public float brushRotation { get; }
        public RTHandleCollection rtHandleCollection { get; }
        public Dictionary<string, float> floatProperties { get; }
        public Dictionary<string, int> intProperties { get; }
        public Dictionary<string, Vector4> vectorProperties { get; }
        public TerrainLayer[] diffuseTextures { get; internal set; }

        public FilterContext(GraphicsFormat targetFormat, Vector3 brushPos, float brushSize, float brushRotation)
        {
            this.targetFormat = targetFormat;
            this.brushPos = brushPos;
            this.brushSize = brushSize;
            this.brushRotation = brushRotation;
            rtHandleCollection = new RTHandleCollection();
            floatProperties = new Dictionary<string, float>();
            intProperties = new Dictionary<string, int>();
            vectorProperties = new Dictionary<string, Vector4>();
        }

        public void ReleaseRTHandles()
        {
            rtHandleCollection?.ReleaseRTHandles();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        public virtual void Dispose(bool dispose)
        {
            if (m_Disposed)
                return;

            m_Disposed = true;
            if (dispose)
            {
                rtHandleCollection?.Dispose();
                floatProperties?.Clear();
                intProperties?.Clear();
                vectorProperties?.Clear();
            }
        }
    }
}
