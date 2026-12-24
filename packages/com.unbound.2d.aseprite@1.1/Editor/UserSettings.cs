#if UNITY_EDITOR
namespace UnityEditor.U2D.Aseprite
{
    internal static class UserSettings
    {
        private const string BackgroundImportKey = "Unbound.2D.Aseprite.BackgroundImport";

        public static bool backgroundImport
        {
            get => EditorPrefs.GetBool(BackgroundImportKey, false);
            set => EditorPrefs.SetBool(BackgroundImportKey, value);
        }
    }
}
#endif
