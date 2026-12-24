// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google.Columns
{
    public partial interface IPullKeyColumn
    {
        global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry PullKey(string cellValue, string cellNote);
    }

    [global::System.Flags]
    public enum PushFields
    {
        Value = 1,
        Note = 2,
        ValueAndNote = 3,
    }

}
