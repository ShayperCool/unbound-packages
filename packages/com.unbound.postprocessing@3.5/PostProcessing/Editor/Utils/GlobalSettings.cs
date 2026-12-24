namespace UnityEditor.Rendering.PostProcessing
{
    static class GlobalSettings
    {
        static bool s_Loaded;
        static bool s_TrackballSensitivityInit;

        internal static bool drawVolumeWireframe = true;
        internal static bool drawVolumeSolid = true;
        internal static float trackballSensitivity = 0.2f;

        internal static void Load()
        {
            if (s_Loaded) return;
            s_Loaded = true;
            s_TrackballSensitivityInit = true;
        }
    }
}
