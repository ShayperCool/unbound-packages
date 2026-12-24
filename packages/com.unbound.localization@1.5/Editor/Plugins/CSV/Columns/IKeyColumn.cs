// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.CSV.Columns
{
    public partial interface IKeyColumn
    {
        global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry ReadKey(global::CsvHelper.CsvReader reader);
    }

}
