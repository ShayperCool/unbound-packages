using System;
using UnityEngine;

namespace Unity.Services.Core.Internal
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public class VisibilityAttribute : PropertyAttribute
    {
        public string PropertyName { get; }
        public object Value { get; }

        public VisibilityAttribute(string propertyName, object value)
        {
            PropertyName = propertyName;
            Value = value;
        }
    }
}
