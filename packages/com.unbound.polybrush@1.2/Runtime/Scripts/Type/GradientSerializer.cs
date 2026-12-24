// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace UnityEngine.Polybrush
{
    internal static class GradientSerializer
    {
        const char k_SectionSeparator = '\n';
        const char k_KeySeparator = '|';
        const char k_FieldSeparator = ',';

        internal static string Serialize(this Gradient gradient)
        {
            if (gradient == null)
                return string.Empty;

            var sb = new StringBuilder(128);
            var colorKeys = gradient.colorKeys;
            for (int i = 0; i < colorKeys.Length; i++)
            {
                if (i > 0) sb.Append(k_KeySeparator);
                var ck = colorKeys[i];
                sb.Append(ck.color.r.ToString("R", CultureInfo.InvariantCulture)).Append(k_FieldSeparator)
                  .Append(ck.color.g.ToString("R", CultureInfo.InvariantCulture)).Append(k_FieldSeparator)
                  .Append(ck.color.b.ToString("R", CultureInfo.InvariantCulture)).Append(k_FieldSeparator)
                  .Append(ck.color.a.ToString("R", CultureInfo.InvariantCulture)).Append(k_FieldSeparator)
                  .Append(ck.time.ToString("R", CultureInfo.InvariantCulture));
            }

            sb.Append(k_SectionSeparator);

            var alphaKeys = gradient.alphaKeys;
            for (int i = 0; i < alphaKeys.Length; i++)
            {
                if (i > 0) sb.Append(k_KeySeparator);
                var ak = alphaKeys[i];
                sb.Append(ak.alpha.ToString("R", CultureInfo.InvariantCulture)).Append(k_FieldSeparator)
                  .Append(ak.time.ToString("R", CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }

        internal static bool Deserialize(string str, out Gradient gradient)
        {
            gradient = null;
            if (string.IsNullOrEmpty(str))
                return false;

            string[] sections = str.Split(k_SectionSeparator);
            if (sections.Length < 2)
                return false;

            string[] rawColorKeys = sections[0].Split(new[] { k_KeySeparator }, StringSplitOptions.RemoveEmptyEntries);
            string[] rawAlphaKeys = sections[1].Split(new[] { k_KeySeparator }, StringSplitOptions.RemoveEmptyEntries);

            if (rawColorKeys.Length < 2 || rawAlphaKeys.Length < 2)
                return false;

            var colorKeys = new GradientColorKey[rawColorKeys.Length];
            for (int i = 0; i < rawColorKeys.Length; i++)
            {
                string[] parts = rawColorKeys[i].Split(k_FieldSeparator);
                if (parts.Length < 5)
                    return false;
                if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float r) ||
                    !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float g) ||
                    !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float b) ||
                    !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float a) ||
                    !float.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float t))
                    return false;

                colorKeys[i] = new GradientColorKey(new Color(r, g, b, a), t);
            }

            var alphaKeys = new GradientAlphaKey[rawAlphaKeys.Length];
            for (int i = 0; i < rawAlphaKeys.Length; i++)
            {
                string[] parts = rawAlphaKeys[i].Split(k_FieldSeparator);
                if (parts.Length < 2)
                    return false;
                if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float alpha) ||
                    !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float t))
                    return false;

                alphaKeys[i] = new GradientAlphaKey(alpha, t);
            }

            gradient = new Gradient();
            gradient.SetKeys(colorKeys, alphaKeys);
            return true;
        }
    }
}
