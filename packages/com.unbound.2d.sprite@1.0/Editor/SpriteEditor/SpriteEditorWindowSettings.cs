#if UNITY_EDITOR
namespace UnityEditor.U2D.Sprites
{
    internal static class SpriteEditorWindowSettings
    {
        private const string k_DefaultModuleKey = "Unbound.SpriteEditorWindow.DefaultModule";

        public static string defaultModuleTypeName
        {
            get => EditorPrefs.GetString(k_DefaultModuleKey, string.Empty);
            set => EditorPrefs.SetString(k_DefaultModuleKey, value ?? string.Empty);
        }
    }
}
#endif
