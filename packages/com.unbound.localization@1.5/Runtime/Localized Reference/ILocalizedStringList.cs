// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization
{
    public partial interface ILocalizedStringList
    {
        event global::UnityEngine.Localization.LocalizedListChangeHandler ListChanged;
        global::UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle<global::System.Collections.Generic.List<string>> GetLocalizedListAsync(global::System.Collections.Generic.List<string> target = default);
        global::System.Collections.Generic.List<string> GetLocalizedList(global::System.Collections.Generic.List<string> target = default);
    }

}
