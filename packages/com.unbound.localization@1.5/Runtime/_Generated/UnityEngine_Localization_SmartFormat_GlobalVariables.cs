// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.SmartFormat.GlobalVariables
{
    [global::System.Serializable]
    public partial class BoolGlobalVariable : global::UnityEngine.Localization.SmartFormat.PersistentVariables.BoolVariable
    {
        public BoolGlobalVariable() {}
    }

    [global::System.Serializable]
    public partial class FloatGlobalVariable : global::UnityEngine.Localization.SmartFormat.PersistentVariables.FloatVariable
    {
        public FloatGlobalVariable() {}
    }

    [global::System.Serializable]
    public partial class GlobalVariable<T> : global::UnityEngine.Localization.SmartFormat.PersistentVariables.Variable<T>
    {
        public GlobalVariable() {}
    }

    public partial interface IGlobalVariable : global::UnityEngine.Localization.SmartFormat.PersistentVariables.IVariable
    {
    }

    public partial interface IGlobalVariableValueChanged : global::UnityEngine.Localization.SmartFormat.PersistentVariables.IVariableValueChanged
    {
    }

    public partial interface IVariableGroup : global::UnityEngine.Localization.SmartFormat.PersistentVariables.IVariableGroup
    {
    }

    [global::System.Serializable]
    public partial class IntGlobalVariable : global::UnityEngine.Localization.SmartFormat.PersistentVariables.IntVariable
    {
        public IntGlobalVariable() {}
    }

    public partial class NestedGlobalVariablesGroup : global::UnityEngine.Localization.SmartFormat.PersistentVariables.NestedVariablesGroup
    {
        public NestedGlobalVariablesGroup() {}
    }

    [global::System.Serializable]
    public partial class StringGlobalVariable : global::UnityEngine.Localization.SmartFormat.PersistentVariables.StringVariable
    {
        public StringGlobalVariable() {}
    }
}
