using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    sealed class TextureLerper
    {
        static TextureLerper s_Instance;
        internal static TextureLerper instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new TextureLerper();
                return s_Instance;
            }
        }

        CommandBuffer m_Command;
        PropertySheetFactory m_PropertySheets;
        PostProcessResources m_Resources;

        readonly List<RenderTexture> m_Recycled;
        readonly List<RenderTexture> m_Actives;

        TextureLerper()
        {
            m_Recycled = new List<RenderTexture>();
            m_Actives = new List<RenderTexture>();
        }

        internal void BeginFrame(PostProcessRenderContext context)
        {
            m_Command = context.command;
            m_PropertySheets = context.propertySheets;
            m_Resources = context.resources;
        }

        internal void EndFrame()
        {
            for (int i = 0; i < m_Recycled.Count; i++)
                RuntimeUtilities.Destroy(m_Recycled[i]);
            m_Recycled.Clear();

            for (int i = 0; i < m_Actives.Count; i++)
                m_Recycled.Add(m_Actives[i]);
            m_Actives.Clear();
        }

        RenderTexture Get(RenderTextureFormat format, int w, int h, int d = 1, bool enableRandomWrite = false, bool force3D = false)
        {
            RenderTexture rt = null;
            for (int i = 0; i < m_Recycled.Count; i++)
            {
                var entry = m_Recycled[i];
                if (entry != null && entry.width == w && entry.height == h && entry.volumeDepth == d && entry.format == format && entry.enableRandomWrite == enableRandomWrite)
                {
                    rt = entry;
                    m_Recycled.RemoveAt(i);
                    break;
                }
            }

            if (rt == null)
            {
                var dimension = (d > 1 || force3D) ? TextureDimension.Tex3D : TextureDimension.Tex2D;
                rt = new RenderTexture(w, h, 0, format)
                {
                    dimension = dimension,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 0,
                    volumeDepth = d,
                    enableRandomWrite = enableRandomWrite,
                    hideFlags = HideFlags.DontSave
                };
                rt.Create();
            }

            m_Actives.Add(rt);
            return rt;
        }

        internal Texture Lerp(Texture from, Texture to, float t)
        {
            if (from == to)
                return from;
            if (t <= 0f)
                return from;
            if (t >= 1f)
                return to;

            if (m_Command == null || m_PropertySheets == null || m_Resources == null || m_Resources.shaders == null)
                return t > 0.5f ? to : from;

            bool is3D = (from is Texture3D) || (from is RenderTexture rtf && rtf.volumeDepth > 1);
            if (is3D)
            {
                if (!SystemInfo.supportsComputeShaders || m_Resources.computeShaders == null || m_Resources.computeShaders.texture3dLerp == null)
                    return t > 0.5f ? to : from;

                int size = from.width;
                var rt = Get(RenderTextureFormat.ARGBHalf, size, size, size, true, true);
                var compute = m_Resources.computeShaders.texture3dLerp;
                int kernel = compute.FindKernel("KTexture3DLerp");
                m_Command.SetComputeVectorParam(compute, ShaderIDs.Params, new Vector4(t, size, 0f, 0f));
                m_Command.SetComputeTextureParam(compute, kernel, "_Output", rt);
                m_Command.SetComputeTextureParam(compute, kernel, "_From", from);
                m_Command.SetComputeTextureParam(compute, kernel, "_To", to);
                int groups = Mathf.CeilToInt(size / 4f);
                m_Command.DispatchCompute(compute, kernel, groups, groups, groups);
                return rt;
            }
            else
            {
                if (m_Resources.shaders.texture2dLerp == null)
                    return t > 0.5f ? to : from;
                var format = TextureFormatUtilities.GetUncompressedRenderTextureFormat(to);
                var rt = Get(format, to.width, to.height);
                var sheet = m_PropertySheets.Get(m_Resources.shaders.texture2dLerp);
                sheet.properties.SetTexture(ShaderIDs.To, to);
                sheet.properties.SetFloat(ShaderIDs.Interp, t);
                m_Command.BlitFullscreenTriangle(from, rt, sheet, 0);
                return rt;
            }
        }

        internal Texture Lerp(Texture from, Color to, float t)
        {
            if (t <= 0f)
                return from;
            if (m_Command == null || m_PropertySheets == null || m_Resources == null || m_Resources.shaders == null || m_Resources.shaders.texture2dLerp == null)
                return from;

            var format = TextureFormatUtilities.GetUncompressedRenderTextureFormat(from);
            var rt = Get(format, from.width, from.height);
            var sheet = m_PropertySheets.Get(m_Resources.shaders.texture2dLerp);
            sheet.properties.SetVector(ShaderIDs.TargetColor, new Vector4(to.r, to.g, to.b, to.a));
            sheet.properties.SetFloat(ShaderIDs.Interp, t);
            m_Command.BlitFullscreenTriangle(from, rt, sheet, 1);
            return rt;
        }

        internal void Clear()
        {
            for (int i = 0; i < m_Actives.Count; i++)
                RuntimeUtilities.Destroy(m_Actives[i]);
            for (int i = 0; i < m_Recycled.Count; i++)
                RuntimeUtilities.Destroy(m_Recycled[i]);
            m_Actives.Clear();
            m_Recycled.Clear();
        }
    }
}
