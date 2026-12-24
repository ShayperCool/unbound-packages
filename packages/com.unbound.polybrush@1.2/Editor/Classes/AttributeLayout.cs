// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    [Serializable]
    internal class AttributeLayout : IEquatable<AttributeLayout>
    {
        internal const int NoMask = -1;
        internal const int DefaultMask = 0;

        internal static readonly Vector2 NormalizedRange = new Vector2(0f, 1f);

        [SerializeField]
        internal bool isBaseTexture = false;

        [SerializeField]
        internal MeshChannel channel = MeshChannel.Color;

        [SerializeField]
        internal ComponentIndex index = ComponentIndex.R;

        [SerializeField]
        internal Vector2 range = new Vector2(0f, 1f);

        [SerializeField]
        internal string propertyTarget = string.Empty;

        [SerializeField]
        internal int mask = DefaultMask;

        [NonSerialized]
        internal Texture2D previewTexture;

        internal float min
        {
            get => range.x;
            set => range.x = value;
        }

        internal float max
        {
            get => range.y;
            set => range.y = value;
        }

        internal AttributeLayout()
        {
        }

        internal AttributeLayout(MeshChannel channel, ComponentIndex index)
            : this(channel, index, NormalizedRange, DefaultMask)
        {
        }

        internal AttributeLayout(MeshChannel channel, ComponentIndex index, Vector2 range, int mask)
        {
            this.channel = channel;
            this.index = index;
            this.range = range;
            this.mask = mask;
        }

        internal AttributeLayout(MeshChannel channel, ComponentIndex index, Vector2 range, int mask, string propertyTarget, Texture2D previewTexture = null)
        {
            this.channel = channel;
            this.index = index;
            this.range = range;
            this.mask = mask;
            this.propertyTarget = propertyTarget ?? string.Empty;
            this.previewTexture = previewTexture;
        }

        public bool Equals(AttributeLayout other)
        {
            if (other == null)
                return false;
            return isBaseTexture == other.isBaseTexture &&
                   channel == other.channel &&
                   index == other.index &&
                   range == other.range &&
                   mask == other.mask &&
                   string.Equals(propertyTarget, other.propertyTarget, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is AttributeLayout other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)channel;
                hash = (hash * 397) ^ (int)index;
                hash = (hash * 397) ^ mask;
                hash = (hash * 397) ^ (propertyTarget != null ? propertyTarget.GetHashCode() : 0);
                return hash;
            }
        }

        public override string ToString()
        {
            return $"{propertyTarget}: {channel}.{index} [{range.x}, {range.y}] (mask={mask}, base={isBaseTexture})";
        }
    }

    internal class AttributeLayoutContainer : ScriptableObject, IEquatable<AttributeLayoutContainer>
    {
        [SerializeField]
        internal string shaderPath = string.Empty;

        [SerializeField]
        internal AttributeLayout[] attributes = Array.Empty<AttributeLayout>();

        internal static AttributeLayoutContainer Create(Shader shader, AttributeLayout[] attributes)
        {
            var container = CreateInstance<AttributeLayoutContainer>();
            container.shaderPath = shader != null ? shader.name : string.Empty;
            container.attributes = attributes ?? Array.Empty<AttributeLayout>();
            return container;
        }

        public bool Equals(AttributeLayoutContainer other)
        {
            if (other == null)
                return false;
            if (!string.Equals(shaderPath, other.shaderPath, StringComparison.Ordinal))
                return false;
            if (attributes == null && other.attributes == null)
                return true;
            if (attributes == null || other.attributes == null || attributes.Length != other.attributes.Length)
                return false;
            for (int i = 0; i < attributes.Length; i++)
            {
                if (!Equals(attributes[i], other.attributes[i]))
                    return false;
            }
            return true;
        }
    }
}
