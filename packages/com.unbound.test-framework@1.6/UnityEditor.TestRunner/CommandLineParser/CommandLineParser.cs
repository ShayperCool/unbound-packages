// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;

namespace UnityEditor.TestRunner.CommandLineParser
{
    internal interface ICommandLineOption
    {
        string ArgName { get; }
        void ApplyValue(string value);
    }

    internal class CommandLineOption : ICommandLineOption
    {
        private readonly Action m_Action;
        private readonly Action<string> m_StringAction;
        private readonly Action<string[]> m_ArrayAction;

        public string ArgName { get; }
        internal bool TakesValue => m_Action == null;

        public CommandLineOption(string argName, Action action)
        {
            ArgName = argName ?? throw new ArgumentNullException(nameof(argName));
            m_Action = action ?? throw new ArgumentNullException(nameof(action));
        }

        public CommandLineOption(string argName, Action<string> action)
        {
            ArgName = argName ?? throw new ArgumentNullException(nameof(argName));
            m_StringAction = action ?? throw new ArgumentNullException(nameof(action));
        }

        public CommandLineOption(string argName, Action<string[]> action)
        {
            ArgName = argName ?? throw new ArgumentNullException(nameof(argName));
            m_ArrayAction = action ?? throw new ArgumentNullException(nameof(action));
        }

        public void ApplyValue(string value)
        {
            if (m_Action != null)
            {
                m_Action();
            }
            else if (m_StringAction != null)
            {
                m_StringAction(value);
            }
            else if (m_ArrayAction != null)
            {
                var items = string.IsNullOrEmpty(value)
                    ? Array.Empty<string>()
                    : value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                m_ArrayAction(items);
            }
        }
    }

    internal class CommandLineOptionSet
    {
        private readonly Dictionary<string, ICommandLineOption> m_Options;

        public CommandLineOptionSet(params ICommandLineOption[] options)
        {
            m_Options = new Dictionary<string, ICommandLineOption>(options != null ? options.Length : 0, StringComparer.Ordinal);
            if (options != null)
            {
                for (int i = 0; i < options.Length; i++)
                {
                    var opt = options[i];
                    if (opt != null && !string.IsNullOrEmpty(opt.ArgName))
                    {
                        m_Options[opt.ArgName] = opt;
                    }
                }
            }
        }

        public void Parse(string[] args)
        {
            if (args == null || args.Length == 0 || m_Options.Count == 0)
                return;

            for (int i = 0; i < args.Length; i++)
            {
                var token = args[i];
                if (string.IsNullOrEmpty(token) || token[0] != '-')
                    continue;

                string name = token.Substring(1);
                if (!m_Options.TryGetValue(name, out var option))
                    continue;

                if (option is CommandLineOption concrete && !concrete.TakesValue)
                {
                    option.ApplyValue(null);
                    continue;
                }

                string val = null;
                if (i + 1 < args.Length && (args[i + 1] == null || !args[i + 1].StartsWith("-", StringComparison.Ordinal)))
                {
                    val = args[++i];
                }
                option.ApplyValue(val);
            }
        }
    }
}
