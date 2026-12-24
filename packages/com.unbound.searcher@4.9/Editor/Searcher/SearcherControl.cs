// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Searcher
{
    internal class SearcherControl : VisualElement
    {
        private readonly TwoPaneSplitView m_Splitter;
        private readonly VisualElement m_SearcherPanel;
        private readonly Label m_TitleLabel;
        private readonly TextField m_SearchBox;
        private readonly VisualElement m_SearchIcon;
        private readonly Label m_AutoCompleteLabel;
        private readonly ListView m_ListView;
        private readonly Button m_ConfirmButton;
        private readonly VisualElement m_DetailsPanel;

        private Searcher m_Searcher;
        private Action<SearcherItem> m_SelectionCallback;
        private Action<IReadOnlyList<SearcherItem>> m_BatchSelectionCallback;
        private Action<Searcher.AnalyticsEvent> m_AnalyticsDataCallback;
        private Func<IEnumerable<SearcherItem>, string, SearcherItem> m_SearchResultsFilterCallback;

        private string m_Text = string.Empty;
        private readonly List<SearcherItem> m_Results = new List<SearcherItem>();
        private readonly HashSet<SearcherItem> m_ResultsSet = new HashSet<SearcherItem>();
        private readonly List<SearcherItem> m_FullSearchTree = new List<SearcherItem>();
        private readonly List<SearcherItem> m_VisibleResults = new List<SearcherItem>();
        private readonly HashSet<SearcherItem> m_ExpandedResults = new HashSet<SearcherItem>();
        private readonly HashSet<SearcherItem> m_MultiSelectItems = new HashSet<SearcherItem>();
        private readonly List<SearcherItem> m_SelectionBuffer = new List<SearcherItem>(1);
        private readonly int[] m_SingleIndexBuffer = new int[1];
        private readonly HashSet<VisualElement> m_RegisteredExpanders = new HashSet<VisualElement>();

        private bool m_PendingFocusScheduled;
        private bool m_ListViewBound;
        private SearcherItem m_SuggestedItem;

        internal Action<IReadOnlyList<SearcherItem>> BatchSelectionCallback
        {
            get => m_BatchSelectionCallback;
            set => m_BatchSelectionCallback = value;
        }

        public SearcherControl()
        {
            style.flexGrow = 1;

            var windowTree = Resources.Load<VisualTreeAsset>("SearcherWindow");
            if (windowTree != null)
                windowTree.CloneTree(this);

            m_Splitter = this.Q<TwoPaneSplitView>("splitter");
            m_SearcherPanel = this.Q<VisualElement>("searcherVisualContainer");
            m_TitleLabel = this.Q<Label>("windowTitleLabel");
            m_SearchBox = this.Q<TextField>("searchBox");
            m_SearchIcon = this.Q<VisualElement>("searchIcon");
            m_AutoCompleteLabel = this.Q<Label>("autoCompleteLabel");
            m_ListView = this.Q<ListView>("windowResultsScrollView");
            m_ConfirmButton = this.Q<Button>("confirmButton");
            m_DetailsPanel = this.Q<VisualElement>("windowDetailsVisualContainer");

            if (m_SearchBox != null)
            {
                m_SearchBox.RegisterCallback<InputEvent>(OnSearchTextChanged);
                m_SearchBox.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            }

            if (m_ListView != null)
            {
                m_ListView.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            }

            if (m_ConfirmButton != null)
            {
                m_ConfirmButton.clicked += OnConfirmClicked;
            }

            RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        }

        public void Setup(
            Searcher searcher,
            Action<SearcherItem> selectionCallback,
            Action<Searcher.AnalyticsEvent> analyticsDataCallback,
            Func<IEnumerable<SearcherItem>, string, SearcherItem> searchResultsFilterCallback)
        {
            m_Searcher = searcher;
            m_SelectionCallback = selectionCallback;
            m_AnalyticsDataCallback = analyticsDataCallback;
            m_SearchResultsFilterCallback = searchResultsFilterCallback;

            var adapter = m_Searcher.Adapter;

            if (adapter.MultiSelectEnabled)
                AddToClassList("searcher__multiselect");
            else
                RemoveFromClassList("searcher__multiselect");

            if (m_DetailsPanel != null && m_SearcherPanel != null)
            {
                if (adapter.HasDetailsPanel)
                {
                    adapter.InitDetailsPanel(m_DetailsPanel);
                    m_DetailsPanel.RemoveFromClassList("hidden");
                    m_DetailsPanel.style.flexGrow = adapter.InitialSplitterDetailRatio;
                    m_SearcherPanel.style.flexGrow = 1f;
                }
                else
                {
                    m_DetailsPanel.AddToClassList("hidden");
                    if (m_Splitter != null && m_Splitter.parent != null)
                    {
                        var splitterParent = m_Splitter.parent;
                        m_SearcherPanel.RemoveFromHierarchy();
                        m_DetailsPanel.RemoveFromHierarchy();
                        m_Splitter.RemoveFromHierarchy();
                        splitterParent.Insert(0, m_SearcherPanel);
                        splitterParent.Insert(1, m_DetailsPanel);
                    }
                }
            }

            if (m_TitleLabel != null)
            {
                m_TitleLabel.text = adapter.Title ?? string.Empty;
                var titleContainer = m_TitleLabel.parent;
                if (titleContainer != null)
                {
                    if (string.IsNullOrEmpty(adapter.Title))
                    {
                        titleContainer.style.visibility = Visibility.Hidden;
                        titleContainer.style.position = Position.Absolute;
                    }
                    else
                    {
                        titleContainer.style.visibility = Visibility.Visible;
                        titleContainer.style.position = Position.Relative;
                    }
                }
            }

            if (m_ListView != null)
            {
                m_ListView.fixedItemHeight = 25;
                m_ListView.selectionType = SelectionType.Single;
                m_ListView.makeItem = MakeItem;
                m_ListView.bindItem = BindItem;
                m_ListView.selectionChanged -= OnListSelectionChanged;
                m_ListView.selectionChanged += OnListSelectionChanged;
                m_ListView.itemsChosen -= OnListItemsChosen;
                m_ListView.itemsChosen += OnListItemsChosen;
            }

            m_Searcher.BuildIndices();
            Refresh();
            ScheduleSearchBoxFocus();
        }

        private void ScheduleSearchBoxFocus()
        {
            if (m_PendingFocusScheduled)
                return;

            m_PendingFocusScheduled = true;
            EditorApplication.update += FocusSearchBoxOnce;
        }

        private void FocusSearchBoxOnce()
        {
            EditorApplication.update -= FocusSearchBoxOnce;
            m_PendingFocusScheduled = false;

            if (panel == null || m_SearchBox == null)
                return;

            var textInput = m_SearchBox.Q(TextInputBaseField<string>.textInputUssName);
            if (textInput != null)
                textInput.Focus();
            else
                m_SearchBox.Focus();
        }

        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            if (m_PendingFocusScheduled)
            {
                EditorApplication.update -= FocusSearchBoxOnce;
                m_PendingFocusScheduled = false;
            }

            m_RegisteredExpanders.Clear();
        }

        private VisualElement MakeItem()
        {
            var element = m_Searcher.Adapter.MakeItem();
            if (element == null)
                return null;

            var toggle = element.Q<Toggle>("itemToggle");
            if (toggle != null)
            {
                toggle.RegisterValueChangedCallback(evt =>
                {
                    if (element.userData is SearcherItem item)
                    {
                        SetMultiSelectRecursive(item, evt.newValue);
                        m_ListView?.RefreshItems();
                    }
                });
            }

            return element;
        }

        private void BindItem(VisualElement element, int index)
        {
            if (index < 0 || index >= m_VisibleResults.Count)
                return;

            var item = m_VisibleResults[index];
            var expanderState = GetExpanderState(item);
            var expander = m_Searcher.Adapter.Bind(element, item, expanderState, m_Text);

            if (expander != null && m_RegisteredExpanders.Add(expander))
            {
                expander.RegisterCallback<MouseDownEvent>(evt => OnExpanderMouseDown(evt, element, expander));
            }

            var toggle = element.Q<Toggle>("itemToggle");
            if (toggle != null)
            {
                toggle.SetValueWithoutNotify(m_MultiSelectItems.Contains(item));
            }
        }

        private ItemExpanderState GetExpanderState(SearcherItem item)
        {
            if (!item.HasChildren)
                return ItemExpanderState.Hidden;

            return m_ExpandedResults.Contains(item)
                ? ItemExpanderState.Expanded
                : ItemExpanderState.Collapsed;
        }

        private void OnExpanderMouseDown(MouseDownEvent evt, VisualElement itemElement, VisualElement expander)
        {
            if (evt.button != 0)
                return;

            var icon = expander.Q<VisualElement>("expanderIcon");
            if (icon == null || (!icon.ClassListContains("Expanded") && !icon.ClassListContains("Collapsed")))
                return;

            if (itemElement.userData is SearcherItem item && item.HasChildren)
            {
                if (m_ExpandedResults.Contains(item))
                    m_ExpandedResults.Remove(item);
                else
                    m_ExpandedResults.Add(item);

                RegenerateVisibleResultsAndKeepSelection(item);
                evt.StopImmediatePropagation();
            }
        }

        private void OnSearchTextChanged(InputEvent evt)
        {
            m_Text = evt.newData ?? string.Empty;

            if (m_SearchIcon != null)
            {
                if (!string.IsNullOrEmpty(m_Text))
                    m_SearchIcon.AddToClassList("Active");
                else
                    m_SearchIcon.RemoveFromClassList("Active");
            }

            if (string.IsNullOrEmpty(m_Text) && m_AutoCompleteLabel != null)
                m_AutoCompleteLabel.text = string.Empty;

            Refresh();
            UpdateAutoComplete();
        }

        private void Refresh()
        {
            if (m_Searcher == null)
                return;

            m_Results.Clear();
            m_ResultsSet.Clear();

            var searchResults = m_Searcher.Search(m_Text);
            if (searchResults != null)
            {
                foreach (var item in searchResults)
                {
                    if (item != null)
                    {
                        m_Results.Add(item);
                        m_ResultsSet.Add(item);
                    }
                }
            }

            m_FullSearchTree.Clear();
            m_VisibleResults.Clear();

            if (string.IsNullOrEmpty(m_Text))
            {
                m_ExpandedResults.Clear();
                BuildEmptySearchVisibleResults();
            }
            else
            {
                BuildNonEmptySearchResults();
            }

            // Target selection & single-category auto-expand
            SearcherItem scrollToItem = null;
            if (m_Results.Count > 0)
            {
                scrollToItem = m_SearchResultsFilterCallback?.Invoke(m_Results, m_Text);
                if (scrollToItem == null || !m_ResultsSet.Contains(scrollToItem))
                    scrollToItem = m_Results[0];
            }

            m_SuggestedItem = scrollToItem;

            int visibleIndex = scrollToItem != null ? m_VisibleResults.IndexOf(scrollToItem) : -1;
            if (visibleIndex == -1 && scrollToItem != null && m_VisibleResults.Count == 1)
            {
                var root = scrollToItem;
                while (root.Parent != null)
                    root = root.Parent;

                if (ReferenceEquals(root, m_VisibleResults[0]))
                {
                    var ancestor = scrollToItem.Parent;
                    while (ancestor != null)
                    {
                        m_ExpandedResults.Add(ancestor);
                        ancestor = ancestor.Parent;
                    }

                    RegenerateVisibleResultsFromCurrentState();
                    visibleIndex = m_VisibleResults.IndexOf(scrollToItem);
                }
            }

            if (visibleIndex == -1 && m_VisibleResults.Count > 0 && string.IsNullOrEmpty(m_Text))
                visibleIndex = 0;

            UpdateListView(visibleIndex);
        }

        private void BuildEmptySearchVisibleResults()
        {
            var roots = new List<SearcherItem>();
            var seenRoots = new HashSet<SearcherItem>();

            // Collect unique root ancestors of all results, plus mark all result ancestors as allowed
            var allowed = new HashSet<SearcherItem>();
            for (int i = 0; i < m_Results.Count; i++)
            {
                var current = m_Results[i];
                while (current != null)
                {
                    allowed.Add(current);
                    if (current.Parent == null)
                    {
                        if (seenRoots.Add(current))
                            roots.Add(current);
                        break;
                    }
                    current = current.Parent;
                }
            }

            if (m_Searcher.SortComparison != null)
                roots.Sort(m_Searcher.SortComparison);

            for (int i = 0; i < roots.Count; i++)
            {
                var root = roots[i];
                m_VisibleResults.Add(root);
                AddExpandedDescendants(root, allowed);
            }
        }

        private void BuildNonEmptySearchResults()
        {
            var visited = new HashSet<SearcherItem>();
            bool addAllChildren = m_Searcher.Adapter.AddAllChildResults;

            for (int i = 0; i < m_Results.Count; i++)
            {
                var item = m_Results[i];
                if (!visited.Add(item))
                    continue;

                m_FullSearchTree.Add(item);

                // Add unvisited ancestors up to root
                var ancestor = item.Parent;
                while (ancestor != null)
                {
                    if (visited.Add(ancestor))
                        m_FullSearchTree.Add(ancestor);
                    ancestor = ancestor.Parent;
                }

                // Add children when AddAllChildResults is enabled; when false,
                // each matched descendant is visited in the main loop along with its full ancestor chain.
                if (addAllChildren)
                    AddAllSearchDescendants(item, visited);
            }

            if (m_Searcher.SortComparison != null)
                m_FullSearchTree.Sort(m_Searcher.SortComparison);
            else
                m_FullSearchTree.Sort(CompareByDatabaseAndId);

            m_ExpandedResults.Clear();
            for (int i = 0; i < m_FullSearchTree.Count; i++)
            {
                var item = m_FullSearchTree[i];
                m_VisibleResults.Add(item);
                if (item.HasChildren)
                    m_ExpandedResults.Add(item);
            }
        }

        private void AddAllSearchDescendants(SearcherItem item, HashSet<SearcherItem> visited)
        {
            if (!item.HasChildren)
                return;

            var children = item.Children;
            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (child == null)
                    continue;

                if (visited.Add(child))
                    m_FullSearchTree.Add(child);

                AddAllSearchDescendants(child, visited);
            }
        }

        private void AddExpandedDescendants(SearcherItem parent, HashSet<SearcherItem> allowed)
        {
            if (!parent.HasChildren || !m_ExpandedResults.Contains(parent))
                return;

            var children = parent.Children;
            if (m_Searcher.SortComparison != null)
            {
                var sorted = new List<SearcherItem>(children.Count);
                for (int i = 0; i < children.Count; i++)
                {
                    var child = children[i];
                    if (child != null && (allowed == null || allowed.Contains(child)))
                        sorted.Add(child);
                }

                sorted.Sort(m_Searcher.SortComparison);
                for (int i = 0; i < sorted.Count; i++)
                {
                    m_VisibleResults.Add(sorted[i]);
                    AddExpandedDescendants(sorted[i], allowed);
                }
            }
            else
            {
                for (int i = 0; i < children.Count; i++)
                {
                    var child = children[i];
                    if (child != null && (allowed == null || allowed.Contains(child)))
                    {
                        m_VisibleResults.Add(child);
                        AddExpandedDescendants(child, allowed);
                    }
                }
            }
        }

        private void RegenerateVisibleResultsFromCurrentState()
        {
            m_VisibleResults.Clear();

            if (string.IsNullOrEmpty(m_Text))
            {
                BuildEmptySearchVisibleResults();
                return;
            }

            // Filter m_FullSearchTree by ancestor expansion state
            for (int i = 0; i < m_FullSearchTree.Count; i++)
            {
                var item = m_FullSearchTree[i];
                if (AreAllAncestorsExpanded(item))
                    m_VisibleResults.Add(item);
            }
        }

        private bool AreAllAncestorsExpanded(SearcherItem item)
        {
            var ancestor = item.Parent;
            while (ancestor != null)
            {
                if (!m_ExpandedResults.Contains(ancestor))
                    return false;
                ancestor = ancestor.Parent;
            }
            return true;
        }

        private void RegenerateVisibleResultsAndKeepSelection(SearcherItem anchorItem)
        {
            RegenerateVisibleResultsFromCurrentState();
            int idx = anchorItem != null ? m_VisibleResults.IndexOf(anchorItem) : -1;
            if (idx == -1 && m_VisibleResults.Count > 0)
                idx = 0;
            UpdateListView(idx);
        }

        private void UpdateListView(int selectedIndex)
        {
            if (m_ListView == null)
                return;

            if (!m_ListViewBound || !ReferenceEquals(m_ListView.itemsSource, m_VisibleResults))
            {
                m_RegisteredExpanders.Clear();
                m_ListView.itemsSource = m_VisibleResults;
                m_ListView.Rebuild();
                m_ListViewBound = true;
            }
            else
            {
                m_ListView.RefreshItems();
            }

            if (selectedIndex >= 0 && selectedIndex < m_VisibleResults.Count)
            {
                m_SingleIndexBuffer[0] = selectedIndex;
                m_ListView.SetSelectionWithoutNotify(m_SingleIndexBuffer);
                m_ListView.ScrollToItem(selectedIndex);
                NotifyAdapterSelection(m_VisibleResults[selectedIndex]);
            }
            else
            {
                m_ListView.SetSelectionWithoutNotify(Array.Empty<int>());
                NotifyAdapterSelection(null);
            }
        }

        private void SelectAndScroll(int index)
        {
            if (m_ListView == null || index < 0 || index >= m_VisibleResults.Count)
                return;

            m_SingleIndexBuffer[0] = index;
            m_ListView.SetSelectionWithoutNotify(m_SingleIndexBuffer);
            m_ListView.ScrollToItem(index);
            NotifyAdapterSelection(m_VisibleResults[index]);
        }

        private void NotifyAdapterSelection(SearcherItem item)
        {
            if (m_Searcher?.Adapter == null)
                return;

            m_SelectionBuffer.Clear();
            if (item != null)
                m_SelectionBuffer.Add(item);

            m_Searcher.Adapter.OnSelectionChanged(m_SelectionBuffer);
        }

        private void OnListSelectionChanged(IEnumerable<object> selectedObjects)
        {
            if (m_Searcher?.Adapter == null)
                return;

            m_SelectionBuffer.Clear();
            if (selectedObjects != null)
            {
                foreach (var obj in selectedObjects)
                {
                    if (obj is SearcherItem item)
                        m_SelectionBuffer.Add(item);
                }
            }

            m_Searcher.Adapter.OnSelectionChanged(m_SelectionBuffer);
        }

        private void OnListItemsChosen(IEnumerable<object> chosenObjects)
        {
            if (chosenObjects == null)
                return;

            SearcherItem first = null;
            foreach (var obj in chosenObjects)
            {
                if (obj is SearcherItem item)
                {
                    first = item;
                    break;
                }
            }

            if (first == null)
                return;

            if (m_Searcher != null && m_Searcher.Adapter.MultiSelectEnabled)
            {
                bool select = !m_MultiSelectItems.Contains(first);
                SetMultiSelectRecursive(first, select);
                m_ListView?.RefreshItems();
                return;
            }

            m_AnalyticsDataCallback?.Invoke(new Searcher.AnalyticsEvent(Searcher.AnalyticsEvent.EventType.Picked, m_Text));
            m_SelectionCallback?.Invoke(first);
        }

        private void OnConfirmClicked()
        {
            if (m_MultiSelectItems.Count == 0)
            {
                m_AnalyticsDataCallback?.Invoke(new Searcher.AnalyticsEvent(Searcher.AnalyticsEvent.EventType.Cancelled, m_Text));
                m_SelectionCallback?.Invoke(null);
                return;
            }

            m_AnalyticsDataCallback?.Invoke(new Searcher.AnalyticsEvent(Searcher.AnalyticsEvent.EventType.Picked, m_Text));
            var snapshot = new List<SearcherItem>(m_MultiSelectItems);
            if (m_BatchSelectionCallback != null)
            {
                m_BatchSelectionCallback(snapshot);
                return;
            }

            for (int i = 0; i < snapshot.Count; i++)
                m_SelectionCallback?.Invoke(snapshot[i]);
        }

        private void SetMultiSelectRecursive(SearcherItem item, bool selected)
        {
            if (item == null)
                return;

            if (selected)
                m_MultiSelectItems.Add(item);
            else
                m_MultiSelectItems.Remove(item);

            if (item.HasChildren)
            {
                var children = item.Children;
                for (int i = 0; i < children.Count; i++)
                    SetMultiSelectRecursive(children[i], selected);
            }
        }

        private void UpdateAutoComplete()
        {
            if (m_AutoCompleteLabel == null)
                return;

            if (string.IsNullOrEmpty(m_Text) || m_SuggestedItem == null || string.IsNullOrEmpty(m_SuggestedItem.Name))
            {
                m_AutoCompleteLabel.text = string.Empty;
                return;
            }

            if (m_SearchBox != null && m_SearchBox.cursorIndex != m_Text.Length)
            {
                m_AutoCompleteLabel.text = string.Empty;
                return;
            }

            int lastSpace = m_Text.LastIndexOf(' ');
            int wordStart = lastSpace + 1;
            if (wordStart >= m_Text.Length)
            {
                m_AutoCompleteLabel.text = string.Empty;
                return;
            }

            string currentWord = m_Text.Substring(wordStart);
            string suggestionWord = FindMatchingWord(m_SuggestedItem.Name, currentWord);
            if (suggestionWord == null || suggestionWord.Length <= currentWord.Length)
            {
                m_AutoCompleteLabel.text = string.Empty;
                return;
            }

            m_AutoCompleteLabel.text = m_Text + suggestionWord.Substring(currentWord.Length);
        }

        private static string FindMatchingWord(string itemName, string prefix)
        {
            int len = itemName.Length;
            int idx = 0;
            while (idx < len)
            {
                while (idx < len && itemName[idx] == ' ')
                    idx++;
                if (idx >= len)
                    break;

                int start = idx;
                while (idx < len && itemName[idx] != ' ')
                    idx++;

                int wordLen = idx - start;
                if (wordLen >= prefix.Length &&
                    string.Compare(itemName, start, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    return itemName.Substring(start, wordLen);
                }
            }

            return null;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            switch (evt.keyCode)
            {
                case KeyCode.UpArrow:
                case KeyCode.PageUp:
                    if (m_ListView != null && m_VisibleResults.Count > 0 && m_ListView.selectedIndex > 0)
                        SelectAndScroll(m_ListView.selectedIndex - 1);
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;

                case KeyCode.DownArrow:
                case KeyCode.PageDown:
                    if (m_ListView != null && m_VisibleResults.Count > 0)
                    {
                        if (m_ListView.selectedIndex < 0)
                            SelectAndScroll(0);
                        else if (m_ListView.selectedIndex < m_VisibleResults.Count - 1)
                            SelectAndScroll(m_ListView.selectedIndex + 1);
                    }
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;

                case KeyCode.RightArrow:
                {
                    var selected = GetSelectedItem();
                    if (selected != null && selected.HasChildren && !m_ExpandedResults.Contains(selected))
                    {
                        m_ExpandedResults.Add(selected);
                        RegenerateVisibleResultsAndKeepSelection(selected);
                    }
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;
                }

                case KeyCode.LeftArrow:
                {
                    var selected = GetSelectedItem();
                    if (selected != null)
                    {
                        if (selected.HasChildren && m_ExpandedResults.Contains(selected))
                        {
                            m_ExpandedResults.Remove(selected);
                            RegenerateVisibleResultsAndKeepSelection(selected);
                        }
                        else if (selected.Parent != null)
                        {
                            int parentIdx = m_VisibleResults.IndexOf(selected.Parent);
                            if (parentIdx >= 0)
                                SelectAndScroll(parentIdx);
                        }
                    }
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;
                }

                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                {
                    var selected = GetSelectedItem();
                    if (selected != null)
                    {
                        if (m_Searcher != null && m_Searcher.Adapter.MultiSelectEnabled)
                        {
                            bool select = !m_MultiSelectItems.Contains(selected);
                            SetMultiSelectRecursive(selected, select);
                            m_ListView?.RefreshItems();
                        }
                        else
                        {
                            m_AnalyticsDataCallback?.Invoke(new Searcher.AnalyticsEvent(Searcher.AnalyticsEvent.EventType.Picked, m_Text));
                            m_SelectionCallback?.Invoke(selected);
                        }
                    }
                    else
                    {
                        m_AnalyticsDataCallback?.Invoke(new Searcher.AnalyticsEvent(Searcher.AnalyticsEvent.EventType.Cancelled, m_Text));
                        m_SelectionCallback?.Invoke(null);
                    }
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;
                }

                case KeyCode.Escape:
                    m_AnalyticsDataCallback?.Invoke(new Searcher.AnalyticsEvent(Searcher.AnalyticsEvent.EventType.Cancelled, m_Text));
                    m_SelectionCallback?.Invoke(null);
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;

                case KeyCode.Tab:
                    if (m_AutoCompleteLabel != null && !string.IsNullOrEmpty(m_AutoCompleteLabel.text))
                    {
                        m_Text = m_AutoCompleteLabel.text;
                        m_AutoCompleteLabel.text = string.Empty;
                        if (m_SearchBox != null)
                        {
                            m_SearchBox.SetValueWithoutNotify(m_Text);
                            m_SearchBox.SelectRange(m_Text.Length, m_Text.Length);
                        }
                        Refresh();
                        UpdateAutoComplete();
                    }
                    evt.StopImmediatePropagation();
                    focusController?.IgnoreEvent(evt);
                    break;
            }
        }

        private SearcherItem GetSelectedItem()
        {
            if (m_ListView == null)
                return null;

            int idx = m_ListView.selectedIndex;
            if (idx < 0 || idx >= m_VisibleResults.Count)
                return null;

            return m_VisibleResults[idx];
        }

        private static int CompareByDatabaseAndId(SearcherItem a, SearcherItem b)
        {
            int dbA = a.Database != null ? a.Database.Id : 0;
            int dbB = b.Database != null ? b.Database.Id : 0;
            int dbCmp = dbA - dbB;
            if (dbCmp != 0)
                return dbCmp;

            return a.Id - b.Id;
        }
    }
}
