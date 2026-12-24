// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public partial class SerializableEnum
    {
        [global::UnityEngine.SerializeField]
        private string m_EnumValueAsString;
        [global::UnityEngine.SerializeField]
        private string m_EnumTypeAsString;
        public SerializableEnum(global::System.Type enumType)
        {
            m_EnumTypeAsString = enumType != null ? enumType.AssemblyQualifiedName : string.Empty;
            if (enumType != null && enumType.IsEnum)
            {
                var names = global::System.Enum.GetNames(enumType);
                m_EnumValueAsString = names.Length > 0 ? names[0] : string.Empty;
            }
        }
        public global::System.Enum value
        {
            get
            {
                if (string.IsNullOrEmpty(m_EnumTypeAsString) || string.IsNullOrEmpty(m_EnumValueAsString))
                    return null;
                var type = global::System.Type.GetType(m_EnumTypeAsString);
                if (type == null || !type.IsEnum)
                    return null;
                return global::System.Enum.TryParse(type, m_EnumValueAsString, out var parsed) ? (global::System.Enum)parsed : null;
            }
            set
            {
                if (value == null)
                {
                    m_EnumValueAsString = string.Empty;
                    return;
                }
                m_EnumTypeAsString = value.GetType().AssemblyQualifiedName;
                m_EnumValueAsString = value.ToString();
            }
        }
    }
}
