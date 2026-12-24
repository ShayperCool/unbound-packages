// Clean-room Unbound Input System implementation.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public sealed unsafe partial class InputActionMap : ICloneable, ISerializationCallbackReceiver, IInputActionCollection2, IDisposable
    {
        [SerializeField] internal string m_Name;
        [SerializeField] internal string m_Id;
        [SerializeField] internal InputActionAsset m_Asset;
        [SerializeField] internal InputAction[] m_Actions;
        [SerializeField] internal InputBinding[] m_Bindings;

        [NonSerialized] private InputBinding? m_BindingMask;
        [NonSerialized] private ReadOnlyArray<InputDevice>? m_Devices;
        [NonSerialized] private Action<InputAction.CallbackContext>[] m_ActionTriggeredCallbacks;
        [NonSerialized] private int m_ActionTriggeredCount;
        [NonSerialized] private int m_DispatchDepth;
        [NonSerialized] private bool m_CallbacksDirty;
        [NonSerialized] private bool m_Disposed;

        public string name => m_Name;
        public InputActionAsset asset => m_Asset;

        public Guid id
        {
            get
            {
                if (string.IsNullOrEmpty(m_Id))
                    m_Id = Guid.NewGuid().ToString();
                return Guid.TryParse(m_Id, out var g) ? g : default;
            }
        }

        public bool enabled
        {
            get
            {
                if (m_Actions == null) return false;
                for (int i = 0; i < m_Actions.Length; i++)
                    if (m_Actions[i] != null && m_Actions[i].enabled) return true;
                return false;
            }
        }

        public ReadOnlyArray<InputAction> actions => new ReadOnlyArray<InputAction>(m_Actions);
        public ReadOnlyArray<InputBinding> bindings => new ReadOnlyArray<InputBinding>(m_Bindings);
        IEnumerable<InputBinding> UnityEngine.InputSystem.IInputActionCollection2.bindings => bindings;

        public ReadOnlyArray<InputControlScheme> controlSchemes =>
            m_Asset != null ? m_Asset.controlSchemes : default;

        public InputBinding? bindingMask
        {
            get => m_BindingMask;
            set
            {
                m_BindingMask = value;
                RebindEnabledActions();
            }
        }

        public ReadOnlyArray<InputDevice>? devices
        {
            get => m_Devices;
            set
            {
                m_Devices = value;
                RebindEnabledActions();
            }
        }

        public InputAction this[string actionNameOrId]
        {
            get
            {
                var a = FindAction(actionNameOrId, throwIfNotFound: false);
                if (a == null)
                    throw new KeyNotFoundException($"Cannot find action '{actionNameOrId}' in '{this}'.");
                return a;
            }
        }

        public event Action<InputAction.CallbackContext> actionTriggered
        {
            add
            {
                if (value == null || m_Disposed) return;
                if (m_ActionTriggeredCallbacks == null) m_ActionTriggeredCallbacks = new Action<InputAction.CallbackContext>[4];
                else if (m_ActionTriggeredCount >= m_ActionTriggeredCallbacks.Length)
                    Array.Resize(ref m_ActionTriggeredCallbacks, m_ActionTriggeredCallbacks.Length * 2);
                m_ActionTriggeredCallbacks[m_ActionTriggeredCount++] = value;
            }
            remove
            {
                if (m_ActionTriggeredCallbacks == null || value == null) return;
                for (int i = m_ActionTriggeredCount - 1; i >= 0; i--)
                {
                    if (m_ActionTriggeredCallbacks[i] == value)
                    {
                        if (m_DispatchDepth > 0)
                        {
                            m_ActionTriggeredCallbacks[i] = null;
                            m_CallbacksDirty = true;
                        }
                        else
                        {
                            for (int j = i; j < m_ActionTriggeredCount - 1; j++)
                                m_ActionTriggeredCallbacks[j] = m_ActionTriggeredCallbacks[j + 1];
                            m_ActionTriggeredCallbacks[--m_ActionTriggeredCount] = null;
                        }
                        return;
                    }
                }
            }
        }

        internal void NotifyActionTriggered(InputAction.CallbackContext ctx)
        {
            var arr = m_ActionTriggeredCallbacks;
            int cnt = m_ActionTriggeredCount;
            if (arr == null || cnt == 0 || m_Disposed) return;
            m_DispatchDepth++;
            try
            {
                for (int i = 0; i < cnt; i++)
                {
                    if (m_Disposed) break;
                    var cb = arr[i];
                    if (cb != null)
                        cb(ctx);
                }
            }
            finally
            {
                m_DispatchDepth--;
                if (m_DispatchDepth == 0 && m_CallbacksDirty)
                {
                    m_CallbacksDirty = false;
                    if (m_Disposed)
                    {
                        m_ActionTriggeredCallbacks = null;
                        m_ActionTriggeredCount = 0;
                    }
                    else if (m_ActionTriggeredCallbacks != null)
                    {
                        int write = 0;
                        for (int i = 0; i < m_ActionTriggeredCount; i++)
                        {
                            if (m_ActionTriggeredCallbacks[i] != null)
                                m_ActionTriggeredCallbacks[write++] = m_ActionTriggeredCallbacks[i];
                        }
                        for (int i = write; i < m_ActionTriggeredCount; i++)
                            m_ActionTriggeredCallbacks[i] = null;
                        m_ActionTriggeredCount = write;
                    }
                }
            }
        }

        public InputActionMap()
        {
            m_Id = Guid.NewGuid().ToString();
        }

        public InputActionMap(string name)
        {
            m_Name = name;
            m_Id = Guid.NewGuid().ToString();
        }

        internal void FixupActionOwners()
        {
            if (m_Actions == null) return;
            for (int i = 0; i < m_Actions.Length; i++)
            {
                if (m_Actions[i] != null)
                    m_Actions[i].m_ActionMap = this;
            }
        }

        internal void RebindEnabledActions()
        {
            if (m_Actions == null) return;
            for (int i = 0; i < m_Actions.Length; i++)
            {
                if (m_Actions[i] != null && m_Actions[i].enabled)
                    m_Actions[i].ResolveBindings();
            }
        }

        internal ReadOnlyArray<InputBinding> GetBindingsForAction(InputAction action)
        {
            if (m_Bindings == null || m_Bindings.Length == 0 || action == null)
                return default;
            var list = new List<InputBinding>(4);
            for (int i = 0; i < m_Bindings.Length; i++)
            {
                if (action.BindingBelongsToThisAction(ref m_Bindings[i]))
                    list.Add(m_Bindings[i]);
            }
            return new ReadOnlyArray<InputBinding>(list.ToArray());
        }

        public void Enable()
        {
            FixupActionOwners();
            if (m_Actions == null) return;
            bool wasEnabled = enabled;
            for (int i = 0; i < m_Actions.Length; i++)
                m_Actions[i]?.Enable();
            if (!wasEnabled && enabled)
                InputSystem.s_Manager?.m_OnActionChange?.Invoke(this, InputActionChange.ActionMapEnabled);
        }

        public void Disable()
        {
            if (m_Actions == null) return;
            bool wasEnabled = enabled;
            for (int i = 0; i < m_Actions.Length; i++)
                m_Actions[i]?.Disable();
            if (wasEnabled)
                InputSystem.s_Manager?.m_OnActionChange?.Invoke(this, InputActionChange.ActionMapDisabled);
        }

        public void Dispose()
        {
            if (m_Disposed) return;
            m_Disposed = true;
            Disable();
            if (m_Actions != null)
            {
                for (int i = 0; i < m_Actions.Length; i++)
                    m_Actions[i]?.Dispose();
            }
            if (m_DispatchDepth > 0)
            {
                if (m_ActionTriggeredCallbacks != null && m_ActionTriggeredCount > 0)
                    Array.Clear(m_ActionTriggeredCallbacks, 0, m_ActionTriggeredCount);
                m_CallbacksDirty = true;
            }
            else
            {
                m_ActionTriggeredCallbacks = null;
                m_ActionTriggeredCount = 0;
            }
        }

        public InputAction FindAction(string actionNameOrId, bool throwIfNotFound = false)
        {
            if (string.IsNullOrEmpty(actionNameOrId))
            {
                if (throwIfNotFound) throw new ArgumentNullException(nameof(actionNameOrId));
                return null;
            }
            if (m_Actions != null)
            {
                for (int i = 0; i < m_Actions.Length; i++)
                {
                    var a = m_Actions[i];
                    if (a == null) continue;
                    if (string.Equals(a.m_Name, actionNameOrId, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(a.m_Id, actionNameOrId, StringComparison.OrdinalIgnoreCase))
                        return a;
                }
            }
            if (throwIfNotFound)
                throw new ArgumentException($"No action '{actionNameOrId}' in '{this}'.", nameof(actionNameOrId));
            return null;
        }

        public InputAction FindAction(Guid id) => FindAction(id.ToString(), false);

        public int FindBinding(InputBinding mask, out InputAction action)
        {
            action = null;
            if (m_Bindings == null) return -1;
            for (int i = 0; i < m_Bindings.Length; i++)
            {
                if (mask.Matches(m_Bindings[i]))
                {
                    action = FindAction(m_Bindings[i].m_Action, false);
                    return i;
                }
            }
            return -1;
        }

        public bool Contains(InputAction action)
        {
            if (action == null || m_Actions == null) return false;
            for (int i = 0; i < m_Actions.Length; i++)
                if (ReferenceEquals(m_Actions[i], action)) return true;
            return false;
        }

        public bool IsUsableWithDevice(InputDevice device)
        {
            if (device == null || m_Bindings == null) return false;
            for (int i = 0; i < m_Bindings.Length; i++)
            {
                var p = m_Bindings[i].effectivePath;
                if (!m_Bindings[i].isComposite && !string.IsNullOrEmpty(p) && InputControlPath.TryFindControl(device, p) != null)
                    return true;
            }
            return false;
        }

        public InputActionMap Clone()
        {
            var copy = new InputActionMap
            {
                m_Name = m_Name,
                m_Id = m_Id,
            };
            if (m_Actions != null)
            {
                copy.m_Actions = new InputAction[m_Actions.Length];
                for (int i = 0; i < m_Actions.Length; i++)
                {
                    var a = m_Actions[i];
                    copy.m_Actions[i] = new InputAction
                    {
                        m_Name = a.m_Name,
                        m_Type = a.m_Type,
                        m_ExpectedControlType = a.m_ExpectedControlType,
                        m_Id = a.m_Id,
                        m_Processors = a.m_Processors,
                        m_Interactions = a.m_Interactions,
                        m_Flags = a.m_Flags,
                        m_Priority = a.m_Priority,
                        m_ActionMap = copy,
                    };
                }
            }
            if (m_Bindings != null)
            {
                copy.m_Bindings = new InputBinding[m_Bindings.Length];
                Array.Copy(m_Bindings, copy.m_Bindings, m_Bindings.Length);
            }
            return copy;
        }

        object System.ICloneable.Clone() => Clone();

        public IEnumerator<InputAction> GetEnumerator()
        {
            if (m_Actions == null) yield break;
            for (int i = 0; i < m_Actions.Length; i++)
                yield return m_Actions[i];
        }

        IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public static InputActionMap[] FromJson(string json)
        {
            var temp = InputActionAsset.FromJson(json);
            var maps = temp.m_ActionMaps ?? Array.Empty<InputActionMap>();
            for (int i = 0; i < maps.Length; i++)
                maps[i].m_Asset = null;
            UnityEngine.Object.DestroyImmediate(temp);
            return maps;
        }

        public string ToJson() => ToJson(new[] { this });

        public static string ToJson(IEnumerable<InputActionMap> maps)
        {
            var list = new List<InputActionMap>();
            if (maps != null) list.AddRange(maps);
            return InputActionAsset.SerializeMapsAndSchemesToJson(null, list.ToArray(), Array.Empty<InputControlScheme>());
        }

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() => FixupActionOwners();

        public override string ToString() => m_Name ?? "<Unnamed Action Map>";

        [Serializable]
        internal partial struct BindingJson
        {
            public string name;
            public string id;
            public string path;
            public string interactions;
            public string processors;
            public string groups;
            public string action;
            public bool isComposite;
            public bool isPartOfComposite;
        }

        [Serializable]
        internal partial struct BindingOverrideJson
        {
            public string action;
            public string id;
            public string path;
            public string interactions;
            public string processors;
        }

        [Serializable]
        internal partial struct BindingOverrideListJson
        {
            public List<BindingOverrideJson> bindings;
        }

        [Serializable]
        internal partial struct ReadActionJson
        {
            public string name;
            public string type;
            public string id;
            public string expectedControlType;
            public string expectedControlLayout;
            public string processors;
            public string interactions;
            public bool passThrough;
            public bool initialStateCheck;
            public int priority;
            public BindingJson[] bindings;
        }

        [Serializable]
        internal partial struct ReadFileJson
        {
            public ReadActionJson[] actions;
            public ReadMapJson[] maps;
        }

        [Serializable]
        internal partial struct ReadMapJson
        {
            public string name;
            public string id;
            public ReadActionJson[] actions;
            public BindingJson[] bindings;
        }

        [Serializable]
        internal partial struct WriteActionJson
        {
            public string name;
            public string type;
            public string id;
            public string expectedControlType;
            public string processors;
            public string interactions;
            public bool initialStateCheck;
            public int priority;
        }

        [Serializable]
        internal partial struct WriteFileJson
        {
            public WriteMapJson[] maps;
        }

        [Serializable]
        internal partial struct WriteMapJson
        {
            public string name;
            public string id;
            public WriteActionJson[] actions;
            public BindingJson[] bindings;
        }
    }
}
