using System;
using UnityEngine;

namespace UnityEngine.Animations.Rigging
{
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    internal sealed class ExpandChildrenAttribute : PropertyAttribute
    {
    }
}
