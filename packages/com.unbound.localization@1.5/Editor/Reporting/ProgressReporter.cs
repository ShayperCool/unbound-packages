// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Reporting
{
    public partial class ProgressReporter : global::UnityEditor.Localization.Reporting.TaskTimerReporter
    {
        public global::UnityEditor.Progress.Options Options { get; set; }
        public int ProgressId { get; set; }
        public bool ReportTaskSummaryInConsole { get; set; }
        public ProgressReporter() {}
        protected override void PrintStatus(string title, string description, float progress) {  }
        protected override void PrintSummary(string summary, bool fail) {  }
        public override void Start(string title, string description) {  }
    }

}
