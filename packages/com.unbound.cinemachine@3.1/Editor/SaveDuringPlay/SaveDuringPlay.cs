using UnityEditor;

namespace Unity.Cinemachine.Editor
{
    public partial class SaveDuringPlay
    {
        public static string kEnabledKey = "Cinemachine_SaveDuringPlay_Enabled";

        public delegate void OnHotSaveDelegate();
        public static OnHotSaveDelegate OnHotSave;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(kEnabledKey, false);
            set => EditorPrefs.SetBool(kEnabledKey, value);
        }

        public SaveDuringPlay() { }
    }
}
