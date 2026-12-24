// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace UnityEditor.Searcher
{
    [PublicAPI]
    public class Searcher
    {
        [PublicAPI]
        public class AnalyticsEvent
        {
            [PublicAPI]
            public enum EventType
            {
                Pending = 0,
                Picked = 1,
                Cancelled = 2
            }

            public readonly EventType eventType;
            public readonly string currentSearchFieldText;

            public AnalyticsEvent(EventType eventType, string currentSearchFieldText)
            {
                this.eventType = eventType;
                this.currentSearchFieldText = currentSearchFieldText;
            }
        }

        private readonly List<SearcherDatabaseBase> m_Databases;

        public ISearcherAdapter Adapter { get; }
        public Comparison<SearcherItem> SortComparison { get; set; }

        public Searcher(SearcherDatabaseBase database, string title)
            : this(new[] { database }, title)
        {
        }

        public Searcher(IEnumerable<SearcherDatabaseBase> databases, string title)
            : this(databases, new SearcherAdapter(title))
        {
        }

        public Searcher(SearcherDatabaseBase database, ISearcherAdapter adapter = null)
            : this(new[] { database }, adapter)
        {
        }

        public Searcher(IEnumerable<SearcherDatabaseBase> databases, ISearcherAdapter adapter = null)
        {
            m_Databases = new List<SearcherDatabaseBase>();
            if (databases != null)
            {
                int dbId = 0;
                foreach (var db in databases)
                {
                    if (db == null)
                        continue;

                    db.OverwriteId(dbId++);
                    m_Databases.Add(db);
                }
            }

            Adapter = adapter ?? new SearcherAdapter(string.Empty);
        }

        public void BuildIndices()
        {
            for (int i = 0; i < m_Databases.Count; i++)
                m_Databases[i].BuildIndex();
        }

        public IEnumerable<SearcherItem> Search(string query)
        {
            if (query == null)
                throw new NullReferenceException("Search query cannot be null.");

            string lowerQuery = query.ToLower();
            var results = new List<SearcherItem>();
            float maxScore = 0f;

            for (int i = 0; i < m_Databases.Count; i++)
            {
                var localResults = m_Databases[i].Search(lowerQuery, out float localMaxScore);
                if (localResults == null || localResults.Count == 0)
                    continue;

                if (localMaxScore > maxScore)
                {
                    if (results.Count > 0)
                    {
                        results.Add(results[0]);
                        results[0] = localResults[0];
                    }
                    else
                    {
                        results.Add(localResults[0]);
                    }

                    for (int j = 1; j < localResults.Count; j++)
                        results.Add(localResults[j]);

                    maxScore = localMaxScore;
                }
                else
                {
                    results.AddRange(localResults);
                }
            }

            return results;
        }
    }
}
