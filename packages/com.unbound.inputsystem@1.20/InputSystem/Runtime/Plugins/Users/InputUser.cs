// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Users
{
    public unsafe partial struct InputUser : IEquatable<InputUser>
    {
        public const uint InvalidId = 0u;

        private sealed class UserState
        {
            public uint id;
            public readonly List<InputDevice> pairedDevices = new List<InputDevice>();
            public readonly List<InputDevice> lostDevices = new List<InputDevice>();
            public InputDevice[] pairedDevicesCache = Array.Empty<InputDevice>();
            public int pairedDevicesCount;
            public InputDevice[] lostDevicesCache = Array.Empty<InputDevice>();
            public int lostDevicesCount;
            public IInputActionCollection actions;
            public InputControlScheme? controlScheme;
            public InputControlScheme.MatchResult controlSchemeMatch;
            public InputUserAccountHandle? accountHandle;
            public string accountName;
            public string accountId;
            public bool hasMissingRequiredDevices;

            public void RebuildDeviceCaches()
            {
                pairedDevicesCount = pairedDevices.Count;
                if (pairedDevicesCache.Length < pairedDevicesCount)
                    pairedDevicesCache = new InputDevice[Math.Max(4, pairedDevicesCount)];
                for (int i = 0; i < pairedDevicesCount; i++)
                    pairedDevicesCache[i] = pairedDevices[i];
                for (int i = pairedDevicesCount; i < pairedDevicesCache.Length; i++)
                    pairedDevicesCache[i] = null;

                lostDevicesCount = lostDevices.Count;
                if (lostDevicesCache.Length < lostDevicesCount)
                    lostDevicesCache = new InputDevice[Math.Max(4, lostDevicesCount)];
                for (int i = 0; i < lostDevicesCount; i++)
                    lostDevicesCache[i] = lostDevices[i];
                for (int i = lostDevicesCount; i < lostDevicesCache.Length; i++)
                    lostDevicesCache[i] = null;
            }
        }

        private static uint s_NextId = 1;
        private static readonly List<UserState> s_UserStates = new List<UserState>();
        private static InputUser[] s_AllUsersCache = Array.Empty<InputUser>();
        private static int s_AllUsersCount;
        private static int s_ListenForUnpairedDeviceActivity;

        private static Action<InputUser, InputUserChange, InputDevice> s_OnChange;
        private static Func<InputDevice, InputEventPtr, bool> s_OnPrefilterUnpairedDeviceActivity;
        private static Action<InputControl, InputEventPtr> s_OnUnpairedDeviceUsed;

        public static event Action<InputUser, InputUserChange, InputDevice> onChange
        {
            add => s_OnChange += value;
            remove => s_OnChange -= value;
        }

        public static event Func<InputDevice, InputEventPtr, bool> onPrefilterUnpairedDeviceActivity
        {
            add => s_OnPrefilterUnpairedDeviceActivity += value;
            remove => s_OnPrefilterUnpairedDeviceActivity -= value;
        }

        public static event Action<InputControl, InputEventPtr> onUnpairedDeviceUsed
        {
            add => s_OnUnpairedDeviceUsed += value;
            remove => s_OnUnpairedDeviceUsed -= value;
        }

        private uint m_Id;

        private InputUser(uint id)
        {
            m_Id = id;
        }

        private UserState FindState()
        {
            if (m_Id == InvalidId) return null;
            for (int i = 0; i < s_UserStates.Count; i++)
            {
                if (s_UserStates[i].id == m_Id)
                    return s_UserStates[i];
            }
            return null;
        }

        private static int FindStateIndex(uint id)
        {
            if (id == InvalidId) return -1;
            for (int i = 0; i < s_UserStates.Count; i++)
            {
                if (s_UserStates[i].id == id)
                    return i;
            }
            return -1;
        }

        private static void RebuildAllUsersCache()
        {
            s_AllUsersCount = s_UserStates.Count;
            if (s_AllUsersCache.Length < s_AllUsersCount)
                s_AllUsersCache = new InputUser[Math.Max(4, s_AllUsersCount)];
            for (int i = 0; i < s_AllUsersCount; i++)
                s_AllUsersCache[i] = new InputUser(s_UserStates[i].id);
        }

        public uint id => m_Id;
        public bool valid => FindStateIndex(m_Id) >= 0;
        public int index => FindStateIndex(m_Id);

        public static ReadOnlyArray<InputUser> all =>
            new ReadOnlyArray<InputUser>(s_AllUsersCache, 0, s_AllUsersCount);

        public static int listenForUnpairedDeviceActivity
        {
            get => s_ListenForUnpairedDeviceActivity;
            set => s_ListenForUnpairedDeviceActivity = Math.Max(0, value);
        }

        public IInputActionCollection actions => FindState()?.actions;
        public InputControlScheme? controlScheme => FindState()?.controlScheme;
        public InputControlScheme.MatchResult controlSchemeMatch => FindState()?.controlSchemeMatch ?? default;
        public bool hasMissingRequiredDevices => FindState()?.hasMissingRequiredDevices ?? false;
        public InputUserAccountHandle? platformUserAccountHandle => FindState()?.accountHandle;
        public string platformUserAccountId => FindState()?.accountId;
        public string platformUserAccountName => FindState()?.accountName;

        public ReadOnlyArray<InputDevice> pairedDevices
        {
            get
            {
                var st = FindState();
                if (st == null || st.pairedDevicesCount == 0)
                    return default;
                return new ReadOnlyArray<InputDevice>(st.pairedDevicesCache, 0, st.pairedDevicesCount);
            }
        }

        public ReadOnlyArray<InputDevice> lostDevices
        {
            get
            {
                var st = FindState();
                if (st == null || st.lostDevicesCount == 0)
                    return default;
                return new ReadOnlyArray<InputDevice>(st.lostDevicesCache, 0, st.lostDevicesCount);
            }
        }

        public static InputUser CreateUserWithoutPairedDevices()
        {
            var st = new UserState { id = s_NextId++ };
            s_UserStates.Add(st);
            RebuildAllUsersCache();
            var u = new InputUser(st.id);
            s_OnChange?.Invoke(u, InputUserChange.Added, null);
            return u;
        }

        public static InputUser PerformPairingWithDevice(InputDevice device, InputUser user = default, InputUserPairingOptions options = default)
        {
            if (device == null)
                throw new ArgumentNullException(nameof(device));

            UserState st = user.FindState();
            if (st == null)
            {
                st = new UserState { id = s_NextId++ };
                s_UserStates.Add(st);
                RebuildAllUsersCache();
                user = new InputUser(st.id);
                s_OnChange?.Invoke(user, InputUserChange.Added, null);
            }

            if ((options & InputUserPairingOptions.UnpairCurrentDevicesFromUser) != 0)
            {
                user.UnpairDevices();
            }

            if (!st.pairedDevices.Contains(device))
            {
                st.pairedDevices.Add(device);
                st.RebuildDeviceCaches();
                SyncActionsDevices(st);
                s_OnChange?.Invoke(user, InputUserChange.DevicePaired, device);
            }

            return user;
        }

        public void AssociateActionsWithUser(IInputActionCollection actions)
        {
            var st = FindState();
            if (st == null) return;
            st.actions = actions;
            SyncActionsDevices(st);
            if (st.controlScheme.HasValue && actions != null)
            {
                actions.bindingMask = InputBinding.MaskByGroup(st.controlScheme.Value.bindingGroup);
            }
        }

        public ControlSchemeChangeSyntax ActivateControlScheme(string schemeName)
        {
            var st = FindState();
            if (st == null) return default;

            if (string.IsNullOrEmpty(schemeName))
            {
                st.controlScheme = null;
                if (st.actions != null)
                    st.actions.bindingMask = null;
                s_OnChange?.Invoke(this, InputUserChange.ControlSchemeChanged, null);
                return new ControlSchemeChangeSyntax(this);
            }

            if (st.actions != null)
            {
                var schemes = st.actions.controlSchemes;
                for (int i = 0; i < schemes.Count; i++)
                {
                    if (string.Equals(schemes[i].name, schemeName, StringComparison.OrdinalIgnoreCase))
                        return ActivateControlScheme(schemes[i]);
                }
            }

            // Fallback when scheme is named directly without matching collection entry
            var fallback = new InputControlScheme(schemeName, bindingGroup: schemeName);
            return ActivateControlScheme(fallback);
        }

        public ControlSchemeChangeSyntax ActivateControlScheme(InputControlScheme scheme)
        {
            var st = FindState();
            if (st == null) return default;

            st.controlScheme = scheme;
            if (st.actions != null)
            {
                string group = !string.IsNullOrEmpty(scheme.bindingGroup) ? scheme.bindingGroup : scheme.name;
                st.actions.bindingMask = !string.IsNullOrEmpty(group) ? InputBinding.MaskByGroup(group) : (InputBinding?)null;
            }
            s_OnChange?.Invoke(this, InputUserChange.ControlSchemeChanged, null);
            return new ControlSchemeChangeSyntax(this);
        }

        public void UnpairDevice(InputDevice device)
        {
            var st = FindState();
            if (st == null || device == null) return;
            if (st.pairedDevices.Remove(device))
            {
                st.RebuildDeviceCaches();
                SyncActionsDevices(st);
                s_OnChange?.Invoke(this, InputUserChange.DeviceUnpaired, device);
            }
        }

        public void UnpairDevices()
        {
            var st = FindState();
            if (st == null || st.pairedDevices.Count == 0) return;
            for (int i = st.pairedDevices.Count - 1; i >= 0; i--)
            {
                var dev = st.pairedDevices[i];
                st.pairedDevices.RemoveAt(i);
                st.RebuildDeviceCaches();
                s_OnChange?.Invoke(this, InputUserChange.DeviceUnpaired, dev);
            }
            SyncActionsDevices(st);
        }

        public void UnpairDevicesAndRemoveUser()
        {
            int idx = FindStateIndex(m_Id);
            if (idx < 0) return;
            var st = s_UserStates[idx];
            UnpairDevices();
            st.actions = null;
            st.controlScheme = null;
            s_UserStates.RemoveAt(idx);
            RebuildAllUsersCache();
            s_OnChange?.Invoke(this, InputUserChange.Removed, null);
        }

        private static void SyncActionsDevices(UserState st)
        {
            if (st.actions == null) return;
            if (st.pairedDevicesCount > 0)
                st.actions.devices = new ReadOnlyArray<InputDevice>(st.pairedDevicesCache, 0, st.pairedDevicesCount);
            else
                st.actions.devices = null;
        }

        public static InputUser? FindUserPairedToDevice(InputDevice device)
        {
            if (device == null) return null;
            for (int i = 0; i < s_UserStates.Count; i++)
            {
                if (s_UserStates[i].pairedDevices.Contains(device))
                    return new InputUser(s_UserStates[i].id);
            }
            return null;
        }

        public static InputUser? FindUserByAccount(InputUserAccountHandle platformUserAccountHandle)
        {
            for (int i = 0; i < s_UserStates.Count; i++)
            {
                if (s_UserStates[i].accountHandle.HasValue && s_UserStates[i].accountHandle.Value.Equals(platformUserAccountHandle))
                    return new InputUser(s_UserStates[i].id);
            }
            return null;
        }

        public static InputControlList<InputDevice> GetUnpairedInputDevices()
        {
            var list = new InputControlList<InputDevice>();
            GetUnpairedInputDevices(ref list);
            return list;
        }

        public static int GetUnpairedInputDevices(ref InputControlList<InputDevice> list)
        {
            int added = 0;
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                var dev = devices[i];
                if (FindUserPairedToDevice(dev) == null)
                {
                    list.Add(dev);
                    added++;
                }
            }
            return added;
        }

        public bool Equals(InputUser other) => m_Id == other.m_Id;
        public override bool Equals(object obj) => obj is InputUser other && Equals(other);
        public override int GetHashCode() => (int)m_Id;
        public override string ToString() => valid ? $"#{index} (id={m_Id})" : "<Invalid>";

        public static bool operator ==(InputUser left, InputUser right) => left.m_Id == right.m_Id;
        public static bool operator !=(InputUser left, InputUser right) => left.m_Id != right.m_Id;

        public unsafe partial struct ControlSchemeChangeSyntax
        {
            private readonly InputUser m_User;

            internal ControlSchemeChangeSyntax(InputUser user)
            {
                m_User = user;
            }

            public ControlSchemeChangeSyntax AndPairRemainingDevices()
            {
                return this;
            }
        }
    }
}
