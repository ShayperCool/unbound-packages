// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.Android;
using UnityEngine;

namespace IAPResolver
{
    /// <summary>
    /// Injects the Google Play Billing Library dependency into the generated Android
    /// Gradle module (<c>build.gradle</c> or <c>build.gradle.kts</c>) when not already declared.
    /// </summary>
    public sealed class IAPAndroidDependencies : IPostGenerateGradleAndroidProject
    {
        public const string BillingLibraryGroup = "com.android.billingclient";
        public const string BillingLibraryArtifact = "billing";
        public const string BillingLibraryVersion = "8.3.0";
        public const string GooglePlayBillingArtifact =
            BillingLibraryGroup + ":" + BillingLibraryArtifact + ":" + BillingLibraryVersion;

        private const string BillingCoordinatePrefix = BillingLibraryGroup + ":" + BillingLibraryArtifact;
        private static readonly UTF8Encoding s_Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private readonly struct BraceRange
        {
            public readonly int OpenBraceIndex;
            public readonly int CloseBraceIndex;

            public BraceRange(int openBraceIndex, int closeBraceIndex)
            {
                OpenBraceIndex = openBraceIndex;
                CloseBraceIndex = closeBraceIndex;
            }
        }

        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            string gradlePath = Path.Combine(path, "build.gradle");
            bool isKotlinDsl = false;
            if (!File.Exists(gradlePath))
            {
                string kotlinGradlePath = Path.Combine(path, "build.gradle.kts");
                if (File.Exists(kotlinGradlePath))
                {
                    gradlePath = kotlinGradlePath;
                    isKotlinDsl = true;
                }
                else
                {
                    Debug.LogWarning(
                        $"[IAPResolver] Skipping Google Play Billing Gradle injection: no build.gradle or build.gradle.kts found in '{path}'.");
                    return;
                }
            }

            string content = File.ReadAllText(gradlePath, Encoding.UTF8);
            string updated = EnsureBillingDependency(content, GooglePlayBillingArtifact, isKotlinDsl);
            if (!string.Equals(content, updated, StringComparison.Ordinal))
            {
                File.WriteAllText(gradlePath, updated, s_Utf8NoBom);
            }
        }

        internal static string EnsureBillingDependency(string content, string artifact, bool isKotlinDsl)
        {
            if (content == null)
            {
                content = string.Empty;
            }

            List<BraceRange> topLevelDependencies = FindTopLevelDependenciesBlocks(content, isKotlinDsl);
            for (int i = 0; i < topLevelDependencies.Count; i++)
            {
                BraceRange range = topLevelDependencies[i];
                if (HasUncommentedBillingDependencyInRange(
                        content,
                        range.OpenBraceIndex + 1,
                        range.CloseBraceIndex,
                        isKotlinDsl))
                {
                    return content;
                }
            }

            string newLine = content.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            string dependencyStatement = isKotlinDsl
                ? $"implementation(\"{artifact}\")"
                : $"implementation '{artifact}'";

            if (topLevelDependencies.Count > 0)
            {
                BraceRange target = topLevelDependencies[0];
                return InsertIntoDependenciesBlock(
                    content,
                    target.OpenBraceIndex,
                    target.CloseBraceIndex,
                    dependencyStatement,
                    newLine);
            }

            return AppendDependenciesBlock(content, dependencyStatement, newLine);
        }

        private static bool HasUncommentedBillingDependencyInRange(
            string text,
            int rangeStart,
            int rangeEnd,
            bool isKotlinDsl)
        {
            int i = rangeStart;
            while (i < rangeEnd)
            {
                char c = text[i];

                if (c == '/' && i + 1 < rangeEnd)
                {
                    if (text[i + 1] == '/')
                    {
                        i = SkipLineComment(text, i, rangeEnd);
                        continue;
                    }

                    if (text[i + 1] == '*')
                    {
                        i = SkipBlockComment(text, i, rangeEnd);
                        continue;
                    }
                }

                if (c == '\'' || c == '"')
                {
                    int start = i;
                    int end = SkipStringLiteral(text, i, rangeEnd, isKotlinDsl);
                    if (ContainsBillingCoordinate(text, start, end))
                    {
                        return true;
                    }

                    i = end;
                    continue;
                }

                i++;
            }

            return false;
        }

        private static bool ContainsBillingCoordinate(string text, int start, int end)
        {
            int searchStart = start;
            int prefixLen = BillingCoordinatePrefix.Length;
            while (searchStart < end)
            {
                int found = text.IndexOf(BillingCoordinatePrefix, searchStart, end - searchStart, StringComparison.Ordinal);
                if (found < 0)
                {
                    return false;
                }

                bool boundaryBefore = found == start || !IsCoordinateChar(text[found - 1]);
                int afterIndex = found + prefixLen;
                bool boundaryAfter = afterIndex >= end
                    || text[afterIndex] == ':'
                    || text[afterIndex] == '@'
                    || text[afterIndex] == '\''
                    || text[afterIndex] == '"'
                    || char.IsWhiteSpace(text[afterIndex]);

                if (boundaryBefore && boundaryAfter)
                {
                    return true;
                }

                searchStart = found + 1;
            }

            return false;
        }

        private static bool IsCoordinateChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-';
        }

        private static List<BraceRange> FindTopLevelDependenciesBlocks(string text, bool isKotlinDsl)
        {
            var results = new List<BraceRange>();
            const string keyword = "dependencies";
            int length = text.Length;
            int braceDepth = 0;
            int i = 0;

            while (i < length)
            {
                char c = text[i];

                if (c == '/' && i + 1 < length)
                {
                    if (text[i + 1] == '/')
                    {
                        i = SkipLineComment(text, i, length);
                        continue;
                    }

                    if (text[i + 1] == '*')
                    {
                        i = SkipBlockComment(text, i, length);
                        continue;
                    }
                }

                if (c == '\'' || c == '"')
                {
                    i = SkipStringLiteral(text, i, length, isKotlinDsl);
                    continue;
                }

                if (c == '{')
                {
                    braceDepth++;
                    i++;
                    continue;
                }

                if (c == '}')
                {
                    if (braceDepth > 0)
                    {
                        braceDepth--;
                    }

                    i++;
                    continue;
                }

                if (braceDepth == 0
                    && c == 'd'
                    && i + keyword.Length <= length
                    && string.Compare(text, i, keyword, 0, keyword.Length, StringComparison.Ordinal) == 0
                    && (i == 0 || !IsIdentifierChar(text[i - 1]))
                    && (i + keyword.Length == length || !IsIdentifierChar(text[i + keyword.Length])))
                {
                    int cursor = SkipWhitespaceAndComments(text, i + keyword.Length, length);
                    if (cursor < length && text[cursor] == '{')
                    {
                        int matchingClose = FindMatchingCloseBrace(text, cursor, isKotlinDsl);
                        if (matchingClose > cursor)
                        {
                            results.Add(new BraceRange(cursor, matchingClose));
                            i = matchingClose + 1;
                            continue;
                        }
                    }

                    i += keyword.Length;
                    continue;
                }

                i++;
            }

            return results;
        }

        private static int FindMatchingCloseBrace(string text, int openBraceIndex, bool isKotlinDsl)
        {
            int length = text.Length;
            int depth = 0;
            int i = openBraceIndex;

            while (i < length)
            {
                char c = text[i];

                if (c == '/' && i + 1 < length)
                {
                    if (text[i + 1] == '/')
                    {
                        i = SkipLineComment(text, i, length);
                        continue;
                    }

                    if (text[i + 1] == '*')
                    {
                        i = SkipBlockComment(text, i, length);
                        continue;
                    }
                }

                if (c == '\'' || c == '"')
                {
                    i = SkipStringLiteral(text, i, length, isKotlinDsl);
                    continue;
                }

                if (c == '{')
                {
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }

                i++;
            }

            return -1;
        }

        private static string InsertIntoDependenciesBlock(
            string content,
            int openBraceIndex,
            int closeBraceIndex,
            string dependencyStatement,
            string newLine)
        {
            string indent = DetectBlockIndentation(content, openBraceIndex, closeBraceIndex);

            int lineStart = closeBraceIndex;
            while (lineStart > openBraceIndex + 1 && (content[lineStart - 1] == ' ' || content[lineStart - 1] == '\t'))
            {
                lineStart--;
            }

            bool closeBraceOnOwnLine = lineStart > openBraceIndex && content[lineStart - 1] == '\n';
            if (closeBraceOnOwnLine)
            {
                string insertion = indent + dependencyStatement + newLine;
                return content.Insert(lineStart, insertion);
            }

            bool isMultiLineBlock = content.IndexOf('\n', openBraceIndex + 1, closeBraceIndex - openBraceIndex - 1) >= 0;
            if (isMultiLineBlock)
            {
                string insertion = newLine + indent + dependencyStatement + newLine;
                return content.Insert(closeBraceIndex, insertion);
            }

            // Single-line block such as "dependencies {}" or "dependencies { implementation 'a:b:1' }".
            string innerTrimmed = content.Substring(openBraceIndex + 1, closeBraceIndex - openBraceIndex - 1).Trim();
            var sb = new StringBuilder(content.Length + dependencyStatement.Length + 16);
            sb.Append(content, 0, openBraceIndex + 1);
            sb.Append(newLine);
            if (innerTrimmed.Length > 0)
            {
                sb.Append(indent);
                sb.Append(innerTrimmed);
                sb.Append(newLine);
            }
            sb.Append(indent);
            sb.Append(dependencyStatement);
            sb.Append(newLine);
            sb.Append(content, closeBraceIndex, content.Length - closeBraceIndex);
            return sb.ToString();
        }

        private static string DetectBlockIndentation(string content, int openBraceIndex, int closeBraceIndex)
        {
            int pos = openBraceIndex + 1;
            while (pos < closeBraceIndex)
            {
                int nextNewLine = content.IndexOf('\n', pos);
                if (nextNewLine < 0 || nextNewLine >= closeBraceIndex)
                {
                    break;
                }

                int lineStart = nextNewLine + 1;
                int indentEnd = lineStart;
                while (indentEnd < closeBraceIndex && (content[indentEnd] == ' ' || content[indentEnd] == '\t'))
                {
                    indentEnd++;
                }

                if (indentEnd < closeBraceIndex && content[indentEnd] != '\r' && content[indentEnd] != '\n')
                {
                    if (indentEnd > lineStart)
                    {
                        return content.Substring(lineStart, indentEnd - lineStart);
                    }
                }

                pos = lineStart;
            }

            return "    ";
        }

        private static string AppendDependenciesBlock(string content, string dependencyStatement, string newLine)
        {
            var sb = new StringBuilder(content.Length + dependencyStatement.Length + 40);
            sb.Append(content);

            if (content.Length > 0)
            {
                if (!content.EndsWith("\n", StringComparison.Ordinal))
                {
                    sb.Append(newLine);
                }

                sb.Append(newLine);
            }

            sb.Append("dependencies {");
            sb.Append(newLine);
            sb.Append("    ");
            sb.Append(dependencyStatement);
            sb.Append(newLine);
            sb.Append('}');
            sb.Append(newLine);
            return sb.ToString();
        }

        private static bool IsIdentifierChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_' || c == '$' || c == '.';
        }

        private static int SkipWhitespaceAndComments(string text, int index, int limit)
        {
            int i = index;
            while (i < limit)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    i++;
                    continue;
                }

                if (text[i] == '/' && i + 1 < limit)
                {
                    if (text[i + 1] == '/')
                    {
                        i = SkipLineComment(text, i, limit);
                        continue;
                    }

                    if (text[i + 1] == '*')
                    {
                        i = SkipBlockComment(text, i, limit);
                        continue;
                    }
                }

                break;
            }

            return i;
        }

        private static int SkipLineComment(string text, int index, int limit)
        {
            int newline = text.IndexOf('\n', index + 2, limit - (index + 2));
            return newline < 0 ? limit : newline + 1;
        }

        private static int SkipBlockComment(string text, int index, int limit)
        {
            int end = text.IndexOf("*/", index + 2, limit - (index + 2), StringComparison.Ordinal);
            return end < 0 ? limit : end + 2;
        }

        private static int SkipStringLiteral(string text, int index, int limit, bool isKotlinDsl)
        {
            char quote = text[index];

            // Triple-quoted string: Groovy supports '''...''' and """...""" (with backslash escapes);
            // Kotlin supports raw """...""" strings where backslashes do not escape quotes.
            bool allowTripleQuote = !isKotlinDsl || quote == '"';
            if (allowTripleQuote && index + 2 < limit && text[index + 1] == quote && text[index + 2] == quote)
            {
                int i = index + 3;
                while (i + 2 < limit)
                {
                    if (!isKotlinDsl && text[i] == '\\' && i + 1 < limit)
                    {
                        i += 2;
                        continue;
                    }

                    if (text[i] == quote && text[i + 1] == quote && text[i + 2] == quote)
                    {
                        return i + 3;
                    }

                    i++;
                }

                return limit;
            }

            int cursor = index + 1;
            while (cursor < limit)
            {
                char c = text[cursor];
                if (c == '\\' && cursor + 1 < limit)
                {
                    cursor += 2;
                    continue;
                }

                if (c == quote)
                {
                    return cursor + 1;
                }

                if (c == '\n')
                {
                    return cursor + 1;
                }

                cursor++;
            }

            return limit;
        }
    }
}

namespace UnityEditor.Purchasing
{
    internal static class IAPResolverBootstrap
    {
        internal const string BillingLibraryVersion = global::IAPResolver.IAPAndroidDependencies.BillingLibraryVersion;
    }
}
