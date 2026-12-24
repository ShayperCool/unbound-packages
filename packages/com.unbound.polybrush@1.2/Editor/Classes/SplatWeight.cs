// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal class SplatWeight
    {
        internal Dictionary<MeshChannel, Vector4> values;

        internal SplatWeight(Dictionary<MeshChannel, Vector4> map)
        {
            values = map ?? new Dictionary<MeshChannel, Vector4>();
        }

        internal SplatWeight(AttributeLayout[] attributes)
        {
            values = new Dictionary<MeshChannel, Vector4>();
            if (attributes == null)
                return;

            for (int i = 0; i < attributes.Length; i++)
            {
                var attr = attributes[i];
                if (attr == null)
                    continue;
                if (!values.ContainsKey(attr.channel))
                    values[attr.channel] = Vector4.zero;
            }
        }

        internal static Dictionary<MeshChannel, Vector4> GetChannelMap(AttributeLayout[] attributes)
        {
            var map = new Dictionary<MeshChannel, Vector4>();
            if (attributes == null)
                return map;

            for (int i = 0; i < attributes.Length; i++)
            {
                var attr = attributes[i];
                if (attr != null && !map.ContainsKey(attr.channel))
                    map[attr.channel] = Vector4.zero;
            }
            return map;
        }

        internal Vector4 this[MeshChannel channel]
        {
            get => values.TryGetValue(channel, out Vector4 v) ? v : Vector4.zero;
            set => values[channel] = value;
        }

        internal float this[AttributeLayout attribute]
        {
            get
            {
                if (attribute == null || !values.TryGetValue(attribute.channel, out Vector4 vec))
                    return 0f;
                return vec[(int)attribute.index];
            }
            set
            {
                if (attribute == null)
                    return;
                values.TryGetValue(attribute.channel, out Vector4 vec);
                vec[(int)attribute.index] = Mathf.Clamp(value, attribute.min, attribute.max);
                values[attribute.channel] = vec;
            }
        }

        internal void SetAttributeValue(AttributeLayout attribute, float weight, AttributeLayout[] allAttributes)
        {
            if (attribute == null)
                return;

            if (attribute.mask != AttributeLayout.NoMask && allAttributes != null)
            {
                for (int i = 0; i < allAttributes.Length; i++)
                {
                    var other = allAttributes[i];
                    if (other == null || other.mask != attribute.mask)
                        continue;
                    this[other] = other == attribute ? weight : other.min;
                }
            }
            else
            {
                this[attribute] = weight;
            }
        }

        internal void NormalizeMask(AttributeLayout[] attributes, int mask)
        {
            if (attributes == null || mask == AttributeLayout.NoMask)
                return;

            float sum = 0f;
            for (int i = 0; i < attributes.Length; i++)
            {
                var attr = attributes[i];
                if (attr != null && attr.mask == mask)
                    sum += Mathf.Max(0f, this[attr]);
            }

            if (sum <= 1e-6f)
                return;

            float inv = 1f / sum;
            for (int i = 0; i < attributes.Length; i++)
            {
                var attr = attributes[i];
                if (attr != null && attr.mask == mask)
                    this[attr] = Mathf.Max(0f, this[attr]) * inv;
            }
        }

        internal SplatWeight Copy()
        {
            var copy = new Dictionary<MeshChannel, Vector4>(values.Count);
            foreach (var kv in values)
                copy[kv.Key] = kv.Value;
            return new SplatWeight(copy);
        }

        internal void Lerp(SplatWeight lhs, SplatWeight rhs, float alpha)
        {
            float t = Mathf.Clamp01(alpha);
            foreach (var kv in rhs.values)
            {
                Vector4 a = lhs.values.TryGetValue(kv.Key, out Vector4 lv) ? lv : Vector4.zero;
                values[kv.Key] = Vector4.Lerp(a, kv.Value, t);
            }
        }
    }
}
