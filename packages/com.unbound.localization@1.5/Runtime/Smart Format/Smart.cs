// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.SmartFormat.Extensions;

namespace UnityEngine.Localization.SmartFormat
{
    public static partial class Smart
    {
        private static SmartFormatter s_Default;

        public static SmartFormatter Default
        {
            get
            {
                if (s_Default == null)
                    s_Default = CreateDefaultSmartFormat();
                return s_Default;
            }
            set => s_Default = value;
        }

        public static SmartFormatter CreateDefaultSmartFormat()
        {
            var formatter = new SmartFormatter();
            var listFormatter = new ListFormatter(formatter);
            var pvs = new PersistentVariablesSource(formatter);

            formatter.AddExtensions(
                listFormatter,
                pvs,
                new DictionarySource(formatter),
                new ValueTupleSource(formatter),
                new XmlSource(formatter),
                new ReflectionSource(formatter),
                new DefaultSource(formatter)
            );

            formatter.AddExtensions(
                new PluralLocalizationFormatter(),
                new ConditionalFormatter(),
                new ChooseFormatter(),
                listFormatter,
                new TimeFormatter(),
                new SubStringFormatter(),
                new IsMatchFormatter(),
                new XElementFormatter(),
                new DefaultFormatter()
            );

            return formatter;
        }

        public static string Format(string format, params object[] args) => Default.Format(format, args);
        public static string Format(IFormatProvider provider, string format, params object[] args) => Default.Format(provider, format, args);
        public static string Format(string format, object arg0) => Default.Format(format, arg0);
        public static string Format(string format, object arg0, object arg1) => Default.Format(format, arg0, arg1);
        public static string Format(string format, object arg0, object arg1, object arg2) => Default.Format(format, arg0, arg1, arg2);
    }
}
