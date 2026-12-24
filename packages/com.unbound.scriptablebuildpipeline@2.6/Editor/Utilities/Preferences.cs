using System;
using System.IO;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    public static class ScriptableBuildPipeline
    {
        private const string k_SettingsKey = "Unbound.ScriptableBuildPipeline.Settings";

        [Serializable]
        internal class Settings
        {
            public bool useBuildCacheServer = false;
            public string cacheServerHost = "";
            public int cacheServerPort = 8126;
            public bool threadedArchiving = true;
            public bool logCacheMiss = false;
            public bool logAssetWarnings = true;
            public bool slimWriteResults = true;
            public int maximumCacheSize = 20;
            public bool useDetailedBuildLog = false;
            public bool useV2Hasher = true;
            public int fileIDHashSeed = 0;
            public int prefabPackedHeaderSize = 2;
        }

        private static Settings s_Settings;

        private static Settings Current
        {
            get
            {
                if (s_Settings == null)
                {
                    s_Settings = new Settings();
                    try
                    {
                        string saved = EditorPrefs.GetString(k_SettingsKey, string.Empty);
                        if (!string.IsNullOrEmpty(saved))
                            JsonUtility.FromJsonOverwrite(saved, s_Settings);
                    }
                    catch
                    {
                        // Keep default settings
                    }
                }
                return s_Settings;
            }
        }

        private static void Save()
        {
            try
            {
                EditorPrefs.SetString(k_SettingsKey, JsonUtility.ToJson(Current));
            }
            catch
            {
                // Non-fatal in headless contexts
            }
        }

        public static bool UseBuildCacheServer
        {
            get => Current.useBuildCacheServer;
            set { Current.useBuildCacheServer = value; Save(); }
        }

        public static string CacheServerHost
        {
            get => Current.cacheServerHost;
            set { Current.cacheServerHost = value ?? string.Empty; Save(); }
        }

        public static int CacheServerPort
        {
            get => Current.cacheServerPort;
            set { Current.cacheServerPort = value; Save(); }
        }

        public static bool threadedArchiving
        {
            get => Current.threadedArchiving;
            set { Current.threadedArchiving = value; Save(); }
        }

        public static bool logCacheMiss
        {
            get => Current.logCacheMiss;
            set { Current.logCacheMiss = value; Save(); }
        }

        public static bool logAssetWarnings
        {
            get => Current.logAssetWarnings;
            set { Current.logAssetWarnings = value; Save(); }
        }

        public static bool slimWriteResults
        {
            get => Current.slimWriteResults;
            set { Current.slimWriteResults = value; Save(); }
        }

        public static int maximumCacheSize
        {
            get => Current.maximumCacheSize;
            set { Current.maximumCacheSize = value; Save(); }
        }

        public static bool useDetailedBuildLog
        {
            get => Current.useDetailedBuildLog;
            set { Current.useDetailedBuildLog = value; Save(); }
        }

        public static bool useV2Hasher
        {
            get => Current.useV2Hasher;
            set { Current.useV2Hasher = value; Save(); }
        }

        internal static int fileIDHashSeed
        {
            get => Current.fileIDHashSeed;
            set { Current.fileIDHashSeed = value; Save(); }
        }

        internal static int prefabPackedHeaderSize
        {
            get => Current.prefabPackedHeaderSize;
            set { Current.prefabPackedHeaderSize = value; Save(); }
        }
    }
}
