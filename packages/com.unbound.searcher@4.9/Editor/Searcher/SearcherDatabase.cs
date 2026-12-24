// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using JetBrains.Annotations;

namespace UnityEditor.Searcher
{
    [PublicAPI]
    public class SearcherDatabase : SearcherDatabaseBase
    {
        private const int k_MultiThreadThreshold = 100;
        private const float k_RelativeScoreCutoff = 0.33f;
        private const float k_SingleTokenWeight = 0.8f;
        private const float k_TokenSuiteWeight = 1.0f;
        private const float k_InitialsWeight = 0.5f;
        private const float k_InitialQuerySuiteFactor = 1.25f;

        private static readonly char[] k_QueryTrimChars = { ' ', '\t' };

        private readonly struct TermEntry
        {
            public readonly string Term;
            public readonly float Weight;

            public TermEntry(string term, float weight)
            {
                Term = term;
                Weight = weight;
            }
        }

        private readonly struct ScoredMatch
        {
            public readonly SearcherItem Item;
            public readonly float Score;
            public readonly int Index;

            public ScoredMatch(SearcherItem item, float score, int index)
            {
                Item = item;
                Score = score;
                Index = index;
            }
        }

        private readonly struct TermSlice
        {
            public readonly int Start;
            public readonly int Count;

            public TermSlice(int start, int count)
            {
                Start = start;
                Count = count;
            }
        }

        private Dictionary<string, TermSlice> m_Index;
        private TermEntry[] m_AllTerms;

        public Func<string, SearcherItem, bool> MatchFilter { get; set; }

        public static SearcherDatabase Create(List<SearcherItem> items, string databaseDirectory, bool serializeToFile = true)
        {
            if (serializeToFile && databaseDirectory != null && !Directory.Exists(databaseDirectory))
                Directory.CreateDirectory(databaseDirectory);

            var db = new SearcherDatabase(databaseDirectory, items);
            if (serializeToFile)
                db.SerializeToFile();

            db.BuildIndex();
            return db;
        }

        public static SearcherDatabase Load(string databaseDirectory)
        {
            if (string.IsNullOrEmpty(databaseDirectory) || !Directory.Exists(databaseDirectory))
                throw new InvalidOperationException("databaseDirectory not found.");

            var db = new SearcherDatabase(databaseDirectory, null);
            db.LoadFromFile();
            db.BuildIndex();
            return db;
        }

        public SearcherDatabase(IReadOnlyCollection<SearcherItem> db)
            : base(string.Empty)
        {
            m_ItemList = new List<SearcherItem>(db != null ? db.Count : 0);
            if (db != null)
            {
                int lastId = 0;
                foreach (var item in db)
                    AddItemToIndex(item, ref lastId, null);
            }
        }

        private SearcherDatabase(string databaseDirectory, List<SearcherItem> items)
            : base(databaseDirectory)
        {
            m_ItemList = new List<SearcherItem>(items != null ? items.Count : 0);
            if (items != null)
            {
                int lastId = 0;
                for (int i = 0; i < items.Count; i++)
                    AddItemToIndex(items[i], ref lastId, null);
            }
        }

        public override void BuildIndex()
        {
            int count = m_ItemList != null ? m_ItemList.Count : 0;
            if (m_Index == null)
                m_Index = new Dictionary<string, TermSlice>(count, StringComparer.Ordinal);
            else
                m_Index.Clear();

            m_AllTerms = Array.Empty<TermEntry>();

            if (count == 0)
                return;

            var tokens = new List<string>(16);
            var seenTokens = new HashSet<string>(StringComparer.Ordinal);
            var allTerms = new List<TermEntry>(count * 6);
            var suiteBuilder = new StringBuilder(64);
            var initialsBuilder = new StringBuilder(16);

            for (int i = 0; i < count; i++)
            {
                var item = m_ItemList[i];
                if (item == null)
                    continue;

                string pathKey = (item.Path ?? string.Empty).Trim();
                if (m_Index.ContainsKey(pathKey))
                    continue;

                tokens.Clear();
                seenTokens.Clear();
                int sliceStart = allTerms.Count;

                string itemName = item.Name ?? string.Empty;
                TokenizeInto(itemName, tokens, seenTokens);

                if (item.Synonyms != null && item.Synonyms.Length > 0)
                {
                    for (int s = 0; s < item.Synonyms.Length; s++)
                    {
                        string syn = item.Synonyms[s];
                        if (!string.IsNullOrEmpty(syn))
                            TokenizeInto(syn, tokens, seenTokens);
                    }
                }

                // 4.9.1+: spaceless lowercase full-name token
                if (itemName.Length > 0)
                {
                    string spaceless = BuildSpacelessLower(itemName);
                    if (spaceless.Length > 0)
                        tokens.Add(spaceless);
                }

                // Weighted term emission
                suiteBuilder.Clear();
                for (int t = 0; t < tokens.Count; t++)
                {
                    string lowerToken = ToLowerFast(tokens[t]);
                    if (lowerToken.Length > 1)
                        allTerms.Add(new TermEntry(lowerToken, k_SingleTokenWeight));

                    if (suiteBuilder.Length == 0)
                    {
                        suiteBuilder.Append(lowerToken);
                    }
                    else
                    {
                        suiteBuilder.Append(' ');
                        suiteBuilder.Append(lowerToken);
                        allTerms.Add(new TermEntry(suiteBuilder.ToString(), k_TokenSuiteWeight));
                    }
                }

                // Uppercase initials abbreviation (\p{Lu})
                initialsBuilder.Clear();
                for (int c = 0; c < itemName.Length; c++)
                {
                    char ch = itemName[c];
                    if (char.IsUpper(ch))
                        initialsBuilder.Append(char.ToLower(ch));
                }

                if (initialsBuilder.Length > 0)
                    allTerms.Add(new TermEntry(initialsBuilder.ToString(), k_InitialsWeight));

                m_Index.Add(pathKey, new TermSlice(sliceStart, allTerms.Count - sliceStart));
            }

            m_AllTerms = allTerms.Count > 0 ? allTerms.ToArray() : Array.Empty<TermEntry>();
        }

        public override List<SearcherItem> Search(string query, out float localMaxScore)
        {
            if (query == null)
                throw new NullReferenceException("Search query cannot be null.");

            localMaxScore = 0f;

            if (m_ItemList == null || m_ItemList.Count == 0)
                return new List<SearcherItem>();

            string trimmedQuery = query.Trim(k_QueryTrimChars);
            if (trimmedQuery.Length == 0)
            {
                if (MatchFilter == null)
                    return m_ItemList;

                return FilterEmptyQuery(trimmedQuery);
            }

            var tokenizedQuery = TokenizeQueryLower(trimmedQuery);

            if (m_ItemList.Count > k_MultiThreadThreshold && Environment.ProcessorCount > 1)
                return SearchParallel(trimmedQuery, tokenizedQuery, out localMaxScore);

            return SearchSingleThreaded(trimmedQuery, tokenizedQuery, out localMaxScore);
        }

        protected virtual bool Match(string query, IReadOnlyList<string> tokenizedQuery, SearcherItem item, out float score)
        {
            bool filter = MatchFilter == null || MatchFilter(query, item);
            if (!filter)
            {
                score = 0f;
                return false;
            }

            string trimmedPath = (item.Path ?? string.Empty).Trim();
            if (trimmedPath.Length == 0)
            {
                if (tokenizedQuery == null || tokenizedQuery.Count == 0)
                {
                    score = 1f;
                    return true;
                }

                score = 0f;
                return false;
            }

            if (m_Index == null || tokenizedQuery == null || tokenizedQuery.Count == 0)
            {
                score = 0f;
                return false;
            }

            if (!m_Index.TryGetValue(trimmedPath, out var slice) || slice.Count == 0 || m_AllTerms == null)
            {
                score = 0f;
                return false;
            }

            float maxScore = 0f;
            int tokenCount = tokenizedQuery.Count;
            int sliceEnd = slice.Start + slice.Count;

            for (int t = slice.Start; t < sliceEnd; t++)
            {
                string term = m_AllTerms[t].Term;
                int termLen = term.Length;
                if (termLen == 0)
                    continue;

                float weight = m_AllTerms[t].Weight;
                float scoreForTerm = 0f;
                float querySuiteFactor = k_InitialQuerySuiteFactor;
                bool suiteStillMatches = true;
                int suitePos = 0;

                for (int qIdx = 0; qIdx < tokenCount; qIdx++)
                {
                    string q = tokenizedQuery[qIdx];
                    int qLen = q.Length;
                    if (qLen == 0)
                    {
                        querySuiteFactor *= querySuiteFactor;
                        continue;
                    }

                    if (StartsWithAt(term, 0, q))
                        scoreForTerm += weight * qLen / termLen;

                    if (qIdx > 0)
                    {
                        if (suiteStillMatches)
                        {
                            if (suitePos < termLen && term[suitePos] == ' ' && StartsWithAt(term, suitePos + 1, q))
                            {
                                suitePos += 1 + qLen;
                                scoreForTerm += weight * querySuiteFactor * suitePos / termLen;
                            }
                            else
                            {
                                suiteStillMatches = false;
                            }
                        }
                    }
                    else
                    {
                        if (StartsWithAt(term, 0, q))
                            suitePos = qLen;
                        else
                            suiteStillMatches = false;
                    }

                    querySuiteFactor *= querySuiteFactor;
                }

                if (scoreForTerm > maxScore)
                    maxScore = scoreForTerm;
            }

            score = maxScore;
            return score > 0f;
        }

        private List<SearcherItem> FilterEmptyQuery(string trimmedQuery)
        {
            int count = m_ItemList.Count;
            var filter = MatchFilter;

            if (count <= k_MultiThreadThreshold || Environment.ProcessorCount <= 1)
            {
                var results = new List<SearcherItem>();
                for (int i = 0; i < count; i++)
                {
                    var item = m_ItemList[i];
                    if (filter(trimmedQuery, item))
                        results.Add(item);
                }
                return results;
            }

            int workerCount = Math.Min(Environment.ProcessorCount, Math.Max(2, count / k_MultiThreadThreshold));
            var buckets = new List<SearcherItem>[workerCount];
            int chunkSize = (count + workerCount - 1) / workerCount;

            Parallel.For(0, workerCount, worker =>
            {
                int start = worker * chunkSize;
                int end = Math.Min(start + chunkSize, count);
                if (start >= end)
                    return;

                var local = new List<SearcherItem>();
                for (int i = start; i < end; i++)
                {
                    var item = m_ItemList[i];
                    if (filter(trimmedQuery, item))
                        local.Add(item);
                }
                buckets[worker] = local;
            });

            int total = 0;
            for (int w = 0; w < workerCount; w++)
            {
                if (buckets[w] != null)
                    total += buckets[w].Count;
            }

            var combined = new List<SearcherItem>(total);
            for (int w = 0; w < workerCount; w++)
            {
                if (buckets[w] != null)
                    combined.AddRange(buckets[w]);
            }
            return combined;
        }

        private List<SearcherItem> SearchSingleThreaded(string trimmedQuery, List<string> tokenizedQuery, out float localMaxScore)
        {
            int count = m_ItemList.Count;
            var matches = new List<ScoredMatch>();
            SearcherItem maxItem = null;
            float maxScore = 0f;
            int maxIndex = -1;

            for (int i = 0; i < count; i++)
            {
                var item = m_ItemList[i];
                if (Match(trimmedQuery, tokenizedQuery, item, out float score))
                {
                    matches.Add(new ScoredMatch(item, score, i));
                    if (score > maxScore)
                    {
                        maxScore = score;
                        maxItem = item;
                        maxIndex = i;
                    }
                }
            }

            localMaxScore = maxScore;
            if (maxItem == null || maxScore <= 0f)
                return new List<SearcherItem>();

            var results = new List<SearcherItem>(matches.Count);
            results.Add(maxItem);

            for (int i = 0; i < matches.Count; i++)
            {
                var m = matches[i];
                if (m.Index != maxIndex && m.Score / maxScore > k_RelativeScoreCutoff)
                    results.Add(m.Item);
            }

            return results;
        }

        private List<SearcherItem> SearchParallel(string trimmedQuery, List<string> tokenizedQuery, out float localMaxScore)
        {
            int count = m_ItemList.Count;
            int workerCount = Math.Min(Environment.ProcessorCount, Math.Max(2, count / k_MultiThreadThreshold));
            int chunkSize = (count + workerCount - 1) / workerCount;

            var buckets = new List<ScoredMatch>[workerCount];
            var localBestItems = new SearcherItem[workerCount];
            var localBestScores = new float[workerCount];
            var localBestIndices = new int[workerCount];

            Parallel.For(0, workerCount, worker =>
            {
                int start = worker * chunkSize;
                int end = Math.Min(start + chunkSize, count);
                if (start >= end)
                    return;

                List<ScoredMatch> local = null;
                SearcherItem bestItem = null;
                float bestScore = 0f;
                int bestIndex = -1;

                for (int i = start; i < end; i++)
                {
                    var item = m_ItemList[i];
                    if (Match(trimmedQuery, tokenizedQuery, item, out float score))
                    {
                        if (local == null)
                            local = new List<ScoredMatch>();
                        local.Add(new ScoredMatch(item, score, i));

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestItem = item;
                            bestIndex = i;
                        }
                    }
                }

                buckets[worker] = local;
                localBestItems[worker] = bestItem;
                localBestScores[worker] = bestScore;
                localBestIndices[worker] = bestIndex;
            });

            SearcherItem globalBestItem = null;
            float globalBestScore = 0f;
            int globalBestIndex = -1;
            int totalMatches = 0;

            for (int w = 0; w < workerCount; w++)
            {
                if (buckets[w] != null)
                    totalMatches += buckets[w].Count;

                if (localBestItems[w] != null && localBestScores[w] > globalBestScore)
                {
                    globalBestScore = localBestScores[w];
                    globalBestItem = localBestItems[w];
                    globalBestIndex = localBestIndices[w];
                }
            }

            localMaxScore = globalBestScore;
            if (globalBestItem == null || globalBestScore <= 0f)
                return new List<SearcherItem>();

            var results = new List<SearcherItem>(totalMatches);
            results.Add(globalBestItem);

            for (int w = 0; w < workerCount; w++)
            {
                var bucket = buckets[w];
                if (bucket == null)
                    continue;

                for (int i = 0; i < bucket.Count; i++)
                {
                    var m = bucket[i];
                    if (m.Index != globalBestIndex && m.Score / globalBestScore > k_RelativeScoreCutoff)
                        results.Add(m.Item);
                }
            }

            return results;
        }

        private static bool StartsWithAt(string text, int offset, string prefix)
        {
            int prefixLen = prefix.Length;
            if (offset + prefixLen > text.Length)
                return false;

            for (int i = 0; i < prefixLen; i++)
            {
                if (text[offset + i] != prefix[i])
                    return false;
            }
            return true;
        }

        private static bool IsWordChar(char c)
        {
            if (c < 128)
            {
                return (c >= 'a' && c <= 'z')
                    || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9')
                    || c == '_';
            }

            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            return category == UnicodeCategory.UppercaseLetter
                || category == UnicodeCategory.LowercaseLetter
                || category == UnicodeCategory.TitlecaseLetter
                || category == UnicodeCategory.ModifierLetter
                || category == UnicodeCategory.OtherLetter
                || category == UnicodeCategory.NonSpacingMark
                || category == UnicodeCategory.DecimalDigitNumber
                || category == UnicodeCategory.ConnectorPunctuation;
        }

        private static string BuildSpacelessLower(string s)
        {
            int len = s.Length;
            bool hasSpaceOrUpper = false;
            for (int i = 0; i < len; i++)
            {
                char c = s[i];
                if (c == ' ' || char.IsUpper(c))
                {
                    hasSpaceOrUpper = true;
                    break;
                }
            }

            if (!hasSpaceOrUpper)
                return s;

            var sb = new StringBuilder(len);
            for (int i = 0; i < len; i++)
            {
                char c = s[i];
                if (c != ' ')
                    sb.Append(char.ToLower(c));
            }
            return sb.ToString();
        }

        private static string ToLowerFast(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsUpper(s[i]))
                    return s.ToLower();
            }
            return s;
        }

        private static List<string> TokenizeQueryLower(string query)
        {
            var tokens = new List<string>(8);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            TokenizeInto(query, tokens, seen);
            for (int i = 0; i < tokens.Count; i++)
                tokens[i] = ToLowerFast(tokens[i]);
            return tokens;
        }

        private static void TokenizeInto(string text, List<string> tokens, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(text))
                return;

            int len = text.Length;
            int idx = 0;

            while (idx < len)
            {
                while (idx < len && !IsWordChar(text[idx]))
                    idx++;

                if (idx >= len)
                    break;

                int wordStart = idx;
                while (idx < len && IsWordChar(text[idx]))
                    idx++;

                int wordEnd = idx;
                int pos = wordStart;

                // Leading non-uppercase segment if word starts with non-uppercase char
                if (pos < wordEnd && !char.IsUpper(text[pos]))
                {
                    int segStart = pos;
                    while (pos < wordEnd && !char.IsUpper(text[pos]))
                        pos++;
                    AddUniqueTrimmedToken(text, segStart, pos - segStart, tokens, seen);
                }

                // CamelCase runs: \p{Lu}+\P{Lu}*
                while (pos < wordEnd)
                {
                    int segStart = pos;
                    while (pos < wordEnd && char.IsUpper(text[pos]))
                        pos++;
                    while (pos < wordEnd && !char.IsUpper(text[pos]))
                        pos++;
                    AddUniqueTrimmedToken(text, segStart, pos - segStart, tokens, seen);
                }
            }
        }

        private static void AddUniqueTrimmedToken(string source, int start, int length, List<string> tokens, HashSet<string> seen)
        {
            int end = start + length;
            while (start < end && char.IsWhiteSpace(source[start]))
                start++;
            while (end > start && char.IsWhiteSpace(source[end - 1]))
                end--;

            int trimmedLen = end - start;
            if (trimmedLen <= 0)
                return;

            string token = source.Substring(start, trimmedLen);
            if (seen.Add(token))
                tokens.Add(token);
        }
    }
}
