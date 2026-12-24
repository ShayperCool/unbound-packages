#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [System.SerializableAttribute]
    public partial class ProfileGroupType
    {
        [System.SerializableAttribute]
        internal partial class GroupTypeVariable
        {
            [UnityEngine.SerializeField]
            internal System.String m_Suffix;
            [UnityEngine.SerializeField]
            internal System.String m_Value;
        }

        [UnityEngine.SerializeField]
        internal System.String m_GroupTypePrefix;
        [UnityEngine.SerializeField]
        internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.ProfileGroupType.GroupTypeVariable> m_Variables;
    }
}
