namespace UnityEditor.ProBuilder.AddOns
{
    internal static class ProBuilderAddOnsMarker
    {
#if FBX_EXPORTER
        public const bool FbxExporterEnabled = true;
#else
        public const bool FbxExporterEnabled = false;
#endif
    }
}
