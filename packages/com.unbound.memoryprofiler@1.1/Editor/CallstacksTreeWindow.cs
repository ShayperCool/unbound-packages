// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.MemoryProfiler.Editor
{
    /// <summary>
    /// Secondary EditorWindow displaying hierarchical native allocation callstack trees
    /// with symbol, area, memory label, and size breakdown.
    /// </summary>
    internal sealed class CallstacksTreeWindow : EditorWindow
    {
        [Serializable]
        internal class SymbolTreeViewItemData
        {
            public string MemLabel;
            public ulong Size;
            public int AreaId;
            public string AreaName;
            public bool ExplicitlyMapped;

            [NonSerialized]
            public StringBuilder CallstackEntry;

            [NonSerialized]
            public CachedSnapshot.SourceIndex ItemIndex;
        }

        sealed class RowViewHolder
        {
            public Label SymbolLabel;
            public Label AreaLabel;
            public Label SizeLabel;
        }

        readonly List<SymbolTreeViewItemData> m_Items = new List<SymbolTreeViewItemData>();
        readonly List<SymbolTreeViewItemData> m_FilteredItems = new List<SymbolTreeViewItemData>();
        readonly StringBuilder m_SizeScratch = new StringBuilder(32);
        ListView m_ListView;
        TextField m_SearchField;
        Label m_StatusLabel;
        string m_SearchQuery = string.Empty;

        public static CallstacksTreeWindow ShowWithSnapshot(CachedSnapshot snapshot)
        {
            var win = GetWindow<CallstacksTreeWindow>("Native Allocation Callstacks");
            win.minSize = new Vector2(420f, 300f);
            win.PopulateFromSnapshot(snapshot);
            return win;
        }

        void OnEnable()
        {
            titleContent = new GUIContent("Native Allocation Callstacks");
            minSize = new Vector2(420f, 300f);
        }

        void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.style.flexDirection = FlexDirection.Column;
            root.style.paddingLeft = 8f;
            root.style.paddingRight = 8f;
            root.style.paddingTop = 6f;
            root.style.paddingBottom = 6f;

            var toolbar = new VisualElement();
            toolbar.style.flexDirection = FlexDirection.Row;
            toolbar.style.alignItems = Align.Center;
            toolbar.style.marginBottom = 6f;

            m_SearchField = new TextField("Search");
            m_SearchField.style.flexGrow = 1f;
            m_SearchField.RegisterValueChangedCallback(evt =>
            {
                m_SearchQuery = evt.newValue ?? string.Empty;
                ApplyFilter();
            });
            toolbar.Add(m_SearchField);

            m_StatusLabel = new Label("0 callstack entries");
            m_StatusLabel.style.marginLeft = 8f;
            toolbar.Add(m_StatusLabel);

            root.Add(toolbar);

            m_ListView = new ListView(
                m_FilteredItems,
                itemHeight: 22f,
                makeItem: MakeRowElement,
                bindItem: BindRowElement);
            m_ListView.style.flexGrow = 1f;
            m_ListView.selectionType = SelectionType.Single;
            m_ListView.itemsChosen += OnItemsChosen;
            root.Add(m_ListView);

            ApplyFilter();
        }

        public void PopulateFromSnapshot(CachedSnapshot snapshot)
        {
            m_Items.Clear();
            if (snapshot != null)
            {
                bool showAddress = MemoryProfilerSettings.MemoryProfilerAddressInCallStacks;
                int limit = Math.Min(snapshot.NativeAllocations.Count, 5000);
                for (int i = 0; i < limit; i++)
                {
                    var alloc = snapshot.NativeAllocations[i];
                    var sb = new StringBuilder(128);
                    snapshot.ResolveAllocationSiteCallstack(
                        alloc.AllocationSiteId,
                        alloc.Address,
                        $"{alloc.AreaName}::{alloc.LabelName}",
                        showAddress,
                        sb);

                    m_Items.Add(new SymbolTreeViewItemData
                    {
                        MemLabel = alloc.LabelName,
                        Size = alloc.Size.Committed,
                        AreaId = alloc.RegionIndex,
                        AreaName = alloc.AreaName,
                        ExplicitlyMapped = alloc.RootReferenceId != 0L,
                        CallstackEntry = sb,
                        ItemIndex = new CachedSnapshot.SourceIndex(CachedSnapshot.SourceKind.NativeAllocation, i)
                    });
                }

                m_Items.Sort((a, b) => b.Size.CompareTo(a.Size));
            }

            ApplyFilter();
        }

        void ApplyFilter()
        {
            m_FilteredItems.Clear();
            for (int i = 0; i < m_Items.Count; i++)
            {
                var item = m_Items[i];
                if (string.IsNullOrEmpty(m_SearchQuery)
                    || StringTools.ContainsIgnoreCase(item.AreaName, m_SearchQuery)
                    || StringTools.ContainsIgnoreCase(item.MemLabel, m_SearchQuery)
                    || (item.CallstackEntry != null && StringTools.ContainsIgnoreCase(item.CallstackEntry.ToString(), m_SearchQuery)))
                {
                    m_FilteredItems.Add(item);
                }
            }

            if (m_StatusLabel != null)
                m_StatusLabel.text = $"{m_FilteredItems.Count} / {m_Items.Count} callstacks";
            m_ListView?.Rebuild();
        }

        static VisualElement MakeRowElement()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;

            var symbolLabel = new Label { name = "symbol" };
            symbolLabel.style.flexGrow = 1f;
            symbolLabel.style.overflow = Overflow.Hidden;
            row.Add(symbolLabel);

            var areaLabel = new Label { name = "area" };
            areaLabel.style.width = 140f;
            row.Add(areaLabel);

            var sizeLabel = new Label { name = "size" };
            sizeLabel.style.width = 96f;
            sizeLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(sizeLabel);

            row.userData = new RowViewHolder
            {
                SymbolLabel = symbolLabel,
                AreaLabel = areaLabel,
                SizeLabel = sizeLabel
            };
            return row;
        }

        void BindRowElement(VisualElement element, int index)
        {
            if (index < 0 || index >= m_FilteredItems.Count)
                return;
            var holder = element.userData as RowViewHolder;
            if (holder == null)
                return;
            var data = m_FilteredItems[index];

            holder.SymbolLabel.text = data.CallstackEntry != null ? data.CallstackEntry.ToString() : data.MemLabel;
            holder.AreaLabel.text = string.IsNullOrEmpty(data.AreaName) ? data.MemLabel : data.AreaName;
            m_SizeScratch.Clear();
            MemorySize.AppendFormattedBytes(m_SizeScratch, data.Size);
            holder.SizeLabel.text = m_SizeScratch.ToString();
        }

        static void OnItemsChosen(IEnumerable<object> chosen)
        {
            foreach (var obj in chosen)
            {
                if (obj is SymbolTreeViewItemData data && data.CallstackEntry != null)
                {
                    CallstacksUtility.TryOpenSourceLocation(data.CallstackEntry.ToString());
                    break;
                }
            }
        }

        void OnDisable()
        {
            m_Items.Clear();
            m_FilteredItems.Clear();
            m_ListView = null;
            m_SearchField = null;
            m_StatusLabel = null;
        }
    }
}
