// Clean-room Unbound Addressables ProjectConfigData implementation (MIT License)
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    public partial class ProjectConfigData
    {
        private const string k_ConfigFilePath = "Library/AddressablesConfig.dat";

        [Serializable]
        internal partial class ConfigSaveData
        {
            [SerializeField]
            [FormerlySerializedAs("m_localLoadSpeed")]
            internal long localLoadSpeedInternal = 10485760L;

            [SerializeField]
            [FormerlySerializedAs("m_remoteLoadSpeed")]
            internal long remoteLoadSpeedInternal = 1048576L;

            [SerializeField]
            [FormerlySerializedAs("m_hierarchicalSearch")]
            internal bool hierarchicalSearchInternal = true;

            [SerializeField]
            internal int activePlayModeIndex = 0;

            [SerializeField]
            internal bool hideSubObjectsInGroupView = false;

            [SerializeField]
            internal bool showGroupsAsHierarchy = false;

            [SerializeField]
            internal bool generateBuildLayout = false;

            [SerializeField]
            internal ReportFileFormat buildLayoutReportFileFormat = ReportFileFormat.JSON;

            [SerializeField]
            internal List<string> buildReports = new List<string>();

            [SerializeField]
            internal bool autoOpenAddressablesReport = true;

            [SerializeField]
            internal bool userHasBeenInformedAboutBuildReportSettingPreBuild = false;

            [SerializeField]
            internal bool userHasBeenInformedAboutPathPairMigration = false;

            [SerializeField]
            internal bool userHasBeenInformedAboutNestedFolderStructure = false;

            [SerializeField]
            internal bool postProfilerEvents = false;
        }

        public enum ReportFileFormat
        {
            TXT = 0,
            JSON = 1,
        }

        private static ConfigSaveData s_Data;

        private static ConfigSaveData Data
        {
            get
            {
                if (s_Data == null)
                    LoadData();
                return s_Data;
            }
        }

        internal static void ReloadFromDisk()
        {
            s_Data = null;
            LoadData();
        }

        private static void LoadData()
        {
            s_Data = new ConfigSaveData();
            try
            {
                if (File.Exists(k_ConfigFilePath))
                {
                    string json = File.ReadAllText(k_ConfigFilePath);
                    if (!string.IsNullOrEmpty(json))
                        JsonUtility.FromJsonOverwrite(json, s_Data);
                }
            }
            catch (Exception)
            {
                s_Data = new ConfigSaveData();
            }

            if (s_Data.buildReports == null)
                s_Data.buildReports = new List<string>();
        }

        private static void SerializeData()
        {
            if (s_Data == null)
                return;
            try
            {
                string dir = Path.GetDirectoryName(k_ConfigFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                string json = JsonUtility.ToJson(s_Data);
                File.WriteAllText(k_ConfigFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to write Addressables project config to {k_ConfigFilePath}: {ex.Message}");
            }
        }

        public static int ActivePlayModeIndex
        {
            get => Data.activePlayModeIndex;
            set
            {
                if (Data.activePlayModeIndex != value)
                {
                    Data.activePlayModeIndex = value;
                    SerializeData();
                }
            }
        }

        public static ReportFileFormat BuildLayoutReportFileFormat
        {
            get => Data.buildLayoutReportFileFormat;
            set
            {
                if (Data.buildLayoutReportFileFormat != value)
                {
                    Data.buildLayoutReportFileFormat = value;
                    SerializeData();
                }
            }
        }

        public static List<string> BuildReportFilePaths
        {
            get
            {
                var reports = Data.buildReports;
                if (reports == null)
                {
                    reports = new List<string>();
                    Data.buildReports = reports;
                }
                return reports;
            }
        }

        public static bool GenerateBuildLayout
        {
            get => Data.generateBuildLayout;
            set
            {
                if (Data.generateBuildLayout != value)
                {
                    Data.generateBuildLayout = value;
                    SerializeData();
                }
            }
        }

        public static bool HierarchicalSearch
        {
            get => Data.hierarchicalSearchInternal;
            set
            {
                if (Data.hierarchicalSearchInternal != value)
                {
                    Data.hierarchicalSearchInternal = value;
                    SerializeData();
                }
            }
        }

        public static long LocalLoadSpeed
        {
            get => Data.localLoadSpeedInternal;
            set
            {
                if (Data.localLoadSpeedInternal != value)
                {
                    Data.localLoadSpeedInternal = value;
                    SerializeData();
                }
            }
        }

        public static long RemoteLoadSpeed
        {
            get => Data.remoteLoadSpeedInternal;
            set
            {
                if (Data.remoteLoadSpeedInternal != value)
                {
                    Data.remoteLoadSpeedInternal = value;
                    SerializeData();
                }
            }
        }

        public static bool ShowGroupsAsHierarchy
        {
            get => Data.showGroupsAsHierarchy;
            set
            {
                if (Data.showGroupsAsHierarchy != value)
                {
                    Data.showGroupsAsHierarchy = value;
                    SerializeData();
                }
            }
        }

        public static bool ShowSubObjectsInGroupView
        {
            get => !Data.hideSubObjectsInGroupView;
            set
            {
                bool hide = !value;
                if (Data.hideSubObjectsInGroupView != hide)
                {
                    Data.hideSubObjectsInGroupView = hide;
                    SerializeData();
                }
            }
        }

        public static bool PostProfilerEvents
        {
            get => Data.postProfilerEvents;
            set
            {
                if (Data.postProfilerEvents != value)
                {
                    Data.postProfilerEvents = value;
                    SerializeData();
                }
            }
        }

        internal static bool AutoOpenAddressablesReport
        {
            get => Data.autoOpenAddressablesReport;
            set
            {
                if (Data.autoOpenAddressablesReport != value)
                {
                    Data.autoOpenAddressablesReport = value;
                    SerializeData();
                }
            }
        }

        internal static bool UserHasBeenInformedAboutBuildReportSettingPreBuild
        {
            get => Data.userHasBeenInformedAboutBuildReportSettingPreBuild;
            set
            {
                if (Data.userHasBeenInformedAboutBuildReportSettingPreBuild != value)
                {
                    Data.userHasBeenInformedAboutBuildReportSettingPreBuild = value;
                    SerializeData();
                }
            }
        }

        internal static bool UserHasBeenInformedAboutPathPairMigration
        {
            get => Data.userHasBeenInformedAboutPathPairMigration;
            set
            {
                if (Data.userHasBeenInformedAboutPathPairMigration != value)
                {
                    Data.userHasBeenInformedAboutPathPairMigration = value;
                    SerializeData();
                }
            }
        }

        internal static bool UserHasBeenInformedAboutNestedFolderStructure
        {
            get => Data.userHasBeenInformedAboutNestedFolderStructure;
            set
            {
                if (Data.userHasBeenInformedAboutNestedFolderStructure != value)
                {
                    Data.userHasBeenInformedAboutNestedFolderStructure = value;
                    SerializeData();
                }
            }
        }

        public ProjectConfigData() { }

        public static void AddBuildReportFilePath(string reportFilePath)
        {
            if (string.IsNullOrEmpty(reportFilePath))
                return;
            var reports = BuildReportFilePaths;
            if (!reports.Contains(reportFilePath))
            {
                reports.Add(reportFilePath);
                SerializeData();
            }
        }

        public static void ClearBuildReportFilePaths()
        {
            var reports = BuildReportFilePaths;
            if (reports.Count > 0)
            {
                reports.Clear();
                SerializeData();
            }
        }

        public static void RemoveBuildReportFilePathAtIndex(int index)
        {
            var reports = BuildReportFilePaths;
            if (index >= 0 && index < reports.Count)
            {
                reports.RemoveAt(index);
                SerializeData();
            }
        }

        public static void RemoveBuildReportFilePath(string reportFilePath)
        {
            if (string.IsNullOrEmpty(reportFilePath))
                return;
            var reports = BuildReportFilePaths;
            if (reports.Remove(reportFilePath))
                SerializeData();
        }
    }
}
