// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google
{
    public partial class GoogleSheets
    {
        public global::UnityEditor.Localization.Plugins.Google.IGoogleSheetsService SheetsService { get => default; }
        public string SpreadSheetId { get; set; }
        protected internal virtual bool UsingApiKey { get => default; }
        public GoogleSheets(global::UnityEditor.Localization.Plugins.Google.IGoogleSheetsService provider) {}
        public int AddSheet(string title, global::UnityEditor.Localization.Plugins.Google.NewSheetProperties newSheetProperties) { return default; }
        public global::System.ValueTuple<string, int> CreateSpreadsheet(string spreadSheetTitle, string sheetTitle, global::UnityEditor.Localization.Plugins.Google.NewSheetProperties newSheetProperties, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) { return default; }
        protected internal virtual global::System.Threading.Tasks.Task<TResponse> ExecuteRequestAsync<TResponse, TClientServiceRequest>(TClientServiceRequest req) where TClientServiceRequest : global::Google.Apis.Requests.ClientServiceRequest<TResponse> { return default; }
        protected internal virtual TResponse ExecuteRequest<TResponse, TClientServiceRequest>(TClientServiceRequest req) where TClientServiceRequest : global::Google.Apis.Requests.ClientServiceRequest<TResponse> { return default; }
        public global::System.Collections.Generic.IList<string> GetColumnTitles(int sheetId) { return default; }
        public global::System.Threading.Tasks.Task<int> GetRowCountAsync(int sheetId) { return default; }
        public int GetRowCount(int sheetId) { return default; }
        public global::System.Collections.Generic.List<global::System.ValueTuple<string, int>> GetSheets() { return default; }
        public static void OpenSheetInBrowser(string spreadSheetId) {  }
        public static void OpenSheetInBrowser(string spreadSheetId, int sheetId) {  }
        public void PullIntoStringTableCollection(int sheetId, global::UnityEditor.Localization.StringTableCollection collection, global::System.Collections.Generic.IList<global::UnityEditor.Localization.Plugins.Google.Columns.SheetColumn> columnMapping, bool removeMissingEntries = false, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default, bool createUndo = false) {  }
        public global::System.Threading.Tasks.Task PushStringTableCollectionAsync(int sheetId, global::UnityEditor.Localization.StringTableCollection collection, global::System.Collections.Generic.IList<global::UnityEditor.Localization.Plugins.Google.Columns.SheetColumn> columnMapping, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) { return default; }
        public void PushStringTableCollection(int sheetId, global::UnityEditor.Localization.StringTableCollection collection, global::System.Collections.Generic.IList<global::UnityEditor.Localization.Plugins.Google.Columns.SheetColumn> columnMapping, global::UnityEditor.Localization.Reporting.ITaskReporter reporter = default) {  }
        protected internal virtual global::System.Threading.Tasks.Task<global::Google.Apis.Sheets.v4.Data.BatchUpdateSpreadsheetResponse> SendBatchUpdateRequestAsync(string spreadsheetId, global::System.Collections.Generic.IList<global::Google.Apis.Sheets.v4.Data.Request> requests) { return default; }
        protected internal virtual global::Google.Apis.Sheets.v4.Data.BatchUpdateSpreadsheetResponse SendBatchUpdateRequest(string spreadsheetId, params global::Google.Apis.Sheets.v4.Data.Request[] requests) { return default; }
        protected internal virtual global::Google.Apis.Sheets.v4.Data.BatchUpdateSpreadsheetResponse SendBatchUpdateRequest(string spreadsheetId, global::System.Collections.Generic.IList<global::Google.Apis.Sheets.v4.Data.Request> requests) { return default; }
    }

}
