// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.PropertyVariants.TrackedProperties
{
    [global::System.Serializable]
    public partial class ArraySizeTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.UIntTrackedProperty
    {
        public ArraySizeTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class BoolTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<bool>
    {
        public BoolTrackedProperty() {}
        protected override bool ConvertFromString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            if (bool.TryParse(value, out bool parsed))
                return parsed;
            return value == "1";
        }
        protected override string ConvertToString(bool value) => value ? "true" : "false";
    }

    [global::System.Serializable]
    public partial class ByteTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<byte>
    {
        public ByteTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class CharTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<char>
    {
        public CharTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class DoubleTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<double>
    {
        public DoubleTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class EnumTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.IntTrackedProperty
    {
        public EnumTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class FloatTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<float>
    {
        public FloatTrackedProperty() {}
    }

    public partial interface ITrackedPropertyValue<T> : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.ITrackedProperty
    {
        bool GetValue(global::UnityEngine.Localization.LocaleIdentifier localeIdentifier, out T foundValue);
        bool GetValue(global::UnityEngine.Localization.LocaleIdentifier localeIdentifier, global::UnityEngine.Localization.LocaleIdentifier fallback, out T foundValue);
        void SetValue(global::UnityEngine.Localization.LocaleIdentifier localeIdentifier, T value);
    }

    [global::System.Serializable]
    public partial class IntTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<int>
    {
        public IntTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class LongTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<long>
    {
        public LongTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class SByteTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<sbyte>
    {
        public SByteTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class ShortTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<short>
    {
        public ShortTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class StringTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<string>
    {
        public StringTrackedProperty() {}
        protected override string ConvertFromString(string value) => value;
        protected override string ConvertToString(string value) => value;
    }

    [global::System.Serializable]
    public partial class UIntTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<uint>
    {
        public UIntTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class ULongTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<ulong>
    {
        public ULongTrackedProperty() {}
    }

    [global::System.Serializable]
    public partial class UShortTrackedProperty : global::UnityEngine.Localization.PropertyVariants.TrackedProperties.TrackedProperty<ushort>
    {
        public UShortTrackedProperty() {}
    }
}
