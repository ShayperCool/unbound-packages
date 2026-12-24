using System;
using UnityEngine;

namespace UnityEditor.Rendering.PostProcessing
{
    public sealed class SerializedParameterOverride
    {
        public SerializedProperty overrideState { get; private set; }
        public SerializedProperty value { get; private set; }
        public Attribute[] attributes { get; private set; }

        internal SerializedProperty baseProperty;

        public string displayName => baseProperty != null ? baseProperty.displayName : string.Empty;

        internal SerializedParameterOverride(SerializedProperty property, Attribute[] attributes)
        {
            baseProperty = property.Copy();
            var localCopy = baseProperty.Copy();
            localCopy.Next(true);
            overrideState = localCopy.Copy();
            localCopy.Next(false);
            value = localCopy.Copy();
            this.attributes = attributes ?? Array.Empty<Attribute>();
        }

        public T GetAttribute<T>() where T : Attribute
        {
            if (attributes == null)
                return null;
            for (int i = 0; i < attributes.Length; i++)
            {
                if (attributes[i] is T typed)
                    return typed;
            }
            return null;
        }
    }
}
