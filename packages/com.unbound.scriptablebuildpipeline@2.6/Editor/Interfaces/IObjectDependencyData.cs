using System.Collections.Generic;
using UnityEditor.Build.Content;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IObjectDependencyData : IContextObject
    {
        Dictionary<ObjectIdentifier, List<ObjectIdentifier>> ObjectDependencyMap { get; }
    }
}
