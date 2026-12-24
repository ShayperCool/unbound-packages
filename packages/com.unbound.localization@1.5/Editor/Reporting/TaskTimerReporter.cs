// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Reporting
{
    public abstract partial class TaskTimerReporter : global::UnityEditor.Localization.Reporting.ITaskReporter
    {
        public float CurrentProgress { get => default; }
        public bool Started { get => default; }
        public void Completed(string message) {  }
        public void Fail(string message) {  }
        protected abstract void PrintStatus(string title, string description, float progress);
        protected abstract void PrintSummary(string summary, bool fail);
        public void ReportProgress(string description, float progress) {  }
        public virtual void Start(string title, string description) {  }
    }

}
