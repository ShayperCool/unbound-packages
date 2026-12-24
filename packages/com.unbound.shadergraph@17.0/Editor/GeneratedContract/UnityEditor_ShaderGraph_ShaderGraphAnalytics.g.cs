// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.ShaderGraphAnalytics
{
    public partial class Analytic
    {
        [global::System.Serializable]
        public partial class AnalyticsData
        {
            public string nodes;
            public int node_count;
            public string asset_guid;
            public int subgraph_count;
        }
    }

}
