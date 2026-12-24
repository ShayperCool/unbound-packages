#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    [Serializable]
    public partial class ProfileValueReference
    {
        [NonSerialized]
        public Action<ProfileValueReference> OnValueChanged;

        [SerializeField]
        [FormerlySerializedAs("m_id")]
        internal string m_Id;

        public string Id => m_Id;

        public ProfileValueReference() { }

        public string GetName(AddressableAssetSettings settings)
        {
            if (settings == null || settings.profileSettings == null)
                return string.Empty;
            return settings.profileSettings.GetProfileDataById(m_Id)?.ProfileName ?? string.Empty;
        }

        public string GetValue(AddressableAssetProfileSettings profileSettings, string profileId)
        {
            if (profileSettings == null)
                return string.Empty;
            string raw = profileSettings.GetValueById(profileId, m_Id);
            return profileSettings.EvaluateString(profileId, raw);
        }

        public string GetValue(AddressableAssetSettings settings)
        {
            return GetValue(settings, true);
        }

        public string GetValue(AddressableAssetSettings settings, bool evaluateValue)
        {
            if (settings == null || settings.profileSettings == null)
                return string.Empty;
            string raw = settings.profileSettings.GetValueById(settings.activeProfileId, m_Id);
            return evaluateValue ? settings.profileSettings.EvaluateString(settings.activeProfileId, raw) : raw;
        }

        public bool SetVariableById(AddressableAssetSettings settings, string id)
        {
            m_Id = id;
            OnValueChanged?.Invoke(this);
            return true;
        }

        public bool SetVariableByName(AddressableAssetSettings settings, string name)
        {
            if (settings == null || settings.profileSettings == null)
                return false;
            var data = settings.profileSettings.GetProfileDataByName(name);
            if (data == null)
                return false;
            return SetVariableById(settings, data.Id);
        }
    }
}
