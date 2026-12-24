using System.Text;

namespace UnityEditor.ShaderGraph
{
    internal static class StringBuilderExtensions
    {
        public static void AppendIndented(this StringBuilder sb, int indentLevel, string value)
        {
            for (int i = 0; i < indentLevel; i++)
                sb.Append("    ");
            sb.Append(value);
        }

        public static void AppendLineIndented(this StringBuilder sb, int indentLevel, string value)
        {
            for (int i = 0; i < indentLevel; i++)
                sb.Append("    ");
            sb.AppendLine(value);
        }
    }
}
