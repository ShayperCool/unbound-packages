using System;
using System.Collections.Generic;
using UnityEditor.Graphing;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    public class SubGraphAsset : ScriptableObject, ISerializationCallbackReceiver
    {
        public bool isValid;
        public long processedAt;
        public string functionName;
        public string inputStructName;
        public string hlslName;
        public string assetGuid;
        public ShaderGraphRequirements requirements;
        public string path;
        public string documentationPath;
        public List<FunctionPair> functions = new List<FunctionPair>();
        public IncludeCollection includes = new IncludeCollection();
        public List<string> vtFeedbackVariables = new List<string>();
        [HideInInspector, SerializeField] private SerializationHelper.JSONSerializedElement m_SerializedSubGraphData;
        public List<string> children = new List<string>();
        public List<string> descendents = new List<string>();
        public List<SlotCapability> inputCapabilities = new List<SlotCapability>();
        public List<SlotCapability> outputCapabilities = new List<SlotCapability>();
        public List<SlotDependencyPair> slotDependencies = new List<SlotDependencyPair>();
        public GraphPrecision subGraphGraphPrecision;
        public GraphPrecision outputGraphPrecision;
        public PreviewMode previewMode;

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }
}
