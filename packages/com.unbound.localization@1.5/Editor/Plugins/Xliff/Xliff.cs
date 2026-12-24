// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.XLIFF
{
    public static partial class Xliff
    {
        public static void AddTableToDocument(global::UnityEditor.Localization.Plugins.XLIFF.Common.IXliffDocument document, global::UnityEngine.Localization.Tables.StringTable source, global::UnityEngine.Localization.Tables.StringTable target) {  }
        public static global::UnityEditor.Localization.Plugins.XLIFF.Common.IXliffDocument CreateDocument(global::UnityEngine.Localization.LocaleIdentifier source, global::UnityEngine.Localization.LocaleIdentifier target, global::UnityEditor.Localization.Plugins.XLIFF.XliffVersion version) { return default; }
        public static void Export(global::UnityEngine.Localization.LocaleIdentifier source, string directory, string name, global::UnityEditor.Localization.Plugins.XLIFF.XliffVersion version, global::System.Collections.Generic.ICollection<global::UnityEditor.Localization.StringTableCollection> collections, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void Export(global::UnityEngine.Localization.Tables.StringTable sourceLanguage, string directory, global::UnityEditor.Localization.Plugins.XLIFF.XliffVersion version, global::System.Collections.Generic.ICollection<global::UnityEngine.Localization.Tables.StringTable> tables, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void ImportDirectory(string directory, global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportOptions importOptions = default, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void ImportDocumentIntoTable(global::UnityEditor.Localization.Plugins.XLIFF.Common.IXliffDocument document, global::UnityEngine.Localization.Tables.StringTable target, global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportNotesBehavior importNotesBehavior = (global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportNotesBehavior)1, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void ImportDocument(global::UnityEditor.Localization.Plugins.XLIFF.Common.IXliffDocument document, global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportOptions importOptions = default, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void ImportFileIntoCollection(global::UnityEditor.Localization.StringTableCollection collection, string @file, global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportOptions importOptions = default, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void ImportFileIntoTable(string @file, global::UnityEngine.Localization.Tables.StringTable target, global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportNotesBehavior importNotesBehavior = (global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportNotesBehavior)1, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public static void ImportFile(string @file, global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportOptions importOptions = default, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        public enum ImportNotesBehavior
        {
            Ignore = 0,
            Replace = 1,
            Merge = 2,
        }
        public partial class ImportOptions
        {
            public global::UnityEditor.Localization.Plugins.XLIFF.Xliff.ImportNotesBehavior ImportNotes { get; set; }
            public string NewCollectionDirectory { get; set; }
            public bool UpdateSourceTable { get; set; }
            public bool UpdateTargetTable { get; set; }
            public ImportOptions() {}
        }
    }

}
