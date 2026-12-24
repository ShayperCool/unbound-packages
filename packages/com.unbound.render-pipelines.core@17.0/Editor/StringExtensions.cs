// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class StringExtensions
    {
        public static bool ContainsAny(this string input, params string[] stringsToCheck)
        {
            if (string.IsNullOrEmpty(input) || stringsToCheck == null)
                return false;
            for (int i = 0; i < stringsToCheck.Length; i++)
            {
                if (!string.IsNullOrEmpty(stringsToCheck[i]) && input.Contains(stringsToCheck[i]))
                    return true;
            }
            return false;
        }

        public static bool HasExtension(this string input, string extension)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(extension))
                return false;
            return input.EndsWith(extension, global::System.StringComparison.OrdinalIgnoreCase);
        }

        public static string ReplaceInvalidFileNameCharacters(this string input, string replacement = "_")
        {
            if (string.IsNullOrEmpty(input))
                return input;
            var invalid = global::System.IO.Path.GetInvalidFileNameChars();
            var sb = new global::System.Text.StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                bool isInvalid = global::System.Array.IndexOf(invalid, c) >= 0 ||
                                 c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|' || c == '\\' || c == '/';
                if (isInvalid)
                    sb.Append(replacement);
                else
                    sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
