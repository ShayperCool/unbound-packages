// Clean-room Unbound Input System implementation.
using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public abstract unsafe partial class InputControl
    {
        protected internal InputStateBlock m_StateBlock;
        internal InternedString m_Name;
        internal InternedString m_Layout;
        internal InternedString m_Variants;
        internal string m_Path;
        internal string m_DisplayName;
        internal string m_ShortDisplayName;
        internal InputDevice m_Device;
        internal InputControl m_Parent;
        internal InputControl[] m_Children = Array.Empty<InputControl>();
        internal InternedString[] m_Aliases = Array.Empty<InternedString>();
        internal InternedString[] m_Usages = Array.Empty<InternedString>();
        internal bool m_DontReset;
        internal bool m_Noisy;
        internal bool m_Synthetic;
        internal bool m_ConfigDirty = true;
        internal FourCC m_OptimizedControlDataType;

        public string name => m_Name.ToString();
        public string layout => m_Layout.ToString();
        public string variants => m_Variants.IsEmpty() ? "Default" : m_Variants.ToString();
        public InputDevice device => m_Device;
        public InputControl parent => m_Parent;
        public ReadOnlyArray<InputControl> children => new ReadOnlyArray<InputControl>(m_Children);
        public ReadOnlyArray<InternedString> usages => new ReadOnlyArray<InternedString>(m_Usages);
        public ReadOnlyArray<InternedString> aliases => new ReadOnlyArray<InternedString>(m_Aliases);
        public InputStateBlock stateBlock => m_StateBlock;
        public bool noisy { get => m_Noisy; internal set => m_Noisy = value; }
        public bool synthetic { get => m_Synthetic; internal set => m_Synthetic = value; }
        public FourCC optimizedControlDataType => m_OptimizedControlDataType;

        public string displayName
        {
            get
            {
                RefreshConfigurationIfNeeded();
                return !string.IsNullOrEmpty(m_DisplayName) ? m_DisplayName : name;
            }
            protected set => m_DisplayName = value;
        }

        public string shortDisplayName
        {
            get
            {
                RefreshConfigurationIfNeeded();
                return !string.IsNullOrEmpty(m_ShortDisplayName) ? m_ShortDisplayName : displayName;
            }
            protected set => m_ShortDisplayName = value;
        }

        public string path
        {
            get
            {
                if (m_Path == null)
                {
                    if (m_Parent == null)
                        m_Path = "/" + name;
                    else
                        m_Path = m_Parent.path + "/" + name;
                }
                return m_Path;
            }
        }

        public InputControl this[string path]
        {
            get
            {
                var ctrl = TryGetChildControl(path);
                if (ctrl == null)
                    throw new System.Collections.Generic.KeyNotFoundException($"Cannot find control '{path}' as child of '{this}'.");
                return ctrl;
            }
        }

        public abstract Type valueType { get; }
        public abstract int valueSizeInBytes { get; }

        public float magnitude => EvaluateMagnitude();

        protected internal void* currentStatePtr => m_Device != null ? m_Device.m_CurrentStatePtr : null;
        protected internal void* previousFrameStatePtr => m_Device != null ? m_Device.m_PreviousStatePtr : null;
        protected internal void* defaultStatePtr => m_Device != null ? m_Device.m_DefaultStatePtr : null;
        protected internal void* noiseMaskPtr => m_Device != null ? m_Device.m_NoiseMaskPtr : null;

        protected internal uint stateOffsetRelativeToDeviceRoot =>
            m_Device != null ? m_StateBlock.byteOffset - m_Device.m_StateBlock.byteOffset : m_StateBlock.byteOffset;

        protected InputControl()
        {
            m_StateBlock.byteOffset = InputStateBlock.AutomaticOffset;
        }

        internal void CallFinishSetupRecursive()
        {
            for (int i = 0; i < m_Children.Length; i++)
                m_Children[i].CallFinishSetupRecursive();
            FinishSetup();
            m_OptimizedControlDataType = CalculateOptimizedControlDataType();
        }

        protected virtual void FinishSetup() { }
        protected virtual void RefreshConfiguration() { }

        protected void RefreshConfigurationIfNeeded()
        {
            if (!m_ConfigDirty)
                return;
            m_ConfigDirty = false;
            RefreshConfiguration();
        }

        public void ApplyParameterChanges()
        {
            m_OptimizedControlDataType = CalculateOptimizedControlDataType();
        }

        protected virtual FourCC CalculateOptimizedControlDataType() => InputStateBlock.FormatInvalid;

        public float EvaluateMagnitude()
        {
            var ptr = currentStatePtr;
            return ptr != null ? EvaluateMagnitude(ptr) : 0f;
        }

        public virtual float EvaluateMagnitude(void* statePtr) => -1f;

        public abstract object ReadValueFromBufferAsObject(void* buffer, int bufferSize);
        public abstract object ReadValueFromStateAsObject(void* statePtr);
        public abstract void ReadValueFromStateIntoBuffer(void* statePtr, void* bufferPtr, int bufferSize);
        public abstract bool CompareValue(void* firstStatePtr, void* secondStatePtr);

        public virtual void WriteValueFromBufferIntoState(void* bufferPtr, int bufferSize, void* statePtr)
        {
            throw new NotSupportedException($"Control '{this}' does not support writing values from buffer.");
        }

        public virtual void WriteValueFromObjectIntoState(object value, void* statePtr)
        {
            throw new NotSupportedException($"Control '{this}' does not support writing values from object.");
        }

        public InputControl TryGetChildControl(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            return InputControlPath.TryFindChild(this, path);
        }

        public TControl TryGetChildControl<TControl>(string path) where TControl : InputControl
        {
            return TryGetChildControl(path) as TControl;
        }

        public InputControl GetChildControl(string path)
        {
            var ctrl = TryGetChildControl(path);
            if (ctrl == null)
                throw new ArgumentException($"Cannot find child control '{path}' on '{this}'.", nameof(path));
            return ctrl;
        }

        public TControl GetChildControl<TControl>(string path) where TControl : InputControl
        {
            var ctrl = GetChildControl(path);
            if (ctrl is TControl typed)
                return typed;
            throw new ArgumentException($"Child control '{path}' on '{this}' is of type '{ctrl.GetType().Name}', not '{typeof(TControl).Name}'.", nameof(path));
        }

        internal virtual void AssignProcessorsInternal(InputProcessor[] processors) { }

        internal bool MatchesNameOrAlias(string target)
        {
            if (string.Equals(m_Name.ToString(), target, StringComparison.OrdinalIgnoreCase))
                return true;
            for (int i = 0; i < m_Aliases.Length; i++)
            {
                if (string.Equals(m_Aliases[i].ToString(), target, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        internal bool HasUsage(string usage)
        {
            for (int i = 0; i < m_Usages.Length; i++)
            {
                if (string.Equals(m_Usages[i].ToString(), usage, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public override string ToString() => $"{layout}:{path}";
    }
}
