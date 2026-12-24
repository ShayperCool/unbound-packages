// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#pragma warning disable CS0067, CS0108, CS0114, CS0169, CS0618, CS0649
namespace UnityEngine.Localization.SmartFormat.PersistentVariables
{
    [global::System.Serializable]
    internal partial class VariableNameValuePair
    {
        [global::UnityEngine.SerializeField]
        public string name;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        public global::UnityEngine.Localization.SmartFormat.PersistentVariables.IVariable variable;
    }
}
