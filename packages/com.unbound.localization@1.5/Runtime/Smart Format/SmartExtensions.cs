// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System.IO;
using System.Text;
using UnityEngine.Localization.SmartFormat.Core.Formatting;
using UnityEngine.Localization.SmartFormat.Core.Output;

namespace UnityEngine.Localization.SmartFormat
{
    public static partial class SmartExtensions
    {
        public static void AppendSmart(this StringBuilder sb, string format, params object[] args)
        {
            if (sb == null)
                return;
            Smart.Default.FormatInto(new StringOutput(sb), format, args);
        }

        public static void AppendLineSmart(this StringBuilder sb, string format, params object[] args)
        {
            if (sb == null)
                return;
            Smart.Default.FormatInto(new StringOutput(sb), format, args);
            sb.AppendLine();
        }

        public static string FormatSmart(this string format, params object[] args)
        {
            return Smart.Default.Format(format, args);
        }

        public static string FormatSmart(this string format, ref FormatCache cache, params object[] args)
        {
            return Smart.Default.FormatWithCache(ref cache, format, args);
        }

        public static void WriteSmart(this TextWriter writer, string format, params object[] args)
        {
            if (writer == null)
                return;
            Smart.Default.FormatInto(new TextWriterOutput(writer), format, args);
        }

        public static void WriteLineSmart(this TextWriter writer, string format, params object[] args)
        {
            if (writer == null)
                return;
            Smart.Default.FormatInto(new TextWriterOutput(writer), format, args);
            writer.WriteLine();
        }
    }
}
