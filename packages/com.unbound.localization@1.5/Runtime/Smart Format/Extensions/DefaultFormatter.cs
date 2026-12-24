// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class DefaultFormatter : FormatterBase
    {
        private static readonly string[] k_DefaultNames = { "default", "d", "" };

        public override string[] DefaultNames => k_DefaultNames;

        public DefaultFormatter() { }

        public override bool TryEvaluateFormat(IFormattingInfo formattingInfo)
        {
            var format = formattingInfo.Format;
            object current = formattingInfo.CurrentValue;

            if (format != null && format.HasNested)
            {
                formattingInfo.Write(format, current);
                return true;
            }

            string result;
            if (current == null)
            {
                result = string.Empty;
            }
            else if (current is IFormattable formattable)
            {
                string formatText = format != null ? format.GetLiteralText() : null;
                result = formattable.ToString(formatText, formattingInfo.FormatDetails?.Provider);
            }
            else
            {
                result = current.ToString();
            }

            if (result == null)
                result = string.Empty;

            int alignment = formattingInfo.Alignment;
            if (alignment != 0)
            {
                int pad = Math.Abs(alignment) - result.Length;
                if (pad > 0)
                {
                    if (alignment > 0)
                        result = result.PadLeft(alignment);
                    else
                        result = result.PadRight(-alignment);
                }
            }

            formattingInfo.Write(result);
            return true;
        }
    }
}
