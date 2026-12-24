// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace UnityEditor.Searcher
{
    [PublicAPI]
    public static class SearcherTreeUtility
    {
        public static List<SearcherItem> CreateFromFlatList(List<SearcherItem> items)
        {
            var roots = new List<SearcherItem>();
            if (items == null || items.Count == 0)
                return roots;

            var rootLookup = new Dictionary<string, SearcherItem>(StringComparer.Ordinal);
            var childLookups = new Dictionary<SearcherItem, Dictionary<string, SearcherItem>>();

            for (int i = 0; i < items.Count; i++)
            {
                var input = items[i];
                if (input == null || input.Name == null)
                    continue;

                string[] segments = input.Name.Split('/');
                if (segments.Length == 0)
                    continue;

                string rootSegment = segments[0];
                if (!rootLookup.TryGetValue(rootSegment, out var current))
                {
                    current = new SearcherItem(rootSegment);
                    rootLookup.Add(rootSegment, current);
                    roots.Add(current);
                }

                for (int s = 1; s < segments.Length; s++)
                {
                    string seg = segments[s];
                    if (!childLookups.TryGetValue(current, out var map))
                    {
                        map = new Dictionary<string, SearcherItem>(StringComparer.Ordinal);
                        childLookups.Add(current, map);
                    }

                    if (!map.TryGetValue(seg, out var next))
                    {
                        next = new SearcherItem(seg);
                        current.AddChild(next);
                        map.Add(seg, next);
                    }

                    current = next;
                }

                current.UserData = input.UserData;
                current.Icon = input.Icon;
            }

            return roots;
        }
    }
}
