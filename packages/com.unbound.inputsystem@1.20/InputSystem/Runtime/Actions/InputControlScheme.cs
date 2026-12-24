// Clean-room Unbound Input System implementation.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public unsafe partial struct InputControlScheme : IEquatable<InputControlScheme>
    {
        [SerializeField] internal string m_Name;
        [SerializeField] internal string m_BindingGroup;
        [SerializeField] internal DeviceRequirement[] m_DeviceRequirements;

        public string name => m_Name;
        public string bindingGroup
        {
            get => string.IsNullOrEmpty(m_BindingGroup) ? m_Name : m_BindingGroup;
            set => m_BindingGroup = value;
        }

        public ReadOnlyArray<DeviceRequirement> deviceRequirements => new ReadOnlyArray<DeviceRequirement>(m_DeviceRequirements);

        public InputControlScheme(string name, IEnumerable<DeviceRequirement> devices = null, string bindingGroup = null)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentNullException(nameof(name));
            m_Name = name;
            m_BindingGroup = string.IsNullOrEmpty(bindingGroup) ? name : bindingGroup;
            if (devices != null)
            {
                var list = new List<DeviceRequirement>(devices);
                m_DeviceRequirements = list.ToArray();
            }
            else
            {
                m_DeviceRequirements = Array.Empty<DeviceRequirement>();
            }
        }

        public bool SupportsDevice(InputDevice device)
        {
            if (device == null || m_DeviceRequirements == null) return false;
            for (int i = 0; i < m_DeviceRequirements.Length; i++)
            {
                if (InputControlPath.Matches(m_DeviceRequirements[i].controlPath, device))
                    return true;
            }
            return false;
        }

        public MatchResult PickDevicesFrom<TDevices>(TDevices devices, InputDevice favorDevice = default)
            where TDevices : IReadOnlyList<InputDevice>
        {
            var matchedDevices = new InputControlList<InputDevice>(Unity.Collections.Allocator.Temp);
            var matches = new List<MatchResult.Match>();
            bool missingRequired = false;
            bool missingOptional = false;
            float score = 0f;

            var reqs = m_DeviceRequirements ?? Array.Empty<DeviceRequirement>();
            for (int i = 0; i < reqs.Length; i++)
            {
                var req = reqs[i];
                InputDevice chosen = null;
                if (favorDevice != null && InputControlPath.Matches(req.controlPath, favorDevice) && !matchedDevices.Contains(favorDevice))
                {
                    chosen = favorDevice;
                }
                else if (devices != null)
                {
                    for (int d = 0; d < devices.Count; d++)
                    {
                        var dev = devices[d];
                        if (dev != null && InputControlPath.Matches(req.controlPath, dev) && !matchedDevices.Contains(dev))
                        {
                            chosen = dev;
                            break;
                        }
                    }
                }

                if (chosen != null)
                {
                    matchedDevices.Add(chosen);
                    matches.Add(new MatchResult.Match { m_Control = chosen, m_RequirementIndex = i, m_Requirement = req });
                    score += 1f;
                }
                else if (req.isOptional)
                {
                    missingOptional = true;
                }
                else
                {
                    missingRequired = true;
                }
            }

            return new MatchResult
            {
                m_Devices = matchedDevices,
                m_Matches = matches.ToArray(),
                m_MissingRequired = missingRequired,
                m_MissingOptional = missingOptional,
                m_Score = score,
            };
        }

        public static InputControlScheme? FindControlSchemeForDevice<TSchemes>(InputDevice device, TSchemes schemes)
            where TSchemes : IEnumerable<InputControlScheme>
        {
            if (device == null || schemes == null) return null;
            foreach (var s in schemes)
            {
                if (s.SupportsDevice(device))
                    return s;
            }
            return null;
        }

        public static InputControlScheme? FindControlSchemeForDevices<TDevices, TSchemes>(TDevices devices, TSchemes schemes, InputDevice mustIncludeDevice = default, bool allowUnsuccesfulMatch = false)
            where TDevices : IReadOnlyList<InputDevice>
            where TSchemes : IEnumerable<InputControlScheme>
        {
            if (FindControlSchemeForDevices(devices, schemes, out var scheme, out var result, mustIncludeDevice, allowUnsuccesfulMatch))
            {
                result.Dispose();
                return scheme;
            }
            result.Dispose();
            return null;
        }

        public static bool FindControlSchemeForDevices<TDevices, TSchemes>(TDevices devices, TSchemes schemes, out InputControlScheme controlScheme, out MatchResult matchResult, InputDevice mustIncludeDevice = default, bool allowUnsuccessfulMatch = false)
            where TDevices : IReadOnlyList<InputDevice>
            where TSchemes : IEnumerable<InputControlScheme>
        {
            controlScheme = default;
            matchResult = default;
            if (schemes == null) return false;

            float bestScore = -1f;
            bool found = false;
            foreach (var s in schemes)
            {
                var r = s.PickDevicesFrom(devices, mustIncludeDevice);
                bool ok = r.isSuccessfulMatch || allowUnsuccessfulMatch;
                if (ok && mustIncludeDevice != null && !r.devices.Contains(mustIncludeDevice))
                    ok = false;
                if (ok && r.score > bestScore)
                {
                    matchResult.Dispose();
                    bestScore = r.score;
                    controlScheme = s;
                    matchResult = r;
                    found = true;
                }
                else
                {
                    r.Dispose();
                }
            }
            return found;
        }

        public bool Equals(InputControlScheme other) => string.Equals(m_Name, other.m_Name, StringComparison.OrdinalIgnoreCase);
        public override bool Equals(object obj) => obj is InputControlScheme other && Equals(other);
        public override int GetHashCode() => (m_Name ?? "").ToLowerInvariant().GetHashCode();
        public static bool operator ==(InputControlScheme left, InputControlScheme right) => left.Equals(right);
        public static bool operator !=(InputControlScheme left, InputControlScheme right) => !left.Equals(right);
        public override string ToString() => m_Name ?? string.Empty;

        [Serializable]
        public unsafe partial struct DeviceRequirement : IEquatable<DeviceRequirement>
        {
            [SerializeField] internal string m_ControlPath;
            [SerializeField] internal Flags m_Flags;

            public string controlPath { get => m_ControlPath; set => m_ControlPath = value; }

            public bool isOptional
            {
                get => (m_Flags & Flags.Optional) != 0;
                set { if (value) m_Flags |= Flags.Optional; else m_Flags &= ~Flags.Optional; }
            }

            public bool isOR
            {
                get => (m_Flags & Flags.Or) != 0;
                set { if (value) m_Flags |= Flags.Or; else m_Flags &= ~Flags.Or; }
            }

            public bool isAND
            {
                get => !isOR;
                set => isOR = !value;
            }

            public bool Equals(DeviceRequirement other) => string.Equals(m_ControlPath, other.m_ControlPath, StringComparison.OrdinalIgnoreCase) && m_Flags == other.m_Flags;
            public override bool Equals(object obj) => obj is DeviceRequirement other && Equals(other);
            public override int GetHashCode() => ((m_ControlPath ?? "").GetHashCode() * 397) ^ (int)m_Flags;
            public static bool operator ==(DeviceRequirement left, DeviceRequirement right) => left.Equals(right);
            public static bool operator !=(DeviceRequirement left, DeviceRequirement right) => !left.Equals(right);
            public override string ToString() => m_ControlPath ?? string.Empty;
        }

        public unsafe partial struct MatchResult : IEnumerable<MatchResult.Match>, IDisposable
        {
            internal InputControlList<InputDevice> m_Devices;
            internal Match[] m_Matches;
            internal bool m_MissingRequired;
            internal bool m_MissingOptional;
            internal float m_Score;

            public float score => m_Score;
            public bool isSuccessfulMatch => !m_MissingRequired;
            public bool hasMissingRequiredDevices => m_MissingRequired;
            public bool hasMissingOptionalDevices => m_MissingOptional;
            public InputControlList<InputDevice> devices => m_Devices;

            public Match this[int index] => m_Matches[index];

            public IEnumerator<Match> GetEnumerator()
            {
                if (m_Matches == null) yield break;
                for (int i = 0; i < m_Matches.Length; i++)
                    yield return m_Matches[i];
            }

            IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public void Dispose()
            {
                m_Devices.Dispose();
                m_Matches = null;
            }

            public unsafe partial struct Match
            {
                internal InputControl m_Control;
                internal int m_RequirementIndex;
                internal DeviceRequirement m_Requirement;

                public InputControl control => m_Control;
                public InputDevice device => m_Control?.device;
                public int requirementIndex => m_RequirementIndex;
                public DeviceRequirement requirement => m_Requirement;
                public bool isOptional => m_Requirement.isOptional;
            }
        }

        [Serializable]
        internal partial struct SchemeJson
        {
            public string name;
            public string bindingGroup;
            public DeviceJson[] devices;

            [Serializable]
            internal partial struct DeviceJson
            {
                public string devicePath;
                public bool isOptional;
                public bool isOR;
            }
        }
    }
}
