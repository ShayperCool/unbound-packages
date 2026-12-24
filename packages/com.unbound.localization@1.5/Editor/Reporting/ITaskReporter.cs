// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Reporting
{
    public partial interface ITaskReporter
    {
        float CurrentProgress { get; }
        bool Started { get; }
        void Completed(string message);
        void Fail(string message);
        void ReportProgress(string description, float progress);
        void Start(string name, string description);
    }

}
