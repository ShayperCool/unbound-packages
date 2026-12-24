using System.Text;

namespace UnityEditor.Build.Pipeline.Utilities.USerialize
{
    internal static class DumpToText
    {
        public static string Format(object obj)
        {
            var sb = new StringBuilder();
            sb.Append(obj?.ToString() ?? "<null>");
            return sb.ToString();
        }
    }
}
