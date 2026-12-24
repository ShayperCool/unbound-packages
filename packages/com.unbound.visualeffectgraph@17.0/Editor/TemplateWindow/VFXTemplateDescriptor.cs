using System;
using UnityEngine;

namespace UnityEditor.VFX
{
    public interface IVFXTemplateDescriptor
    {
        string header { get; }
    }

    [Serializable]
    public struct VFXTemplateDescriptor : IVFXTemplateDescriptor
    {
        [NonSerialized]
        public string assetGuid;

        public string category;
        public string description;
        public Texture2D icon;
        public string name;

        [NonSerialized]
        public int order;

        public Texture2D thumbnail;

        public string header => name;
    }
}
