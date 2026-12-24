// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Settings
{
    [Serializable]
    public partial class CommandLineLocaleSelector : IStartupLocaleSelector
    {
        [SerializeField]
        private string m_CommandLineArgument = "-language=";

        public string CommandLineArgument
        {
            get => m_CommandLineArgument;
            set => m_CommandLineArgument = value;
        }

        public CommandLineLocaleSelector() { }

        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            if (availableLocales == null || string.IsNullOrEmpty(m_CommandLineArgument))
                return null;

            string[] args = Environment.GetCommandLineArgs();
            if (args == null)
                return null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg != null && arg.StartsWith(m_CommandLineArgument, StringComparison.OrdinalIgnoreCase))
                {
                    string code = arg.Substring(m_CommandLineArgument.Length).Trim();
                    if (!string.IsNullOrEmpty(code))
                        return availableLocales.GetLocale(new LocaleIdentifier(code));
                }
            }
            return null;
        }
    }
}
