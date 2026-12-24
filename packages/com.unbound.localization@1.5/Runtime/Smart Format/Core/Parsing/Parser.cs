// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Localization.SmartFormat.Core.Settings;

namespace UnityEngine.Localization.SmartFormat.Core.Parsing
{
    [Serializable]
    public partial class Parser
    {
        public enum ParsingError
        {
            TooManyClosingBraces = 1,
            TrailingOperatorsInSelector = 2,
            InvalidCharactersInSelector = 3,
            MissingClosingBrace = 4,
        }

        public event EventHandler<ParsingErrorEventArgs> OnParsingFailure;

        [SerializeField]
        private char m_OpeningBrace = '{';

        [SerializeField]
        private char m_ClosingBrace = '}';

        [SerializeField]
        [SerializeReference]
        private SmartSettings m_Settings;

        [SerializeField]
        private bool m_AlphanumericSelectors = true;

        [SerializeField]
        private string m_AllowedSelectorChars = "_-";

        [SerializeField]
        private string m_Operators = ".[]()?";

        [SerializeField]
        private bool m_AlternativeEscaping;

        [SerializeField]
        private char m_AlternativeEscapeChar = '\\';

        public SmartSettings Settings
        {
            get
            {
                if (m_Settings == null)
                    m_Settings = new SmartSettings();
                return m_Settings;
            }
            set => m_Settings = value;
        }

        public Parser(SmartSettings settings)
        {
            m_Settings = settings ?? new SmartSettings();
        }

        public void AddAlphanumericSelectors() => m_AlphanumericSelectors = true;

        public void AddAdditionalSelectorChars(string chars)
        {
            if (string.IsNullOrEmpty(chars))
                return;
            for (int i = 0; i < chars.Length; i++)
            {
                if (m_AllowedSelectorChars.IndexOf(chars[i]) < 0)
                    m_AllowedSelectorChars += chars[i];
            }
        }

        public void AddOperators(string chars)
        {
            if (string.IsNullOrEmpty(chars))
                return;
            for (int i = 0; i < chars.Length; i++)
            {
                if (m_Operators.IndexOf(chars[i]) < 0)
                    m_Operators += chars[i];
            }
        }

        public void UseAlternativeBraces(char opening, char closing)
        {
            m_OpeningBrace = opening;
            m_ClosingBrace = closing;
        }

        public void UseAlternativeEscapeChar(char alternativeEscapeChar = '\\')
        {
            m_AlternativeEscaping = true;
            m_AlternativeEscapeChar = alternativeEscapeChar;
        }

        public void UseBraceEscaping()
        {
            m_AlternativeEscaping = false;
        }

        public Format ParseFormat(string format, IList<string> formatterExtensionNames)
        {
            if (format == null)
                format = string.Empty;

            var root = new Format();
            root.Init(Settings, null, format, 0, format.Length);
            ParsingErrors errors = null;

            int pos = 0;
            ParseFormatBody(format, ref pos, root, 0, formatterExtensionNames, ref errors);

            if (errors != null && errors.HasIssues)
            {
                var action = Settings.ParseErrorAction;
                bool willThrow = action == ErrorAction.ThrowError;
                OnParsingFailure?.Invoke(this, new ParsingErrorEventArgs(errors, willThrow));
                if (willThrow)
                    throw errors;
                if (action == ErrorAction.OutputErrorInResult)
                {
                    var errLit = new LiteralText();
                    errLit.Init(Settings, root, format, 0, 0);
                    errLit.UnescapedText = errors.Message;
                    root.Items.Clear();
                    root.Items.Add(errLit);
                }
                else if (action == ErrorAction.MaintainTokens)
                {
                    var rawLit = new LiteralText();
                    rawLit.Init(Settings, root, format, 0, format.Length);
                    root.Items.Clear();
                    root.Items.Add(rawLit);
                }
            }

            return root;
        }

        private static void RecordError(Format root, ref ParsingErrors errors, string issue, int startIndex, int endIndex)
        {
            if (errors == null)
            {
                errors = new ParsingErrors();
                errors.Init(root);
            }
            errors.AddIssue(issue, startIndex, endIndex);
        }

        private void ParseFormatBody(
            string text,
            ref int pos,
            Format target,
            int depth,
            IList<string> formatterExtensionNames,
            ref ParsingErrors errors)
        {
            int len = text.Length;
            int litStart = pos;
            StringBuilder unescaped = null;

            void FlushLiteral(int litEnd)
            {
                if (unescaped != null)
                {
                    if (litEnd > litStart)
                        unescaped.Append(text, litStart, litEnd - litStart);
                    if (unescaped.Length > 0)
                    {
                        var lit = new LiteralText();
                        lit.Init(Settings, target, text, litStart, litEnd);
                        lit.UnescapedText = unescaped.ToString();
                        target.Items.Add(lit);
                    }
                    unescaped = null;
                }
                else if (litEnd > litStart)
                {
                    var lit = new LiteralText();
                    lit.Init(Settings, target, text, litStart, litEnd);
                    target.Items.Add(lit);
                }
            }

            while (pos < len)
            {
                char ch = text[pos];

                if (m_AlternativeEscaping && ch == m_AlternativeEscapeChar && pos + 1 < len)
                {
                    if (unescaped == null)
                        unescaped = new StringBuilder();
                    if (pos > litStart)
                        unescaped.Append(text, litStart, pos - litStart);
                    unescaped.Append(text[pos + 1]);
                    pos += 2;
                    litStart = pos;
                    continue;
                }

                if (!m_AlternativeEscaping && ch == m_OpeningBrace && pos + 1 < len && text[pos + 1] == m_OpeningBrace)
                {
                    if (unescaped == null)
                        unescaped = new StringBuilder();
                    if (pos > litStart)
                        unescaped.Append(text, litStart, pos - litStart);
                    unescaped.Append(m_OpeningBrace);
                    pos += 2;
                    litStart = pos;
                    continue;
                }

                if (ch == m_ClosingBrace)
                {
                    if (!m_AlternativeEscaping && depth == 0 && pos + 1 < len && text[pos + 1] == m_ClosingBrace)
                    {
                        if (unescaped == null)
                            unescaped = new StringBuilder();
                        if (pos > litStart)
                            unescaped.Append(text, litStart, pos - litStart);
                        unescaped.Append(m_ClosingBrace);
                        pos += 2;
                        litStart = pos;
                        continue;
                    }
                    if (depth > 0)
                    {
                        FlushLiteral(pos);
                        target.endIndex = pos;
                        return;
                    }
                    // Unmatched closing brace at root
                    RecordError(target, ref errors, "In format string: Too many closing braces", pos, pos + 1);
                    pos++;
                    continue;
                }

                if (ch == m_OpeningBrace)
                {
                    FlushLiteral(pos);
                    var ph = ParsePlaceholder(text, ref pos, target, depth, formatterExtensionNames, ref errors);
                    target.Items.Add(ph);
                    target.HasNested = true;
                    litStart = pos;
                    continue;
                }

                pos++;
            }

            FlushLiteral(pos);
            target.endIndex = pos;
        }

        private Placeholder ParsePlaceholder(
            string text,
            ref int pos,
            Format parentFormat,
            int depth,
            IList<string> formatterExtensionNames,
            ref ParsingErrors errors)
        {
            int len = text.Length;
            int phStart = pos;
            pos++; // skip '{'

            var ph = new Placeholder();
            ph.Init(Settings, parentFormat, text, phStart, phStart);
            ph.NestedDepth = depth;

            int selIndex = 0;
            while (pos < len)
            {
                char ch = text[pos];
                if (ch == m_ClosingBrace || ch == ':' || ch == ',')
                    break;

                int opStart = pos;
                while (pos < len && IsOperatorChar(text[pos]))
                    pos++;

                int selStart = pos;
                while (pos < len && text[pos] != m_ClosingBrace && text[pos] != ':' && text[pos] != ',' && !IsOperatorChar(text[pos]))
                    pos++;

                if (pos > selStart || (pos > opStart && selIndex == 0))
                {
                    var sel = new Selector();
                    sel.Init(Settings, ph, text, selStart, pos);
                    sel.operatorStart = opStart;
                    sel.selectorIndex = selIndex++;
                    ph.Selectors.Add(sel);
                }
            }

            if (pos < len && text[pos] == ',')
            {
                pos++;
                int alignStart = pos;
                while (pos < len && text[pos] != ':' && text[pos] != m_ClosingBrace)
                    pos++;
                string alignStr = text.Substring(alignStart, pos - alignStart).Trim();
                if (int.TryParse(alignStr, out int alignVal))
                    ph.Alignment = alignVal;
            }

            if (pos < len && text[pos] == ':')
            {
                pos++;
                int afterColon = pos;

                int nameStart = pos;
                while (pos < len && (char.IsLetterOrDigit(text[pos]) || text[pos] == '_'))
                    pos++;

                string candidateName = pos > nameStart ? text.Substring(nameStart, pos - nameStart) : string.Empty;
                bool matchedNamedFormatter = false;

                if (candidateName.Length > 0 && pos < len && (text[pos] == ':' || text[pos] == '('))
                {
                    if (IsKnownFormatterName(candidateName, formatterExtensionNames))
                    {
                        matchedNamedFormatter = true;
                        ph.FormatterName = candidateName;

                        if (pos < len && text[pos] == '(')
                        {
                            pos++;
                            int optStart = pos;
                            int parenDepth = 1;
                            while (pos < len && parenDepth > 0)
                            {
                                if (text[pos] == '(') parenDepth++;
                                else if (text[pos] == ')') parenDepth--;
                                if (parenDepth > 0) pos++;
                            }
                            ph.FormatterOptions = text.Substring(optStart, pos - optStart);
                            if (pos < len && text[pos] == ')')
                                pos++;
                        }

                        if (pos < len && text[pos] == ':')
                        {
                            pos++;
                            var nested = new Format();
                            nested.Init(Settings, ph, text, pos, pos);
                            nested.parent = ph;
                            ParseFormatBody(text, ref pos, nested, depth + 1, formatterExtensionNames, ref errors);
                            ph.Format = nested;
                        }
                    }
                }

                if (!matchedNamedFormatter)
                {
                    pos = afterColon;
                    var nested = new Format();
                    nested.Init(Settings, ph, text, pos, pos);
                    nested.parent = ph;
                    ParseFormatBody(text, ref pos, nested, depth + 1, formatterExtensionNames, ref errors);
                    ph.Format = nested;
                }
            }

            if (pos < len && text[pos] == m_ClosingBrace)
            {
                pos++;
            }
            else
            {
                RecordError(parentFormat, ref errors, "In format string: Missing closing brace", phStart, pos);
            }

            ph.endIndex = pos;
            return ph;
        }

        private bool IsOperatorChar(char c)
        {
            if (string.IsNullOrEmpty(m_Operators))
                return c == '.' || c == '[' || c == ']' || c == '?';
            return m_Operators.IndexOf(c) >= 0 && c != '(' && c != ')';
        }

        private static bool IsKnownFormatterName(string name, IList<string> formatterExtensionNames)
        {
            if (formatterExtensionNames != null)
            {
                for (int i = 0; i < formatterExtensionNames.Count; i++)
                {
                    if (string.Equals(formatterExtensionNames[i], name, StringComparison.Ordinal))
                        return true;
                }
                return false;
            }
            return name == "plural" || name == "p" || name == "choose" || name == "c" ||
                   name == "cond" || name == "conditional" || name == "list" || name == "l" ||
                   name == "substr" || name == "time" || name == "timespan" || name == "ismatch" ||
                   name == "t" || name == "d" || name == "default";
        }
    }
}
