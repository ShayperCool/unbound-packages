// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEngine.UIElements;

namespace UnityEditor.Searcher
{
    internal static class SearcherHighlighter
    {
        public static void HighlightTextBasedOnQuery(VisualElement container, string text, string query)
        {
            if (container == null || string.IsNullOrEmpty(text))
                return;

            if (string.IsNullOrWhiteSpace(query))
            {
                container.Add(new Label(text));
                return;
            }

            int textLen = text.Length;
            Span<bool> mask = textLen <= 256 ? stackalloc bool[textLen] : new bool[textLen];
            mask.Clear();

            ReadOnlySpan<char> textSpan = text.AsSpan();
            ReadOnlySpan<char> querySpan = query.AsSpan();

            bool anyMatch = false;
            int qLen = querySpan.Length;
            int qPos = 0;

            while (qPos < qLen)
            {
                while (qPos < qLen && querySpan[qPos] == ' ')
                    qPos++;

                if (qPos >= qLen)
                    break;

                int tokStart = qPos;
                while (qPos < qLen && querySpan[qPos] != ' ')
                    qPos++;

                int tokLen = qPos - tokStart;
                ReadOnlySpan<char> token = querySpan.Slice(tokStart, tokLen);

                int searchFrom = 0;
                while (searchFrom <= textLen - tokLen)
                {
                    int relIdx = textSpan.Slice(searchFrom).IndexOf(token, StringComparison.OrdinalIgnoreCase);
                    if (relIdx < 0)
                        break;

                    int matchStart = searchFrom + relIdx;
                    int matchEnd = matchStart + tokLen;
                    for (int i = matchStart; i < matchEnd; i++)
                        mask[i] = true;

                    anyMatch = true;
                    searchFrom = matchStart + 1;
                }
            }

            if (!anyMatch)
            {
                container.Add(new Label(text));
                return;
            }

            int runStart = 0;
            while (runStart < textLen)
            {
                bool isHighlighted = mask[runStart];
                int runEnd = runStart + 1;
                while (runEnd < textLen && mask[runEnd] == isHighlighted)
                    runEnd++;

                var label = new Label(text.Substring(runStart, runEnd - runStart));
#if UNITY_6000_0_OR_NEWER
                label.style.whiteSpace = WhiteSpace.Pre;
#endif
                if (isHighlighted)
                    label.AddToClassList("Highlighted");

                container.Add(label);
                runStart = runEnd;
            }
        }
    }
}
