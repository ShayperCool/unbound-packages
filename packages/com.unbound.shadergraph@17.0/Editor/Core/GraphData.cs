using System;
using System.Collections.Generic;
using UnityEditor.Graphing;
using UnityEditor.Graphing.Util;
using UnityEditor.Rendering;
using UnityEditor.ShaderGraph.Internal;
using UnityEditor.ShaderGraph.Serialization;
using UnityEngine;

namespace UnityEditor.ShaderGraph
{
    [Serializable]
    [FormerName("UnityEditor.ShaderGraph.MaterialGraph")]
    public class GraphData : JsonObject, ISerializationCallbackReceiver
    {
        public delegate void SaveGraphDelegate(Shader shader, object context);

        [Serializable]
        internal class OldGraphDataReadConcretePrecision
        {
            [SerializeField] public ConcretePrecision m_ConcretePrecision = ConcretePrecision.Single;
        }

        public static SaveGraphDelegate onSaveGraph;

        [SerializeField] private List<JsonData<AbstractShaderProperty>> m_Properties = new List<JsonData<AbstractShaderProperty>>();
        [SerializeField] private List<JsonData<ShaderKeyword>> m_Keywords = new List<JsonData<ShaderKeyword>>();
        [SerializeField] private List<JsonData<ShaderDropdown>> m_Dropdowns = new List<JsonData<ShaderDropdown>>();
        [SerializeField] private List<JsonData<CategoryData>> m_CategoryData = new List<JsonData<CategoryData>>();
        [SerializeField] private List<JsonData<AbstractMaterialNode>> m_Nodes = new List<JsonData<AbstractMaterialNode>>();
        [SerializeField] private List<JsonData<GroupData>> m_GroupDatas = new List<JsonData<GroupData>>();
        [SerializeField] private List<JsonData<StickyNoteData>> m_StickyNoteDatas = new List<JsonData<StickyNoteData>>();
        [SerializeField] private List<Edge> m_Edges = new List<Edge>();
        [SerializeField] private ContextData m_VertexContext = new ContextData();
        [SerializeField] private ContextData m_FragmentContext = new ContextData();
        [SerializeField] private InspectorPreviewData m_PreviewData = new InspectorPreviewData();
        [SerializeField] private string m_Path = "Shader Graphs";
        [SerializeField] private GraphPrecision m_GraphPrecision = GraphPrecision.Single;
        [SerializeField] private PreviewMode m_PreviewMode = PreviewMode.Preview3D;
        [SerializeField] private JsonRef<AbstractMaterialNode> m_OutputNode;
        [SerializeField] internal List<JsonData<AbstractShaderGraphDataExtension>> m_SubDatas = new List<JsonData<AbstractShaderGraphDataExtension>>();
        [SerializeField] internal List<JsonData<Target>> m_ActiveTargets = new List<JsonData<Target>>();

        [NonSerialized] private readonly List<Target> m_AllPotentialTargets = new List<Target>();
        [NonSerialized] private readonly List<Target> m_UnsupportedTargets = new List<Target>();
        [NonSerialized] private readonly List<BlockFieldDescriptor> m_BlockFieldDescriptors = new List<BlockFieldDescriptor>();
        [NonSerialized] private readonly List<CategoryData> m_AddedCategories = new List<CategoryData>();
        [NonSerialized] private readonly List<CategoryData> m_RemovedCategories = new List<CategoryData>();
        [NonSerialized] private readonly List<CategoryData> m_MovedCategories = new List<CategoryData>();
        [NonSerialized] private readonly List<IEdge> m_AddedEdges = new List<IEdge>();
        [NonSerialized] private readonly List<IEdge> m_RemovedEdges = new List<IEdge>();
        [NonSerialized] private readonly List<GroupData> m_AddedGroups = new List<GroupData>();
        [NonSerialized] private readonly List<GroupData> m_RemovedGroups = new List<GroupData>();
        [NonSerialized] private readonly List<GroupData> m_PastedGroups = new List<GroupData>();
        [NonSerialized] private readonly List<ShaderInput> m_AddedInputs = new List<ShaderInput>();
        [NonSerialized] private readonly List<ShaderInput> m_RemovedInputs = new List<ShaderInput>();
        [NonSerialized] private readonly List<ShaderInput> m_MovedInputs = new List<ShaderInput>();
        [NonSerialized] private readonly List<AbstractMaterialNode> m_AddedNodes = new List<AbstractMaterialNode>();
        [NonSerialized] private readonly List<AbstractMaterialNode> m_RemovedNodes = new List<AbstractMaterialNode>();
        [NonSerialized] private readonly List<AbstractMaterialNode> m_PastedNodes = new List<AbstractMaterialNode>();
        [NonSerialized] private readonly List<StickyNoteData> m_AddedStickyNotes = new List<StickyNoteData>();
        [NonSerialized] private readonly List<StickyNoteData> m_RemovedNotes = new List<StickyNoteData>();
        [NonSerialized] private readonly List<StickyNoteData> m_PastedStickyNotes = new List<StickyNoteData>();
        [NonSerialized] private readonly List<ParentGroupChange> m_ParentGroupChanges = new List<ParentGroupChange>();

        public GraphData()
        {
            EnsureLists();
        }

        private void EnsureLists()
        {
            if (m_Properties == null) m_Properties = new List<JsonData<AbstractShaderProperty>>();
            if (m_Keywords == null) m_Keywords = new List<JsonData<ShaderKeyword>>();
            if (m_Dropdowns == null) m_Dropdowns = new List<JsonData<ShaderDropdown>>();
            if (m_CategoryData == null) m_CategoryData = new List<JsonData<CategoryData>>();
            if (m_Nodes == null) m_Nodes = new List<JsonData<AbstractMaterialNode>>();
            if (m_GroupDatas == null) m_GroupDatas = new List<JsonData<GroupData>>();
            if (m_StickyNoteDatas == null) m_StickyNoteDatas = new List<JsonData<StickyNoteData>>();
            if (m_Edges == null) m_Edges = new List<Edge>();
            if (m_SubDatas == null) m_SubDatas = new List<JsonData<AbstractShaderGraphDataExtension>>();
            if (m_ActiveTargets == null) m_ActiveTargets = new List<JsonData<Target>>();
            if (m_VertexContext == null) m_VertexContext = new ContextData();
            if (m_FragmentContext == null) m_FragmentContext = new ContextData();
        }

        public override int latestVersion => 3;
        public DataValueEnumerable<AbstractShaderGraphDataExtension> SubDatas => new DataValueEnumerable<AbstractShaderGraphDataExtension>(m_SubDatas);
        public DataValueEnumerable<Target> activeTargets => new DataValueEnumerable<Target>(m_ActiveTargets);
        public DataValueEnumerable<CategoryData> categories => new DataValueEnumerable<CategoryData>(m_CategoryData);
        public DataValueEnumerable<ShaderDropdown> dropdowns => new DataValueEnumerable<ShaderDropdown>(m_Dropdowns);
        public DataValueEnumerable<GroupData> groups => new DataValueEnumerable<GroupData>(m_GroupDatas);
        public DataValueEnumerable<ShaderKeyword> keywords => new DataValueEnumerable<ShaderKeyword>(m_Keywords);
        public DataValueEnumerable<AbstractShaderProperty> properties => new DataValueEnumerable<AbstractShaderProperty>(m_Properties);
        public DataValueEnumerable<StickyNoteData> stickyNotes => new DataValueEnumerable<StickyNoteData>(m_StickyNoteDatas);

        public IEnumerable<CategoryData> addedCategories => m_AddedCategories;
        public IEnumerable<IEdge> addedEdges => m_AddedEdges;
        public IEnumerable<GroupData> addedGroups => m_AddedGroups;
        public IEnumerable<ShaderInput> addedInputs => m_AddedInputs;
        public IEnumerable<AbstractMaterialNode> addedNodes => m_AddedNodes;
        public List<StickyNoteData> addedStickyNotes => m_AddedStickyNotes;
        public IEnumerable<Target> allPotentialTargets => m_AllPotentialTargets;
        public string assetGuid { get; set; }
        public List<BlockFieldDescriptor> blockFieldDescriptors => m_BlockFieldDescriptors;
        public IEnumerable<Edge> edges => m_Edges;
        public ContextData fragmentContext => m_FragmentContext;
        public ContextData vertexContext => m_VertexContext;
        public GraphPrecision graphDefaultPrecision => m_GraphPrecision;
        public ConcretePrecision graphDefaultConcretePrecision => m_GraphPrecision == GraphPrecision.Half ? ConcretePrecision.Half : ConcretePrecision.Single;
        public bool hasVFXCompatibleTarget
        {
            get
            {
                if (m_ActiveTargets == null) return false;
                for (int i = 0; i < m_ActiveTargets.Count; i++)
                {
                    var t = m_ActiveTargets[i].value;
                    if (t is VFXTarget) return true;
                    if (t is IMaySupportVFX vfx && vfx.SupportsVFX()) return true;
                }
                return false;
            }
        }

        public bool isOnlyVFXTarget
            => m_ActiveTargets != null && m_ActiveTargets.Count == 1 && m_ActiveTargets[0].value is VFXTarget;

        public bool isSubGraph { get; set; }

        public bool isVFXTarget
        {
            get
            {
                if (m_ActiveTargets == null) return false;
                for (int i = 0; i < m_ActiveTargets.Count; i++)
                {
                    if (m_ActiveTargets[i].value is VFXTarget)
                        return true;
                }
                return false;
            }
        }
        public MessageManager messageManager { get; set; }
        public GroupData mostRecentlyCreatedGroup => m_GroupDatas.Count > 0 ? m_GroupDatas[m_GroupDatas.Count - 1].value : null;
        public IEnumerable<CategoryData> movedCategories => m_MovedCategories;
        public bool movedContexts { get; private set; }
        public IEnumerable<ShaderInput> movedInputs => m_MovedInputs;
        public AbstractMaterialNode outputNode { get => m_OutputNode.value; set => m_OutputNode = value; }
        public GraphObject owner { get; set; }
        public IEnumerable<ParentGroupChange> parentGroupChanges => m_ParentGroupChanges;
        public IEnumerable<GroupData> pastedGroups => m_PastedGroups;
        public IEnumerable<AbstractMaterialNode> pastedNodes => m_PastedNodes;
        public IEnumerable<StickyNoteData> pastedStickyNotes => m_PastedStickyNotes;
        public string path { get => m_Path; set => m_Path = value; }
        public InspectorPreviewData previewData { get => m_PreviewData; set => m_PreviewData = value; }
        public PreviewMode previewMode { get => m_PreviewMode; set => m_PreviewMode = value; }
        public IEnumerable<CategoryData> removedCategories => m_RemovedCategories;
        public IEnumerable<IEdge> removedEdges => m_RemovedEdges;
        public IEnumerable<GroupData> removedGroups => m_RemovedGroups;
        public IEnumerable<ShaderInput> removedInputs => m_RemovedInputs;
        public IEnumerable<AbstractMaterialNode> removedNodes => m_RemovedNodes;
        public IEnumerable<StickyNoteData> removedNotes => m_RemovedNotes;
        public List<Target> unsupportedTargets => m_UnsupportedTargets;

        public void AddNode(AbstractMaterialNode node)
        {
            if (node == null) return;
            EnsureLists();
            node.owner = this;
            m_Nodes.Add(node);
            m_AddedNodes.Add(node);
        }

        public void RemoveNode(AbstractMaterialNode node)
        {
            if (node == null || m_Nodes == null) return;
            for (int i = m_Nodes.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_Nodes[i].value, node))
                {
                    m_Nodes.RemoveAt(i);
                    m_RemovedNodes.Add(node);
                    break;
                }
            }
        }

        public bool ContainsNode(AbstractMaterialNode node)
        {
            if (node == null || m_Nodes == null) return false;
            for (int i = 0; i < m_Nodes.Count; i++)
            {
                if (ReferenceEquals(m_Nodes[i].value, node))
                    return true;
            }
            return false;
        }

        public AbstractMaterialNode GetNodeFromId(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId) || m_Nodes == null) return null;
            for (int i = 0; i < m_Nodes.Count; i++)
            {
                var n = m_Nodes[i].value;
                if (n != null && n.objectId == nodeId)
                    return n;
            }
            return null;
        }

        public T GetNodeFromId<T>(string nodeId) where T : class => GetNodeFromId(nodeId) as T;

        public IEnumerable<T> GetNodes<T>()
        {
            var result = new List<T>();
            if (m_Nodes != null)
            {
                for (int i = 0; i < m_Nodes.Count; i++)
                {
                    if (m_Nodes[i].value is T typed)
                        result.Add(typed);
                }
            }
            return result;
        }

        public void AddGraphInput(ShaderInput input, int index = -1)
        {
            if (input == null) return;
            EnsureLists();
            if (input is AbstractShaderProperty prop)
            {
                if (index >= 0 && index <= m_Properties.Count) m_Properties.Insert(index, prop);
                else m_Properties.Add(prop);
            }
            else if (input is ShaderKeyword kw)
            {
                if (index >= 0 && index <= m_Keywords.Count) m_Keywords.Insert(index, kw);
                else m_Keywords.Add(kw);
            }
            else if (input is ShaderDropdown dd)
            {
                if (index >= 0 && index <= m_Dropdowns.Count) m_Dropdowns.Insert(index, dd);
                else m_Dropdowns.Add(dd);
            }
            m_AddedInputs.Add(input);
        }

        public void RemoveGraphInput(ShaderInput input)
        {
            if (input == null) return;
            if (input is AbstractShaderProperty prop)
                m_Properties.RemoveAll(x => ReferenceEquals(x.value, prop));
            else if (input is ShaderKeyword kw)
                m_Keywords.RemoveAll(x => ReferenceEquals(x.value, kw));
            else if (input is ShaderDropdown dd)
                m_Dropdowns.RemoveAll(x => ReferenceEquals(x.value, dd));
            m_RemovedInputs.Add(input);
        }

        public bool ContainsInput(ShaderInput shaderInput)
        {
            if (shaderInput is AbstractShaderProperty prop)
                return m_Properties.Exists(x => ReferenceEquals(x.value, prop));
            if (shaderInput is ShaderKeyword kw)
                return m_Keywords.Exists(x => ReferenceEquals(x.value, kw));
            if (shaderInput is ShaderDropdown dd)
                return m_Dropdowns.Exists(x => ReferenceEquals(x.value, dd));
            return false;
        }

        public int GetGraphInputIndex(ShaderInput input)
        {
            if (input is AbstractShaderProperty prop)
                return m_Properties.FindIndex(x => ReferenceEquals(x.value, prop));
            if (input is ShaderKeyword kw)
                return m_Keywords.FindIndex(x => ReferenceEquals(x.value, kw));
            if (input is ShaderDropdown dd)
                return m_Dropdowns.FindIndex(x => ReferenceEquals(x.value, dd));
            return -1;
        }

        public IEdge Connect(SlotReference fromSlotRef, SlotReference toSlotRef)
        {
            EnsureLists();
            var edge = new Edge(fromSlotRef, toSlotRef);
            m_Edges.Add(edge);
            m_AddedEdges.Add(edge);
            return edge;
        }

        public void RemoveEdge(IEdge e)
        {
            if (e is Edge edge && m_Edges.Remove(edge))
                m_RemovedEdges.Add(edge);
        }

        public void RemoveEdges(IEdge[] edgesToRemove)
        {
            if (edgesToRemove == null) return;
            for (int i = 0; i < edgesToRemove.Length; i++)
                RemoveEdge(edgesToRemove[i]);
        }

        public IEnumerable<IEdge> GetEdges(SlotReference s)
        {
            var found = new List<IEdge>();
            GetEdges(s, found);
            return found;
        }

        public void GetEdges(SlotReference s, List<IEdge> foundEdges)
        {
            if (foundEdges == null || m_Edges == null) return;
            for (int i = 0; i < m_Edges.Count; i++)
            {
                var e = m_Edges[i];
                if (e != null && (e.inputSlot.Equals(s) || e.outputSlot.Equals(s)))
                    foundEdges.Add(e);
            }
        }

        public IEnumerable<IEdge> GetEdges(AbstractMaterialNode node)
        {
            var found = new List<IEdge>();
            GetEdges(node, found);
            return found;
        }

        public void GetEdges(AbstractMaterialNode node, List<IEdge> foundEdges)
        {
            if (foundEdges == null || node == null || m_Edges == null) return;
            for (int i = 0; i < m_Edges.Count; i++)
            {
                var e = m_Edges[i];
                if (e != null && (ReferenceEquals(e.inputSlot.node, node) || ReferenceEquals(e.outputSlot.node, node)))
                    foundEdges.Add(e);
            }
        }

        public void GetEdges(MaterialSlot slot, List<IEdge> foundEdges)
        {
            if (slot != null)
                GetEdges(slot.slotReference, foundEdges);
        }

        public void SetTargetActive(Target target, bool skipSortAndUpdate = false)
        {
            if (target == null) return;
            EnsureLists();
            for (int i = 0; i < m_ActiveTargets.Count; i++)
            {
                if (ReferenceEquals(m_ActiveTargets[i].value, target))
                    return;
            }
            m_ActiveTargets.Add(target);
            if (!m_AllPotentialTargets.Contains(target))
                m_AllPotentialTargets.Add(target);
        }

        public void SetTargetActive(int targetIndex, bool skipSortAndUpdate = false)
        {
            if (targetIndex >= 0 && targetIndex < m_AllPotentialTargets.Count)
                SetTargetActive(m_AllPotentialTargets[targetIndex], skipSortAndUpdate);
        }

        public void SetTargetInactive(Target target, bool skipSortAndUpdate = false)
        {
            if (target == null || m_ActiveTargets == null) return;
            m_ActiveTargets.RemoveAll(t => ReferenceEquals(t.value, target));
        }

        public int GetTargetIndex(Target t) => m_AllPotentialTargets.IndexOf(t);

        public int GetTargetIndexByKnownType(Type targetType)
        {
            if (targetType == null) return -1;
            for (int i = 0; i < m_AllPotentialTargets.Count; i++)
            {
                if (m_AllPotentialTargets[i] != null && m_AllPotentialTargets[i].GetType() == targetType)
                    return i;
            }
            return -1;
        }

        public IEnumerable<Target> GetValidTargets() => activeTargets;

        public void InitializeOutputs(Target[] targets, BlockFieldDescriptor[] blockDescriptors)
        {
            if (targets != null)
            {
                for (int i = 0; i < targets.Length; i++)
                    SetTargetActive(targets[i], true);
            }
            if (blockDescriptors != null)
            {
                m_BlockFieldDescriptors.Clear();
                m_BlockFieldDescriptors.AddRange(blockDescriptors);
            }
        }

        public List<BlockFieldDescriptor> GetActiveBlocksForAllActiveTargets()
        {
            var result = new List<BlockFieldDescriptor>();
            var ctx = new TargetActiveBlockContext(m_BlockFieldDescriptors, null);
            foreach (var t in activeTargets)
            {
                if (t != null)
                    t.GetActiveBlocks(ref ctx);
            }
            result.AddRange(ctx.activeBlocks);
            return result;
        }

        public void CollectShaderProperties(PropertyCollector collector, GenerationMode generationMode)
        {
            if (collector == null) return;
            foreach (var prop in properties)
                collector.AddShaderProperty(prop);
            foreach (var t in activeTargets)
                t?.CollectShaderProperties(collector, generationMode);
        }

        public void CollectShaderKeywords(KeywordCollector collector, GenerationMode generationMode)
        {
            if (collector == null) return;
            foreach (var kw in keywords)
                collector.Add(kw, generationMode);
        }

        public void CreateGroup(GroupData groupData)
        {
            if (groupData == null) return;
            EnsureLists();
            m_GroupDatas.Add(groupData);
            m_AddedGroups.Add(groupData);
        }

        public void RemoveGroup(GroupData groupData)
        {
            if (groupData == null) return;
            m_GroupDatas.RemoveAll(g => ReferenceEquals(g.value, groupData));
            m_RemovedGroups.Add(groupData);
        }

        public void AddStickyNote(StickyNoteData stickyNote)
        {
            if (stickyNote == null) return;
            EnsureLists();
            m_StickyNoteDatas.Add(stickyNote);
            m_AddedStickyNotes.Add(stickyNote);
        }

        public void RemoveStickyNote(StickyNoteData stickyNote)
        {
            if (stickyNote == null) return;
            m_StickyNoteDatas.RemoveAll(n => ReferenceEquals(n.value, stickyNote));
            m_RemovedNotes.Add(stickyNote);
        }

        public void AddCategory(CategoryData categoryDataReference)
        {
            if (categoryDataReference == null) return;
            EnsureLists();
            m_CategoryData.Add(categoryDataReference);
            m_AddedCategories.Add(categoryDataReference);
        }

        public bool ContainsCategory(CategoryData categoryData)
            => categoryData != null && m_CategoryData.Exists(c => ReferenceEquals(c.value, categoryData));

        public void RemoveCategory(string categoryGUID)
        {
            m_CategoryData.RemoveAll(c => c.value != null && c.value.objectId == categoryGUID);
        }

        public void ChangeCategoryName(string categoryGUID, string newName)
        {
            foreach (var c in categories)
            {
                if (c != null && c.objectId == categoryGUID)
                {
                    c.name = newName;
                    break;
                }
            }
        }

        public CategoryData CopyCategory(CategoryData categoryToCopy) => new CategoryData { name = categoryToCopy?.name };
        public string FindCategoryForInput(ShaderInput input) => string.Empty;
        public void InsertItemIntoCategory(string categoryGUID, ShaderInput itemToAdd, int insertionIndex = -1) { }
        public void MoveCategory(CategoryData category, int newIndex) { }
        public void MoveItemInCategory(ShaderInput itemToMove, int newIndex, string associatedCategoryGuid) { }
        public void RemoveItemFromCategory(string categoryGUID, ShaderInput itemToRemove) { }

        public void AddBlock(BlockNode blockNode, ContextData contextData, int index)
        {
            if (blockNode != null)
                AddNode(blockNode);
        }

        public void AddContexts() => EnsureLists();
        public ShaderInput AddCopyOfShaderInput(ShaderInput source, int insertIndex = -1) => source;
        public void AddRemoveBlocksFromActiveList(List<BlockFieldDescriptor> activeBlockDescriptors) => UpdateActiveBlocks(activeBlockDescriptors);
        public void AddConcretizationError(string id, string errorMessage, ShaderCompilerMessageSeverity severity = ShaderCompilerMessageSeverity.Error) => messageManager?.AddOrAppendError(this, id, new ShaderMessage(errorMessage, severity));
        public void AddSetupError(string id, string errorMessage, ShaderCompilerMessageSeverity severity = ShaderCompilerMessageSeverity.Error) => messageManager?.AddOrAppendError(this, id, new ShaderMessage(errorMessage, severity));
        public void AddValidationError(string id, string errorMessage, ShaderCompilerMessageSeverity severity = ShaderCompilerMessageSeverity.Error) => messageManager?.AddOrAppendError(this, id, new ShaderMessage(errorMessage, severity));

        public List<string> BuildPropertyDisplayNameList(AbstractShaderProperty ignoreProperty, string ignoreName)
        {
            var result = new List<string>();
            foreach (var p in properties)
            {
                if (p != null && !ReferenceEquals(p, ignoreProperty) && p.displayName != ignoreName)
                    result.Add(p.displayName);
            }
            return result;
        }

        public List<string> BuildPropertyReferenceNameList(AbstractShaderProperty ignoreProperty, string ignoreName)
        {
            var result = new List<string>();
            foreach (var p in properties)
            {
                if (p != null && !ReferenceEquals(p, ignoreProperty) && p.referenceName != ignoreName)
                    result.Add(p.referenceName);
            }
            return result;
        }

        public void CleanupGraph() { }

        public void ClearChanges()
        {
            m_AddedCategories.Clear();
            m_RemovedCategories.Clear();
            m_MovedCategories.Clear();
            m_AddedEdges.Clear();
            m_RemovedEdges.Clear();
            m_AddedGroups.Clear();
            m_RemovedGroups.Clear();
            m_PastedGroups.Clear();
            m_AddedInputs.Clear();
            m_RemovedInputs.Clear();
            m_MovedInputs.Clear();
            m_AddedNodes.Clear();
            m_RemovedNodes.Clear();
            m_PastedNodes.Clear();
            m_AddedStickyNotes.Clear();
            m_RemovedNotes.Clear();
            m_PastedStickyNotes.Clear();
            m_ParentGroupChanges.Clear();
            movedContexts = false;
        }

        public void ClearErrorsForNode(AbstractMaterialNode node) { }
        public void ForeachHLSLProperty(Action<HLSLProperty> action) { }
        public IEnumerable<IGroupItem> GetItemsInGroup(GroupData groupData)
        {
            var result = new List<IGroupItem>();
            if (groupData != null && m_Nodes != null)
            {
                for (int i = 0; i < m_Nodes.Count; i++)
                {
                    var n = m_Nodes[i].value;
                    if (n != null && ReferenceEquals(n.group, groupData))
                        result.Add(n);
                }
            }
            return result;
        }

        public bool IsInputAllowedInGraph(AbstractMaterialNode node) => node != null && (isSubGraph ? node.allowedInSubGraph : node.allowedInMainGraph);
        public bool IsInputAllowedInGraph(ShaderInput input) => input != null && (isSubGraph ? input.allowedInSubGraph : input.allowedInMainGraph);

        public void OnDisable() { }
        public void OnEnable() => EnsureLists();
        public void OnDropdownChanged() { }
        public void OnDropdownChangedNoValidate() { }
        public void OnKeywordChanged() { }
        public void OnKeywordChangedNoValidate() { }

        public void RemoveElements(AbstractMaterialNode[] nodes, IEdge[] edgesToRemove, GroupData[] groupsToRemove, StickyNoteData[] notes, ShaderInput[] inputs = null)
        {
            if (nodes != null) for (int i = 0; i < nodes.Length; i++) RemoveNode(nodes[i]);
            if (edgesToRemove != null) RemoveEdges(edgesToRemove);
            if (groupsToRemove != null) for (int i = 0; i < groupsToRemove.Length; i++) RemoveGroup(groupsToRemove[i]);
            if (notes != null) for (int i = 0; i < notes.Length; i++) RemoveStickyNote(notes[i]);
            if (inputs != null) for (int i = 0; i < inputs.Length; i++) RemoveGraphInput(inputs[i]);
        }

        public void ReplacePropertyNodeWithConcreteNode(PropertyNode propertyNode) { }
        public void ReplaceWith(GraphData other) { }
        public string SanitizeGraphInputName(ShaderInput input, string desiredName) => desiredName ?? string.Empty;
        public string SanitizeGraphInputReferenceName(ShaderInput input, string desiredName) => string.IsNullOrEmpty(desiredName) ? "_Property" : (desiredName[0] == '_' ? desiredName : "_" + desiredName);
        public void SetGraphDefaultPrecision(GraphPrecision newGraphDefaultPrecision) => m_GraphPrecision = newGraphDefaultPrecision;
        public void SetGroup(IGroupItem node, GroupData group) { if (node != null) node.group = group; }
        public void SortActiveTargets() { }
        public void SortAndUpdateActiveTargets() { }
        public void UpdateActiveBlocks(List<BlockFieldDescriptor> activeBlockDescriptors)
        {
            m_BlockFieldDescriptors.Clear();
            if (activeBlockDescriptors != null)
                m_BlockFieldDescriptors.AddRange(activeBlockDescriptors);
        }
        public void ValidateGraph() { }

        public override void OnBeforeSerialize() => base.OnBeforeSerialize();
        public override void OnAfterDeserialize() => EnsureLists();
        public override void OnAfterDeserialize(string json) => EnsureLists();
        public override void OnAfterMultiDeserialize(string json) => EnsureLists();
    }
}
