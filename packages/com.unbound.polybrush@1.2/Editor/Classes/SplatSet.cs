// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal class SplatSet
    {
        internal int vertexCount { get; private set; }
        internal Dictionary<MeshChannel, Vector4[]> attributeMap { get; private set; }

        internal SplatSet(int vertexCount, AttributeLayout[] attributes, bool prefill = true)
        {
            this.vertexCount = Mathf.Max(0, vertexCount);
            attributeMap = new Dictionary<MeshChannel, Vector4[]>();

            if (attributes == null)
                return;

            for (int i = 0; i < attributes.Length; i++)
            {
                var attr = attributes[i];
                if (attr == null)
                    continue;
                if (!attributeMap.ContainsKey(attr.channel))
                {
                    var arr = new Vector4[this.vertexCount];
                    if (prefill && attr.isBaseTexture)
                    {
                        for (int v = 0; v < this.vertexCount; v++)
                            arr[v][(int)attr.index] = attr.max;
                    }
                    attributeMap[attr.channel] = arr;
                }
            }
        }

        internal SplatSet(PolyMesh mesh, AttributeLayout[] attributes)
        {
            vertexCount = mesh != null ? mesh.vertexCount : 0;
            attributeMap = new Dictionary<MeshChannel, Vector4[]>();

            if (mesh == null || attributes == null)
                return;

            for (int i = 0; i < attributes.Length; i++)
            {
                var attr = attributes[i];
                if (attr == null || attributeMap.ContainsKey(attr.channel))
                    continue;

                var data = new Vector4[vertexCount];
                ReadChannelFromMesh(mesh, attr.channel, data);
                attributeMap[attr.channel] = data;
            }
        }

        internal SplatSet(SplatSet other)
        {
            vertexCount = other != null ? other.vertexCount : 0;
            attributeMap = new Dictionary<MeshChannel, Vector4[]>();
            if (other == null)
                return;

            foreach (var kv in other.attributeMap)
            {
                var copy = new Vector4[kv.Value.Length];
                System.Array.Copy(kv.Value, copy, kv.Value.Length);
                attributeMap[kv.Key] = copy;
            }
        }

        static void ReadChannelFromMesh(PolyMesh mesh, MeshChannel channel, Vector4[] dst)
        {
            int count = dst.Length;
            switch (channel)
            {
                case MeshChannel.Color:
                    if (mesh.colors != null && mesh.colors.Length == count)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            Color c = mesh.colors[i];
                            dst[i] = new Vector4(c.r, c.g, c.b, c.a);
                        }
                    }
                    break;
                case MeshChannel.Tangent:
                    if (mesh.tangents != null && mesh.tangents.Length == count)
                    {
                        for (int i = 0; i < count; i++)
                            dst[i] = mesh.tangents[i];
                    }
                    break;
                case MeshChannel.UV0:
                case MeshChannel.UV2:
                case MeshChannel.UV3:
                case MeshChannel.UV4:
                    int uvIdx = MeshChannelUtility.UVChannelToIndex(channel);
                    var uvs = mesh.GetUVs(uvIdx);
                    if (uvs != null && uvs.Count == count)
                    {
                        for (int i = 0; i < count; i++)
                            dst[i] = uvs[i];
                    }
                    break;
            }
        }

        internal void LerpWeights(SplatSet lhs, SplatWeight target, float strength, float[] weights)
        {
            if (lhs == null || target == null || weights == null)
                return;

            int len = Mathf.Min(vertexCount, weights.Length);
            foreach (var kv in attributeMap)
            {
                MeshChannel ch = kv.Key;
                Vector4[] dst = kv.Value;
                if (!lhs.attributeMap.TryGetValue(ch, out Vector4[] src))
                    continue;
                Vector4 goal = target[ch];

                for (int i = 0; i < len; i++)
                {
                    float w = weights[i] * strength;
                    if (w > 0.0001f)
                        dst[i] = Vector4.Lerp(src[i], goal, Mathf.Clamp01(w));
                    else
                        dst[i] = src[i];
                }
            }
        }

        internal void Apply(PolyMesh mesh)
        {
            if (mesh == null)
                return;

            foreach (var kv in attributeMap)
            {
                MeshChannel ch = kv.Key;
                Vector4[] data = kv.Value;
                int count = data.Length;

                switch (ch)
                {
                    case MeshChannel.Color:
                        if (mesh.colors == null || mesh.colors.Length != count)
                            mesh.colors = new Color[count];
                        for (int i = 0; i < count; i++)
                        {
                            Vector4 v = data[i];
                            mesh.colors[i] = new Color(v.x, v.y, v.z, v.w);
                        }
                        break;
                    case MeshChannel.Tangent:
                        if (mesh.tangents == null || mesh.tangents.Length != count)
                            mesh.tangents = new Vector4[count];
                        System.Array.Copy(data, mesh.tangents, count);
                        break;
                    case MeshChannel.UV0:
                    case MeshChannel.UV2:
                    case MeshChannel.UV3:
                    case MeshChannel.UV4:
                        int uvIdx = MeshChannelUtility.UVChannelToIndex(ch);
                        var list = mesh.GetUVs(uvIdx);
                        if (list == null)
                        {
                            list = new List<Vector4>(count);
                            mesh.SetUVs(uvIdx, list);
                        }
                        list.Clear();
                        for (int i = 0; i < count; i++)
                            list.Add(data[i]);
                        break;
                }
            }
        }
    }
}
