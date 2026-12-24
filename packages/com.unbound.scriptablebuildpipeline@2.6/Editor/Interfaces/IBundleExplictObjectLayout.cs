using System.Collections.Generic;
using UnityEditor.Build.Content;

namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IBundleExplictObjectLayout : IContextObject
    {
        Dictionary<ObjectIdentifier, string> ExplicitObjectLocation { get; }
    }
}
