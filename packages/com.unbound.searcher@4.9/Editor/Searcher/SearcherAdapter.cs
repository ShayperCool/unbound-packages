// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditor.Searcher
{
    public enum ItemExpanderState
    {
        Hidden = 0,
        Collapsed = 1,
        Expanded = 2
    }

    [PublicAPI]
    public interface ISearcherAdapter
    {
        string Title { get; }
        bool HasDetailsPanel { get; }
        bool AddAllChildResults { get; }
        bool MultiSelectEnabled { get; }
        float InitialSplitterDetailRatio { get; }

        VisualElement MakeItem();
        VisualElement Bind(VisualElement target, SearcherItem item, ItemExpanderState expanderState, string text);
        void InitDetailsPanel(VisualElement detailsPanel);
        void OnSelectionChanged(IEnumerable<SearcherItem> items);
        SearcherItem OnSearchResultsFilter(IEnumerable<SearcherItem> searchResults, string searchQuery);
    }

    [PublicAPI]
    public class SearcherAdapter : ISearcherAdapter
    {
        private const int k_IndentDepthFactor = 15;

        private VisualTreeAsset m_DefaultItemTemplate;
        private Label m_DetailsLabel;

        public virtual string Title { get; }
        public virtual bool HasDetailsPanel => true;
        public virtual bool AddAllChildResults => true;
        public virtual bool MultiSelectEnabled => false;
        public virtual float InitialSplitterDetailRatio => 1.0f;

        public SearcherAdapter(string title)
        {
            Title = title;
            m_DefaultItemTemplate = Resources.Load<VisualTreeAsset>("SearcherItem");
        }

        public virtual VisualElement MakeItem()
        {
            if (m_DefaultItemTemplate == null)
                m_DefaultItemTemplate = Resources.Load<VisualTreeAsset>("SearcherItem");

            return m_DefaultItemTemplate.CloneTree();
        }

        public virtual VisualElement Bind(VisualElement element, SearcherItem item, ItemExpanderState expanderState, string query)
        {
            var indent = element.Q<VisualElement>("itemIndent");
            if (indent != null)
                indent.style.width = item.Depth * k_IndentDepthFactor;

            var expander = element.Q<VisualElement>("itemChildExpander");
            if (expander != null)
            {
                var icon = expander.Q<VisualElement>("expanderIcon");
                if (icon != null)
                {
                    icon.ClearClassList();
                    switch (expanderState)
                    {
                        case ItemExpanderState.Expanded:
                            icon.AddToClassList("Expanded");
                            break;
                        case ItemExpanderState.Collapsed:
                            icon.AddToClassList("Collapsed");
                            break;
                    }
                }
            }

            var labelsContainer = element.Q<VisualElement>("labelsContainer");
            if (labelsContainer != null)
            {
                labelsContainer.Clear();
                if (string.IsNullOrWhiteSpace(query))
                    labelsContainer.Add(new Label(item.Name));
                else
                    SearcherHighlighter.HighlightTextBasedOnQuery(labelsContainer, item.Name, query);
            }

            var itemIcon = element.Q<VisualElement>("itemIconVisualElement");
            if (itemIcon != null)
            {
                itemIcon.style.backgroundImage = item.Icon;
                itemIcon.style.display = (item.Icon == null && item.CollapseEmptyIcon)
                    ? DisplayStyle.None
                    : DisplayStyle.Flex;
            }

            element.userData = item;
            element.name = "smartSearchItem";
            return expander;
        }

        public virtual void InitDetailsPanel(VisualElement detailsPanel)
        {
            m_DetailsLabel = new Label();
            detailsPanel.Add(m_DetailsLabel);
        }

        public virtual void OnSelectionChanged(IEnumerable<SearcherItem> items)
        {
            if (m_DetailsLabel == null)
                return;

            SearcherItem first = null;
            if (items != null)
            {
                foreach (var item in items)
                {
                    first = item;
                    break;
                }
            }

            m_DetailsLabel.text = first != null ? first.Help : "No results";
        }

        public virtual SearcherItem OnSearchResultsFilter(IEnumerable<SearcherItem> searchResults, string searchQuery)
        {
            return new SearcherItem(string.Empty);
        }
    }
}
