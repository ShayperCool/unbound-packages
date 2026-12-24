namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class PlayerSettingsApi
    {
        public static string GetScriptingDefineSymbols(BuildTargetGroup group)
        {
            return PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
        }
    }
}
