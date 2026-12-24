#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    [Serializable]
    public partial class AddressableAssetProfileSettings : ISerializationCallbackReceiver
    {
        [Serializable]
        internal partial class BuildProfile : ISerializationCallbackReceiver
        {
            [Serializable]
            internal partial class ProfileEntry
            {
                [SerializeField]
                [FormerlySerializedAs("m_id")]
                internal string m_Id;

                [SerializeField]
                [FormerlySerializedAs("m_value")]
                internal string m_Value;
            }

            [SerializeField]
            [FormerlySerializedAs("m_inheritedParent")]
            internal string m_InheritedParent;

            [SerializeField]
            [FormerlySerializedAs("m_id")]
            internal string m_Id;

            [SerializeField]
            [FormerlySerializedAs("m_profileName")]
            internal string m_ProfileName;

            [SerializeField]
            [FormerlySerializedAs("m_values")]
            internal List<ProfileEntry> m_Values = new List<ProfileEntry>();

            public void OnBeforeSerialize() { }
            public void OnAfterDeserialize()
            {
                if (m_Values == null)
                    m_Values = new List<ProfileEntry>();
            }
        }

        [Serializable]
        public partial class ProfileIdData
        {
            [SerializeField]
            [FormerlySerializedAs("m_id")]
            internal string m_Id;

            [SerializeField]
            [FormerlySerializedAs("m_name")]
            internal string m_Name;

            [SerializeField]
            [FormerlySerializedAs("m_inlineUsage")]
            internal bool m_InlineUsage;

            public string Id => m_Id;
            public string ProfileName => m_Name;

            public ProfileIdData(string entryId, string entryName, bool inline)
            {
                m_Id = entryId;
                m_Name = entryName;
                m_InlineUsage = inline;
            }

            public void SetName(string newName, AddressableAssetProfileSettings profileSettings)
            {
                m_Name = newName;
            }
        }

        public const string customEntryString = "<custom>";
        public const string defaultSettingsPathString = "<default settings path>";
        public const string undefinedEntryValue = "<undefined>";

        [SerializeField]
        [FormerlySerializedAs("m_profiles")]
        internal List<BuildProfile> m_Profiles = new List<BuildProfile>();

        [SerializeField]
        [FormerlySerializedAs("m_profileEntryNames")]
        internal List<ProfileIdData> m_ProfileEntryNames = new List<ProfileIdData>();

        [SerializeField]
        [FormerlySerializedAs("m_profileVersion")]
        internal int m_ProfileVersion;

        public AddressableAssetProfileSettings()
        {
            m_Profiles = new List<BuildProfile>();
            m_ProfileEntryNames = new List<ProfileIdData>();
        }

        private BuildProfile FindProfileById(string profileId)
        {
            if (m_Profiles == null || string.IsNullOrEmpty(profileId))
                return null;
            for (int i = 0; i < m_Profiles.Count; i++)
            {
                if (string.Equals(m_Profiles[i].m_Id, profileId, StringComparison.Ordinal))
                    return m_Profiles[i];
            }
            return null;
        }

        public string AddProfile(string name, string copyFromId)
        {
            string id = System.Guid.NewGuid().ToString("N");
            var profile = new BuildProfile { m_Id = id, m_ProfileName = name, m_Values = new List<BuildProfile.ProfileEntry>() };
            var src = FindProfileById(copyFromId);
            if (src != null && src.m_Values != null)
            {
                for (int i = 0; i < src.m_Values.Count; i++)
                    profile.m_Values.Add(new BuildProfile.ProfileEntry { m_Id = src.m_Values[i].m_Id, m_Value = src.m_Values[i].m_Value });
            }
            m_Profiles.Add(profile);
            return id;
        }

        public string CreateValue(string variableName, string defaultValue)
        {
            var existing = GetProfileDataByName(variableName);
            if (existing != null)
                return existing.Id;
            string id = System.Guid.NewGuid().ToString("N");
            m_ProfileEntryNames.Add(new ProfileIdData(id, variableName, false));
            for (int i = 0; i < m_Profiles.Count; i++)
                m_Profiles[i].m_Values.Add(new BuildProfile.ProfileEntry { m_Id = id, m_Value = defaultValue });
            return id;
        }

        public string EvaluateString(string profileId, string varString)
        {
            if (string.IsNullOrEmpty(varString))
                return string.Empty;

            string effectiveProfileId = profileId;
            if (FindProfileById(effectiveProfileId) == null && m_Profiles != null && m_Profiles.Count > 0)
                effectiveProfileId = m_Profiles[0].m_Id;

            // Expand build-time [Variable] tokens recursively (e.g. [Local.BuildPath] -> [BuildPath]/[BuildTarget] -> .../Android)
            // while preserving runtime {Property} tokens (e.g. {UnityEngine.AddressableAssets.Addressables.RuntimePath}) untouched.
            string current = varString;
            for (int depth = 0; depth < 10 && current.IndexOf('[') >= 0; depth++)
            {
                string next = AddressablesRuntimeProperties.EvaluateString(current, '[', ']', key =>
                {
                    var v = GetValueByName(effectiveProfileId, key);
                    if (v != null)
                        return v;
                    var propVal = AddressablesRuntimeProperties.EvaluateProperty(key);
                    return !string.Equals(propVal, key, StringComparison.Ordinal) ? propVal : string.Empty;
                });
                if (string.Equals(next, current, StringComparison.Ordinal))
                    break;
                current = next;
            }
            return current;
        }

        public List<string> GetAllProfileNames()
        {
            var list = new List<string>(m_Profiles.Count);
            for (int i = 0; i < m_Profiles.Count; i++)
                list.Add(m_Profiles[i].m_ProfileName);
            return list;
        }

        public HashSet<string> GetAllVariableIds()
        {
            var set = new HashSet<string>();
            for (int i = 0; i < m_ProfileEntryNames.Count; i++)
                set.Add(m_ProfileEntryNames[i].Id);
            return set;
        }

        public ProfileIdData GetProfileDataById(string id)
        {
            for (int i = 0; i < m_ProfileEntryNames.Count; i++)
            {
                if (string.Equals(m_ProfileEntryNames[i].Id, id, StringComparison.Ordinal))
                    return m_ProfileEntryNames[i];
            }
            return null;
        }

        public ProfileIdData GetProfileDataByName(string name)
        {
            for (int i = 0; i < m_ProfileEntryNames.Count; i++)
            {
                if (string.Equals(m_ProfileEntryNames[i].ProfileName, name, StringComparison.Ordinal))
                    return m_ProfileEntryNames[i];
            }
            return null;
        }

        public string GetProfileId(string profileName)
        {
            for (int i = 0; i < m_Profiles.Count; i++)
            {
                if (string.Equals(m_Profiles[i].m_ProfileName, profileName, StringComparison.Ordinal))
                    return m_Profiles[i].m_Id;
            }
            return null;
        }

        public string GetProfileName(string profileId)
        {
            return FindProfileById(profileId)?.m_ProfileName;
        }

        public string GetValueById(string profileId, string varId)
        {
            var prof = FindProfileById(profileId);
            if (prof == null || prof.m_Values == null)
                return null;
            for (int i = 0; i < prof.m_Values.Count; i++)
            {
                if (string.Equals(prof.m_Values[i].m_Id, varId, StringComparison.Ordinal))
                    return prof.m_Values[i].m_Value;
            }
            return null;
        }

        public string GetValueByName(string profileId, string varName)
        {
            var data = GetProfileDataByName(varName);
            return data != null ? GetValueById(profileId, data.Id) : null;
        }

        public List<string> GetVariableNames()
        {
            var list = new List<string>(m_ProfileEntryNames.Count);
            for (int i = 0; i < m_ProfileEntryNames.Count; i++)
                list.Add(m_ProfileEntryNames[i].ProfileName);
            return list;
        }

        public void SetValue(string profileId, string variableName, string val)
        {
            var prof = FindProfileById(profileId);
            if (prof == null)
                return;
            var data = GetProfileDataByName(variableName);
            string varId = data != null ? data.Id : CreateValue(variableName, val);
            for (int i = 0; i < prof.m_Values.Count; i++)
            {
                if (string.Equals(prof.m_Values[i].m_Id, varId, StringComparison.Ordinal))
                {
                    prof.m_Values[i].m_Value = val;
                    return;
                }
            }
            prof.m_Values.Add(new BuildProfile.ProfileEntry { m_Id = varId, m_Value = val });
        }

        public void RemoveProfile(string profileId)
        {
            for (int i = m_Profiles.Count - 1; i >= 0; i--)
            {
                if (string.Equals(m_Profiles[i].m_Id, profileId, StringComparison.Ordinal))
                    m_Profiles.RemoveAt(i);
            }
        }

        public void RemoveValue(string variableId)
        {
            for (int i = m_ProfileEntryNames.Count - 1; i >= 0; i--)
            {
                if (string.Equals(m_ProfileEntryNames[i].Id, variableId, StringComparison.Ordinal))
                    m_ProfileEntryNames.RemoveAt(i);
            }
        }

        public bool RenameProfile(string profileId, string newName)
        {
            var prof = FindProfileById(profileId);
            if (prof == null)
                return false;
            prof.m_ProfileName = newName;
            return true;
        }

        public string Reset()
        {
            m_Profiles.Clear();
            m_ProfileEntryNames.Clear();
            return AddProfile("Default", null);
        }

        public void SetDirty(AddressableAssetSettings.ModificationEvent modificationEvent, object eventData, bool postEvent) { }
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize()
        {
            if (m_Profiles == null) m_Profiles = new List<BuildProfile>();
            if (m_ProfileEntryNames == null) m_ProfileEntryNames = new List<ProfileIdData>();
        }
    }
}
