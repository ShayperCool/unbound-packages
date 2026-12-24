// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.Localization.SmartFormat.Core.Formatting;
using UnityEngine.Localization.SmartFormat.Core.Output;
using UnityEngine.Localization.SmartFormat.Core.Parsing;
using UnityEngine.Localization.SmartFormat.Core.Settings;
using UnityEngine.Localization.SmartFormat.PersistentVariables;

namespace UnityEngine.Localization.SmartFormat
{
    [Serializable]
    public partial class SmartFormatter : ISerializationCallbackReceiver
    {
        private const int k_MaxCachedFormats = 512;

        [ThreadStatic]
        private static Stack<FormattingInfo> s_FormattingInfoPool;

        [ThreadStatic]
        private static Stack<FormatDetails> s_FormatDetailsPool;

        [ThreadStatic]
        private static Stack<StringOutput> s_StringOutputPool;

        internal static FormattingInfo RentFormattingInfo()
        {
            var pool = s_FormattingInfoPool;
            if (pool != null && pool.Count > 0)
                return pool.Pop();
            return new FormattingInfo();
        }

        internal static void ReturnFormattingInfo(FormattingInfo info)
        {
            if (s_FormattingInfoPool == null)
                s_FormattingInfoPool = new Stack<FormattingInfo>(16);
            if (s_FormattingInfoPool.Count < 64)
                s_FormattingInfoPool.Push(info);
        }

        private static FormatDetails RentFormatDetails()
        {
            var pool = s_FormatDetailsPool;
            if (pool != null && pool.Count > 0)
                return pool.Pop();
            return new FormatDetails();
        }

        private static void ReturnFormatDetails(FormatDetails details)
        {
            details.Clear();
            if (s_FormatDetailsPool == null)
                s_FormatDetailsPool = new Stack<FormatDetails>(8);
            if (s_FormatDetailsPool.Count < 32)
                s_FormatDetailsPool.Push(details);
        }

        private static StringOutput RentStringOutput(int capacity)
        {
            var pool = s_StringOutputPool;
            if (pool != null && pool.Count > 0)
            {
                var so = pool.Pop();
                so.Clear();
                so.SetCapacity(capacity);
                return so;
            }
            return new StringOutput(capacity);
        }

        private static void ReturnStringOutput(StringOutput output)
        {
            output.Clear();
            if (s_StringOutputPool == null)
                s_StringOutputPool = new Stack<StringOutput>(8);
            if (s_StringOutputPool.Count < 32)
                s_StringOutputPool.Push(output);
        }

        [SerializeField]
        [SerializeReference]
        private SmartSettings m_Settings = new SmartSettings();

        [SerializeField]
        [SerializeReference]
        private Parser m_Parser;

        [SerializeField]
        [SerializeReference]
        private List<ISource> m_Sources = new List<ISource>();

        [SerializeField]
        [SerializeReference]
        private List<IFormatter> m_Formatters = new List<IFormatter>();

        [NonSerialized]
        private List<string> m_CachedFormatterNames;

        [NonSerialized]
        private Dictionary<string, Format> m_ParsedFormatCache;

        public event EventHandler<FormattingErrorEventArgs> OnFormattingFailure;

        public SmartSettings Settings
        {
            get
            {
                if (m_Settings == null)
                    m_Settings = new SmartSettings();
                return m_Settings;
            }
            set => m_Settings = value ?? new SmartSettings();
        }

        public Parser Parser
        {
            get
            {
                if (m_Parser == null)
                    m_Parser = new Parser(Settings);
                return m_Parser;
            }
            set => m_Parser = value;
        }

        public List<ISource> SourceExtensions
        {
            get
            {
                if (m_Sources == null)
                    m_Sources = new List<ISource>();
                return m_Sources;
            }
        }

        public List<IFormatter> FormatterExtensions
        {
            get
            {
                if (m_Formatters == null)
                    m_Formatters = new List<IFormatter>();
                return m_Formatters;
            }
        }

        public SmartFormatter()
        {
            m_Settings = new SmartSettings();
            m_Parser = new Parser(m_Settings);
            m_Sources = new List<ISource>();
            m_Formatters = new List<IFormatter>();
        }

        public void AddExtensions(params ISource[] sourceExtensions)
        {
            if (sourceExtensions == null)
                return;
            for (int i = 0; i < sourceExtensions.Length; i++)
            {
                if (sourceExtensions[i] != null)
                    SourceExtensions.Add(sourceExtensions[i]);
            }
        }

        public void AddExtensions(params IFormatter[] formatterExtensions)
        {
            if (formatterExtensions == null)
                return;
            for (int i = 0; i < formatterExtensions.Length; i++)
            {
                if (formatterExtensions[i] != null)
                    FormatterExtensions.Add(formatterExtensions[i]);
            }
            m_CachedFormatterNames = null;
            m_ParsedFormatCache?.Clear();
        }

        public T GetSourceExtension<T>() where T : class, ISource
        {
            var sources = SourceExtensions;
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i] is T typed)
                    return typed;
            }
            return null;
        }

        public T GetFormatterExtension<T>() where T : class, IFormatter
        {
            var formatters = FormatterExtensions;
            for (int i = 0; i < formatters.Count; i++)
            {
                if (formatters[i] is T typed)
                    return typed;
            }
            return null;
        }

        public List<string> GetNotEmptyFormatterExtensionNames()
        {
            if (m_CachedFormatterNames != null)
                return m_CachedFormatterNames;
            var names = new List<string>();
            var formatters = FormatterExtensions;
            for (int i = 0; i < formatters.Count; i++)
            {
                var f = formatters[i];
                if (f?.Names == null)
                    continue;
                for (int j = 0; j < f.Names.Length; j++)
                {
                    if (!string.IsNullOrEmpty(f.Names[j]))
                        names.Add(f.Names[j]);
                }
            }
            m_CachedFormatterNames = names;
            return names;
        }

        private Format GetOrParseFormat(string format)
        {
            if (m_ParsedFormatCache == null)
                m_ParsedFormatCache = new Dictionary<string, Format>(32, StringComparer.Ordinal);
            if (m_ParsedFormatCache.TryGetValue(format, out var cached))
                return cached;
            var parsed = Parser.ParseFormat(format, GetNotEmptyFormatterExtensionNames());
            if (m_ParsedFormatCache.Count >= k_MaxCachedFormats)
                m_ParsedFormatCache.Clear();
            m_ParsedFormatCache[format] = parsed;
            return parsed;
        }

        public string Format(string format, params object[] args) =>
            Format((IFormatProvider)null, (IList<object>)args, format);

        public string Format(IFormatProvider provider, string format, params object[] args) =>
            Format(provider, (IList<object>)args, format);

        public string Format(IList<object> args, string format) =>
            Format((IFormatProvider)null, args, format);

        public string Format(IFormatProvider provider, IList<object> args, string format)
        {
            return FormatWithLocalVariables(provider, format, args, null);
        }

        internal string FormatWithLocalVariables(
            IFormatProvider provider,
            string format,
            IList<object> args,
            IVariableGroup localVariables)
        {
            if (string.IsNullOrEmpty(format))
                return string.Empty;

            var parsed = GetOrParseFormat(format);
            FormatCache cache = null;
            if (localVariables != null)
            {
                cache = new FormatCache { Format = parsed, LocalVariables = localVariables };
            }

            var output = RentStringOutput(format.Length + 32);
            var details = RentFormatDetails();
            var rootInfo = RentFormattingInfo();
            try
            {
                object current = args != null && args.Count > 0 ? args[0] : args;
                details.Init(this, parsed, args, cache, provider, output);
                rootInfo.Init(details, parsed, current);
                Format(rootInfo);
                return output.ToString();
            }
            finally
            {
                rootInfo.ReleaseToPool();
                ReturnFormatDetails(details);
                ReturnStringOutput(output);
            }
        }

        public void FormatInto(IOutput output, string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format) || output == null)
                return;
            var parsed = GetOrParseFormat(format);
            var details = RentFormatDetails();
            var rootInfo = RentFormattingInfo();
            try
            {
                object current = args != null && args.Length > 0 ? args[0] : args;
                details.Init(this, parsed, args, null, null, output);
                rootInfo.Init(details, parsed, current);
                Format(rootInfo);
            }
            finally
            {
                rootInfo.ReleaseToPool();
                ReturnFormatDetails(details);
            }
        }

        public string FormatWithCache(ref FormatCache cache, string format, IList<object> args) =>
            FormatWithCache(ref cache, format, null, args);

        public string FormatWithCache(ref FormatCache cache, string format, IFormatProvider formatProvider, IList<object> args)
        {
            if (string.IsNullOrEmpty(format))
                return string.Empty;
            if (cache == null)
                cache = new FormatCache();
            if (cache.Format == null)
                cache.Format = GetOrParseFormat(format);

            var output = RentStringOutput(format.Length + 32);
            var details = RentFormatDetails();
            var rootInfo = RentFormattingInfo();
            try
            {
                object current = args != null && args.Count > 0 ? args[0] : args;
                details.Init(this, cache.Format, args, cache, formatProvider, output);
                rootInfo.Init(details, cache.Format, current);
                Format(rootInfo);
                return output.ToString();
            }
            finally
            {
                rootInfo.ReleaseToPool();
                ReturnFormatDetails(details);
                ReturnStringOutput(output);
            }
        }

        public void FormatWithCacheInto(ref FormatCache cache, IOutput output, string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format) || output == null)
                return;
            if (cache == null)
                cache = new FormatCache();
            if (cache.Format == null)
                cache.Format = GetOrParseFormat(format);

            var details = RentFormatDetails();
            var rootInfo = RentFormattingInfo();
            try
            {
                object current = args != null && args.Length > 0 ? args[0] : args;
                details.Init(this, cache.Format, args, cache, null, output);
                rootInfo.Init(details, cache.Format, current);
                Format(rootInfo);
            }
            finally
            {
                rootInfo.ReleaseToPool();
                ReturnFormatDetails(details);
            }
        }

        public virtual void Format(FormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            if (format == null)
                return;
            var items = format.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item is LiteralText lit)
                {
                    if (lit.UnescapedText != null)
                        formattingInfo.Write(lit.UnescapedText);
                    else
                        formattingInfo.Write(lit.baseString, lit.startIndex, lit.endIndex - lit.startIndex);
                }
                else if (item is Placeholder ph)
                {
                    var child = formattingInfo.CreateChild(ph);
                    try
                    {
                        EvaluateSelectors(child);
                        EvaluateFormatters(child);
                    }
                    catch (FormattingException ex)
                    {
                        HandleFormattingError(child, ph, ex);
                    }
                    catch (Exception ex)
                    {
                        HandleFormattingError(child, ph, new FormattingException(ph, ex, ph.startIndex));
                    }
                }
            }
        }

        private void HandleFormattingError(FormattingInfo info, Placeholder ph, FormattingException ex)
        {
            bool ignoreError = Settings.FormatErrorAction != ErrorAction.ThrowError;
            OnFormattingFailure?.Invoke(this, new FormattingErrorEventArgs(ph.RawText, ph.startIndex, ignoreError));
            switch (Settings.FormatErrorAction)
            {
                case ErrorAction.ThrowError:
                    throw ex;
                case ErrorAction.OutputErrorInResult:
                    info.Write(ex.Message);
                    break;
                case ErrorAction.Ignore:
                    break;
                case ErrorAction.MaintainTokens:
                    info.Write(ph.RawText);
                    break;
            }
        }

        private void EvaluateSelectors(FormattingInfo info)
        {
            var ph = info.Placeholder;
            if (ph == null || ph.Selectors.Count == 0)
                return;

            var sources = SourceExtensions;
            bool firstSelector = true;
            for (int s = 0; s < ph.Selectors.Count; s++)
            {
                var selector = ph.Selectors[s];
                info.Selector = selector;
                info.Result = null;

                // Handle empty selector "{}" inside nested scope: keep current value
                if (string.IsNullOrEmpty(selector.RawText) && string.IsNullOrEmpty(selector.Operator))
                    continue;

                bool handled = false;
                for (int i = 0; i < sources.Count; i++)
                {
                    if (sources[i] != null && sources[i].TryEvaluateSelector(info))
                    {
                        handled = true;
                        break;
                    }
                }

                // If root selector failed on first arg, also try walking parent scopes
                if (!handled && firstSelector && info.Parent != null)
                {
                    var ancestor = info.Parent;
                    object savedCurrent = info.CurrentValue;
                    while (ancestor != null && !handled)
                    {
                        info.CurrentValue = ancestor.CurrentValue;
                        for (int i = 0; i < sources.Count; i++)
                        {
                            if (sources[i] != null && sources[i].TryEvaluateSelector(info))
                            {
                                handled = true;
                                break;
                            }
                        }
                        ancestor = ancestor.Parent;
                    }
                    if (!handled)
                        info.CurrentValue = savedCurrent;
                }

                if (!handled)
                {
                    throw info.FormattingException($"Could not evaluate the selector \"{selector.RawText}\"", selector, selector.startIndex);
                }

                info.CurrentValue = info.Result;
                firstSelector = false;
            }
        }

        private void EvaluateFormatters(FormattingInfo info)
        {
            var ph = info.Placeholder;
            string requestedName = ph != null ? ph.FormatterName : string.Empty;
            var formatters = FormatterExtensions;

            if (!string.IsNullOrEmpty(requestedName))
            {
                for (int i = 0; i < formatters.Count; i++)
                {
                    var f = formatters[i];
                    if (f == null || !MatchesFormatterName(f, requestedName))
                        continue;
                    if (f.TryEvaluateFormat(info))
                        return;
                }
                throw info.FormattingException($"No formatter could handle \"{requestedName}\"", ph, ph.startIndex);
            }

            // Unnamed formatter: try implicit formatters (those with "" in Names)
            for (int i = 0; i < formatters.Count; i++)
            {
                var f = formatters[i];
                if (f == null || !MatchesFormatterName(f, string.Empty))
                    continue;
                if (f.TryEvaluateFormat(info))
                    return;
            }

            // Fallback: write ToString()
            if (info.CurrentValue != null)
                info.Write(info.CurrentValue.ToString());
        }

        private static bool MatchesFormatterName(IFormatter formatter, string name)
        {
            var names = formatter.Names;
            if (names == null)
                return false;
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], name, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            m_CachedFormatterNames = null;
            m_ParsedFormatCache?.Clear();
            if (m_Settings == null)
                m_Settings = new SmartSettings();
            if (m_Parser == null)
                m_Parser = new Parser(m_Settings);
            else
                m_Parser.Settings = m_Settings;
        }
    }
}
