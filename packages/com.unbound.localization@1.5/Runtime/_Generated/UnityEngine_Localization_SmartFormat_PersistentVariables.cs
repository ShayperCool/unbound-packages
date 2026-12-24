// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.SmartFormat.Core.Extensions;
using UnityEngine.UIElements;

namespace UnityEngine.Localization.SmartFormat.PersistentVariables
{
    public partial interface IVariable
    {
        object GetSourceValue(ISelectorInfo selector);
    }

    public partial interface IVariableGroup
    {
        bool TryGetValue(string key, out IVariable value);
    }

    public partial interface IVariableValueChanged : IVariable
    {
        event Action<IVariable> ValueChanged;
    }

    [Serializable]
    [UxmlObject]
    public partial class Variable<T> : ISerializationCallbackReceiver, IVariableValueChanged
    {
        [SerializeField]
        private T m_Value;

        public event Action<IVariable> ValueChanged;

        public T Value
        {
            get => m_Value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(m_Value, value))
                    return;
                m_Value = value;
                ValueChanged?.Invoke(this);
            }
        }

        [UxmlAttribute("value")]
        public T ValueUXML
        {
            get => Value;
            set => Value = value;
        }

        public Variable() { }

        public object GetSourceValue(ISelectorInfo _) => m_Value;

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize() { }

        public override string ToString() => m_Value != null ? m_Value.ToString() : string.Empty;
    }

    [Serializable]
    [UxmlObject]
    public partial class ByteVariable : Variable<byte> { public ByteVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class DoubleVariable : Variable<double> { public DoubleVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class FloatVariable : Variable<float> { public FloatVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class IntVariable : Variable<int> { public IntVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class LongVariable : Variable<long> { public LongVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class ObjectVariable : Variable<Object> { public ObjectVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class SByteVariable : Variable<sbyte> { public SByteVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class ShortVariable : Variable<short> { public ShortVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class StringVariable : Variable<string> { public StringVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class UIntVariable : Variable<uint> { public UIntVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class ULongVariable : Variable<ulong> { public ULongVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class UShortVariable : Variable<ushort> { public UShortVariable() { } }

    [Serializable]
    [UxmlObject]
    public partial class NestedVariablesGroup : Variable<VariablesGroupAsset>, IVariableGroup
    {
        public NestedVariablesGroup() { }

        public bool TryGetValue(string name, out IVariable value)
        {
            if (Value != null)
                return Value.TryGetValue(name, out value);
            value = null;
            return false;
        }
    }
}
