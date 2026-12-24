// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google
{
    public enum AuthenticationType
    {
        None = 0,
        OAuth = 1,
        APIKey = 2,
    }

    public partial interface IGoogleSheetsService
    {
        global::Google.Apis.Sheets.v4.SheetsService Service { get; }
    }

}
