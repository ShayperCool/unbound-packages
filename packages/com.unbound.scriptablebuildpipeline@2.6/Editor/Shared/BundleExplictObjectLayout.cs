using System;
using System.Collections.Generic;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline
{
    [Serializable]
    public class BundleExplictObjectLayout : IBundleExplictObjectLayout
    {
        public Dictionary<ObjectIdentifier, string> ExplicitObjectLocation { get; set; }

        public BundleExplictObjectLayout()
        {
            ExplicitObjectLocation = new Dictionary<ObjectIdentifier, string>();
        }
    }
}
