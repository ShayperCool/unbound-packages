// Clean-room Unbound Input System implementation (zero-alloc action evaluation & dispatch).
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public sealed unsafe partial class InputAction : ICloneable, IDisposable
    {
        [SerializeField] internal string m_Name;
        [SerializeField] internal InputActionType m_Type;
        [Serialization.FormerlySerializedAs("m_ExpectedControlLayout")]
        [SerializeField] internal string m_ExpectedControlType;
        [SerializeField] internal string m_Id;
        [SerializeField] internal string m_Processors;
        [SerializeField] internal string m_Interactions;
        [SerializeField] internal InputBinding[] m_SingletonActionBindings;
        [SerializeField] internal ActionFlags m_Flags;
        [SerializeField] internal int m_Priority;

        [NonSerialized] internal InputActionMap m_ActionMap;
        [NonSerialized] internal bool m_Enabled;
        [NonSerialized] internal InputBinding? m_BindingMask;

        // Runtime compiled state (built on Enable / ResolveBindings; 0 B alloc during steady-state Update/ReadValue!)
        [NonSerialized] private ResolvedBinding[] m_ResolvedBindings;
        [NonSerialized] private InputControl[] m_BoundControls = Array.Empty<InputControl>();
        [NonSerialized] private InputProcessor[] m_ActionProcessors;
        [NonSerialized] private IInputInteraction[] m_ActionInteractions;

        // Current dynamic evaluation state (all inline value fields - 0 B alloc!)
        [NonSerialized] private InputActionPhase m_Phase = InputActionPhase.Disabled;
        [NonSerialized] private InputControl m_ActiveControl;
        [NonSerialized] private int m_ActiveBindingIndex = -1;
        [NonSerialized] private IInputInteraction m_ActiveInteraction;
        [NonSerialized] private double m_StartTime;
        [NonSerialized] private double m_LastTime;
        [NonSerialized] private bool m_IsPressed;
        [NonSerialized] private float m_LastMagnitude;
        [NonSerialized] private uint m_LastPressedUpdateCount;
        [NonSerialized] private uint m_LastReleasedUpdateCount;
        [NonSerialized] private uint m_LastPerformedUpdateCount;
        [NonSerialized] private uint m_LastCompletedUpdateCount;
        [NonSerialized] private uint m_LastPressedDynamicCount;
        [NonSerialized] private uint m_LastReleasedDynamicCount;
        [NonSerialized] private uint m_LastPerformedDynamicCount;
        [NonSerialized] private uint m_LastCompletedDynamicCount;

        // Inline 16-byte cached value storage for zero-alloc Value/PassThrough change detection & reads
        [NonSerialized] private Vector4 m_CachedValue;
        [NonSerialized] private bool m_HasCachedValue;

        // Interaction timeout state
        [NonSerialized] private double m_TimeoutDeadline;
        [NonSerialized] private double m_TimeoutStartTime;
        [NonSerialized] private float m_TimeoutDuration;
        [NonSerialized] private bool m_HasActiveTimeout;
        [NonSerialized] private int m_TimeoutBindingIndex = -1;
        [NonSerialized] private int m_TimeoutInteractionIndex = -1;

        // Re-entrancy-safe zero-alloc callback arrays
        [NonSerialized] private Action<CallbackContext>[] m_StartedCallbacks;
        [NonSerialized] private int m_StartedCount;
        [NonSerialized] private Action<CallbackContext>[] m_PerformedCallbacks;
        [NonSerialized] private int m_PerformedCount;
        [NonSerialized] private Action<CallbackContext>[] m_CanceledCallbacks;
        [NonSerialized] private int m_CanceledCount;
        [NonSerialized] private int m_DispatchDepth;
        [NonSerialized] private bool m_CallbacksDirty;
        [NonSerialized] private bool m_Disposed;

        internal struct CompositePart
        {
            public int partNumber;
            public InputControl control;
            public InputProcessor[] processors;
            public double pressTime;
            public bool wasPressed;
        }

        internal struct ResolvedBinding
        {
            public int bindingIndex;
            public bool isComposite;
            public InputControl control;
            public InputBindingComposite composite;
            public CompositePart[] parts;
            public InputProcessor[] processors;
            public IInputInteraction[] interactions;
            public bool hasCustomInteractions;
            public float lastFloat;
            public Vector4 lastVec4;
            public bool wasActuated;
        }

        internal bool HasActiveTimeout => m_HasActiveTimeout;

        public string name => m_Name;
        public InputActionType type => m_Type;

        public Guid id
        {
            get
            {
                if (string.IsNullOrEmpty(m_Id))
                    m_Id = Guid.NewGuid().ToString();
                return Guid.TryParse(m_Id, out var g) ? g : default;
            }
        }

        public string expectedControlType
        {
            get => m_ExpectedControlType;
            set => m_ExpectedControlType = value;
        }

        public string processors => m_Processors;
        public string interactions => m_Interactions;
        public InputActionMap actionMap => m_ActionMap;
        public InputBinding? bindingMask
        {
            get => m_BindingMask;
            set
            {
                m_BindingMask = value;
                if (m_Enabled) ResolveBindings();
            }
        }

        public ReadOnlyArray<InputBinding> bindings
        {
            get
            {
                if (m_ActionMap == null)
                    return new ReadOnlyArray<InputBinding>(m_SingletonActionBindings);
                return m_ActionMap.GetBindingsForAction(this);
            }
        }

        public ReadOnlyArray<InputControl> controls => new ReadOnlyArray<InputControl>(m_BoundControls);
        public InputActionPhase phase => m_Phase;
        public bool inProgress => m_Phase == InputActionPhase.Started || m_Phase == InputActionPhase.Performed;
        public bool enabled => m_Enabled;
        public bool triggered => WasPerformedThisFrame();
        public InputControl activeControl => m_ActiveControl;

        public Type activeValueType
        {
            get
            {
                if (m_ActiveBindingIndex >= 0 && m_ResolvedBindings != null && m_ActiveBindingIndex < m_ResolvedBindings.Length)
                {
                    ref var rb = ref m_ResolvedBindings[m_ActiveBindingIndex];
                    if (rb.isComposite && rb.composite != null) return rb.composite.valueType;
                    if (rb.control != null) return rb.control.valueType;
                }
                if (m_ActiveControl != null) return m_ActiveControl.valueType;
                if (m_ResolvedBindings != null && m_ResolvedBindings.Length > 0)
                {
                    ref var rb = ref m_ResolvedBindings[0];
                    if (rb.isComposite && rb.composite != null) return rb.composite.valueType;
                    if (rb.control != null) return rb.control.valueType;
                }
                return null;
            }
        }

        public bool wantsInitialStateCheck
        {
            get => m_Type == InputActionType.Value || (m_Flags & ActionFlags.WantsInitialStateCheck) != 0;
            set
            {
                if (value) m_Flags |= ActionFlags.WantsInitialStateCheck;
                else m_Flags &= ~ActionFlags.WantsInitialStateCheck;
            }
        }

        public int Priority
        {
            get => m_Priority;
            set => m_Priority = value;
        }

        public event Action<CallbackContext> started
        {
            add => AddCallback(ref m_StartedCallbacks, ref m_StartedCount, value);
            remove => RemoveCallback(m_StartedCallbacks, ref m_StartedCount, value);
        }

        public event Action<CallbackContext> performed
        {
            add => AddCallback(ref m_PerformedCallbacks, ref m_PerformedCount, value);
            remove => RemoveCallback(m_PerformedCallbacks, ref m_PerformedCount, value);
        }

        public event Action<CallbackContext> canceled
        {
            add => AddCallback(ref m_CanceledCallbacks, ref m_CanceledCount, value);
            remove => RemoveCallback(m_CanceledCallbacks, ref m_CanceledCount, value);
        }

        private static void AddCallback(ref Action<CallbackContext>[] arr, ref int count, Action<CallbackContext> cb)
        {
            if (cb == null) return;
            if (arr == null) arr = new Action<CallbackContext>[4];
            else if (count >= arr.Length) Array.Resize(ref arr, arr.Length * 2);
            arr[count++] = cb;
        }

        private void RemoveCallback(Action<CallbackContext>[] arr, ref int count, Action<CallbackContext> cb)
        {
            if (arr == null || cb == null) return;
            for (int i = count - 1; i >= 0; i--)
            {
                if (arr[i] == cb)
                {
                    if (m_DispatchDepth > 0)
                    {
                        arr[i] = null;
                        m_CallbacksDirty = true;
                    }
                    else
                    {
                        for (int j = i; j < count - 1; j++)
                            arr[j] = arr[j + 1];
                        arr[--count] = null;
                    }
                    return;
                }
            }
        }

        private static void CompactCallbacks(Action<CallbackContext>[] arr, ref int count)
        {
            if (arr == null || count == 0) return;
            int write = 0;
            for (int read = 0; read < count; read++)
            {
                if (arr[read] != null)
                    arr[write++] = arr[read];
            }
            for (int i = write; i < count; i++)
                arr[i] = null;
            count = write;
        }

        public InputAction()
        {
            m_Id = Guid.NewGuid().ToString();
        }

        public InputAction(string name = null, InputActionType type = InputActionType.Value, string binding = null, string interactions = null, string processors = null, string expectedControlType = null)
        {
            m_Name = name;
            m_Type = type;
            m_Interactions = interactions;
            m_Processors = processors;
            m_ExpectedControlType = expectedControlType;
            m_Id = Guid.NewGuid().ToString();
            if (!string.IsNullOrEmpty(binding))
            {
                var b = new InputBinding(binding, action: name);
                b.GenerateId();
                m_SingletonActionBindings = new[] { b };
            }
        }

        public void Enable()
        {
            if (m_Enabled) return;
            m_Enabled = true;
            m_Phase = InputActionPhase.Waiting;
            var mgr = InputSystem.EnsureInitialized();
            mgr.RegisterEnabledAction(this);
            ResolveBindings();

            if (wantsInitialStateCheck)
            {
                EvaluateBindings(InputState.currentTime, initialCheck: true);
            }
            mgr.m_OnActionChange?.Invoke(this, InputActionChange.ActionEnabled);
        }

        public void Disable()
        {
            if (!m_Enabled) return;
            if (m_Phase == InputActionPhase.Started || m_Phase == InputActionPhase.Performed)
            {
                FireTransition(InputActionPhase.Canceled, InputState.currentTime, m_ActiveControl, m_ActiveInteraction);
            }
            m_Enabled = false;
            m_Phase = InputActionPhase.Disabled;
            m_IsPressed = false;
            m_HasActiveTimeout = false;
            m_TimeoutBindingIndex = -1;
            m_TimeoutInteractionIndex = -1;
            ResetInteractions();
            var mgr = InputSystem.s_Manager;
            mgr?.UnregisterActionSubscriptions(this);
            mgr?.UnregisterEnabledAction(this);
            mgr?.m_OnActionChange?.Invoke(this, InputActionChange.ActionDisabled);
        }

        public void Reset()
        {
            bool wasEnabled = m_Enabled;
            if (wasEnabled) Disable();
            m_ActiveControl = null;
            m_ActiveBindingIndex = -1;
            m_ActiveInteraction = null;
            m_LastMagnitude = 0f;
            m_IsPressed = false;
            m_CachedValue = default;
            m_HasCachedValue = false;
            if (wasEnabled) Enable();
        }

        public void Dispose()
        {
            m_Disposed = true;
            Disable();
            if (m_DispatchDepth > 0)
            {
                if (m_StartedCallbacks != null) Array.Clear(m_StartedCallbacks, 0, m_StartedCount);
                if (m_PerformedCallbacks != null) Array.Clear(m_PerformedCallbacks, 0, m_PerformedCount);
                if (m_CanceledCallbacks != null) Array.Clear(m_CanceledCallbacks, 0, m_CanceledCount);
                m_CallbacksDirty = true;
            }
            else
            {
                m_StartedCallbacks = null; m_StartedCount = 0;
                m_PerformedCallbacks = null; m_PerformedCount = 0;
                m_CanceledCallbacks = null; m_CanceledCount = 0;
            }
            m_ResolvedBindings = null;
            m_BoundControls = Array.Empty<InputControl>();
        }

        public InputAction Clone()
        {
            var copy = new InputAction
            {
                m_Name = m_Name,
                m_Type = m_Type,
                m_ExpectedControlType = m_ExpectedControlType,
                m_Id = m_Id,
                m_Processors = m_Processors,
                m_Interactions = m_Interactions,
                m_Flags = m_Flags,
                m_Priority = m_Priority,
            };
            var bs = bindings;
            if (bs.Count > 0)
            {
                copy.m_SingletonActionBindings = new InputBinding[bs.Count];
                for (int i = 0; i < bs.Count; i++)
                    copy.m_SingletonActionBindings[i] = bs[i];
            }
            return copy;
        }

        object System.ICloneable.Clone() => Clone();

        internal InputBinding[] GetRawBindingsArray(out int startIdx, out int endIdx)
        {
            if (m_ActionMap == null)
            {
                startIdx = 0;
                endIdx = m_SingletonActionBindings?.Length ?? 0;
                return m_SingletonActionBindings;
            }
            startIdx = 0;
            endIdx = m_ActionMap.m_Bindings?.Length ?? 0;
            return m_ActionMap.m_Bindings;
        }

        internal bool BindingBelongsToThisAction(ref InputBinding b)
        {
            if (m_ActionMap == null) return true;
            if (string.IsNullOrEmpty(b.m_Action)) return false;
            return string.Equals(b.m_Action, m_Name, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrEmpty(m_Id) && string.Equals(b.m_Action, m_Id, StringComparison.OrdinalIgnoreCase));
        }

        internal InputBinding? GetEffectiveBindingMask()
        {
            if (m_BindingMask.HasValue) return m_BindingMask;
            if (m_ActionMap != null)
            {
                if (m_ActionMap.bindingMask.HasValue) return m_ActionMap.bindingMask;
                if (m_ActionMap.m_Asset != null && m_ActionMap.m_Asset.bindingMask.HasValue)
                    return m_ActionMap.m_Asset.bindingMask;
            }
            return null;
        }

        internal ReadOnlyArray<InputDevice>? GetEffectiveDevices()
        {
            if (m_ActionMap != null)
            {
                if (m_ActionMap.devices.HasValue) return m_ActionMap.devices;
                if (m_ActionMap.m_Asset != null && m_ActionMap.m_Asset.devices.HasValue)
                    return m_ActionMap.m_Asset.devices;
            }
            return null;
        }

        internal void ResolveBindings()
        {
            if (m_Phase == InputActionPhase.Started || m_Phase == InputActionPhase.Performed)
            {
                if (m_Enabled && !m_Disposed)
                    FireTransition(InputActionPhase.Canceled, InputState.currentTime, m_ActiveControl, m_ActiveInteraction);
                m_Phase = m_Enabled && !m_Disposed ? InputActionPhase.Waiting : InputActionPhase.Disabled;
                m_IsPressed = false;
                m_LastMagnitude = 0f;
                m_HasCachedValue = false;
                m_CachedValue = default;
            }

            if (!m_Enabled || m_Disposed)
            {
                m_ResolvedBindings = null;
                m_BoundControls = Array.Empty<InputControl>();
                m_ActiveBindingIndex = -1;
                m_ActiveControl = null;
                m_ActiveInteraction = null;
                m_HasActiveTimeout = false;
                m_TimeoutBindingIndex = -1;
                m_TimeoutInteractionIndex = -1;
                return;
            }

            var mgr = InputSystem.EnsureInitialized();
            mgr.m_OnActionChange?.Invoke(this, InputActionChange.BoundControlsAboutToChange);
            mgr.UnregisterActionSubscriptions(this);

            m_ActionProcessors = BuildProcessors(m_Processors);
            m_ActionInteractions = BuildInteractions(m_Interactions);

            var allBindings = GetRawBindingsArray(out int start, out int end);
            var mask = GetEffectiveBindingMask();
            var allowedDevices = GetEffectiveDevices();
            var activeDevices = allowedDevices.HasValue ? allowedDevices.Value : InputSystem.devices;

            var resolved = new List<ResolvedBinding>(4);
            var boundControlsList = new List<InputControl>(4);
            var matchedControlsScratch = new List<InputControl>(4);

            if (allBindings != null)
            {
                for (int i = start; i < end; i++)
                {
                    var b = allBindings[i];
                    if (!BindingBelongsToThisAction(ref b)) continue;
                    if (b.isPartOfComposite) continue;

                    if (b.isComposite)
                    {
                        var comp = BuildComposite(b.effectivePath);
                        if (comp == null) continue;

                        var partBindings = new List<CompositePart>(4);
                        var compType = comp.GetType();
                        int nextPartNum = 1;
                        var partNameToNum = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                        // Scan following part-of-composite bindings
                        int j = i + 1;
                        while (j < end && allBindings[j].isPartOfComposite)
                        {
                            var pb = allBindings[j];
                            j++;
                            if (mask.HasValue && !mask.Value.Matches(pb))
                                continue;
                            string ppath = pb.effectivePath;
                            if (string.IsNullOrEmpty(ppath)) continue;

                            string partName = pb.name ?? "";
                            if (!partNameToNum.TryGetValue(partName, out int partNum))
                            {
                                partNum = nextPartNum++;
                                partNameToNum[partName] = partNum;
                                var f = compType.GetField(partName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
                                if (f != null && f.FieldType == typeof(int))
                                    f.SetValue(comp, partNum);
                            }

                            var partProcs = BuildProcessors(pb.effectiveProcessors);
                            matchedControlsScratch.Clear();
                            for (int d = 0; d < activeDevices.Count; d++)
                                InputControlPath.CollectControls(activeDevices[d], ppath, 0, matchedControlsScratch);

                            for (int c = 0; c < matchedControlsScratch.Count; c++)
                            {
                                var ctrl = matchedControlsScratch[c];
                                partBindings.Add(new CompositePart
                                {
                                    partNumber = partNum,
                                    control = ctrl,
                                    processors = partProcs,
                                });
                                boundControlsList.Add(ctrl);
                                if (ctrl.device != null)
                                    mgr.RegisterActionSubscription(this, ctrl.device.deviceId);
                            }
                        }

                        var partsArr = partBindings.ToArray();
                        var compCtx = new InputBindingCompositeContext { m_Parts = partsArr };
                        comp.CallFinishSetup(ref compCtx);

                        var bProcs = CombineProcessors(BuildProcessors(b.effectiveProcessors), m_ActionProcessors);
                        var bInter = BuildInteractions(b.effectiveInteractions);
                        if (bInter == null && m_ActionInteractions != null)
                            bInter = BuildInteractions(m_Interactions);

                        resolved.Add(new ResolvedBinding
                        {
                            bindingIndex = i,
                            isComposite = true,
                            composite = comp,
                            parts = partsArr,
                            processors = bProcs,
                            interactions = bInter,
                            hasCustomInteractions = bInter != null && bInter.Length > 0,
                        });
                    }
                    else
                    {
                        if (mask.HasValue && !mask.Value.Matches(b))
                            continue;
                        string bpath = b.effectivePath;
                        if (string.IsNullOrEmpty(bpath)) continue;

                        matchedControlsScratch.Clear();
                        for (int d = 0; d < activeDevices.Count; d++)
                            InputControlPath.CollectControls(activeDevices[d], bpath, 0, matchedControlsScratch);

                        var bProcs = CombineProcessors(BuildProcessors(b.effectiveProcessors), m_ActionProcessors);
                        for (int c = 0; c < matchedControlsScratch.Count; c++)
                        {
                            var ctrl = matchedControlsScratch[c];
                            var bInter = BuildInteractions(b.effectiveInteractions);
                            if (bInter == null && m_ActionInteractions != null)
                                bInter = BuildInteractions(m_Interactions);

                            resolved.Add(new ResolvedBinding
                            {
                                bindingIndex = i,
                                isComposite = false,
                                control = ctrl,
                                processors = bProcs,
                                interactions = bInter,
                                hasCustomInteractions = bInter != null && bInter.Length > 0,
                            });
                            boundControlsList.Add(ctrl);
                            if (ctrl.device != null)
                                mgr.RegisterActionSubscription(this, ctrl.device.deviceId);
                        }
                    }
                }
            }

            m_ResolvedBindings = resolved.Count > 0 ? resolved.ToArray() : Array.Empty<ResolvedBinding>();
            m_BoundControls = boundControlsList.Count > 0 ? boundControlsList.ToArray() : Array.Empty<InputControl>();
            m_ActiveBindingIndex = -1;
            m_ActiveControl = null;
            m_ActiveInteraction = null;
            m_HasActiveTimeout = false;
            m_TimeoutBindingIndex = -1;
            m_TimeoutInteractionIndex = -1;
            mgr.m_OnActionChange?.Invoke(this, InputActionChange.BoundControlsChanged);
        }

        private static InputProcessor[] BuildProcessors(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec)) return null;
            var mgr = InputSystem.EnsureInitialized();
            var list = new List<InputProcessor>(2);
            foreach (var np in NameAndParameters.ParseMultiple(spec))
            {
                var type = mgr.TryFindProcessor(np.name);
                if (type == null || type.IsAbstract) continue;
                var proc = (InputProcessor)Activator.CreateInstance(type);
                if (np.parameters.Count > 0)
                    NamedValue.ApplyAllToObject(proc, np.parameters);
                list.Add(proc);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        private static InputProcessor[] CombineProcessors(InputProcessor[] first, InputProcessor[] second)
        {
            if (first == null || first.Length == 0) return second;
            if (second == null || second.Length == 0) return first;
            var arr = new InputProcessor[first.Length + second.Length];
            Array.Copy(first, 0, arr, 0, first.Length);
            Array.Copy(second, 0, arr, first.Length, second.Length);
            return arr;
        }

        private static IInputInteraction[] BuildInteractions(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec)) return null;
            var mgr = InputSystem.EnsureInitialized();
            var list = new List<IInputInteraction>(2);
            foreach (var np in NameAndParameters.ParseMultiple(spec))
            {
                var type = mgr.TryFindInteraction(np.name);
                if (type == null || type.IsAbstract) continue;
                var inter = (IInputInteraction)Activator.CreateInstance(type);
                if (np.parameters.Count > 0)
                    NamedValue.ApplyAllToObject(inter, np.parameters);
                list.Add(inter);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        private static InputBindingComposite BuildComposite(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec)) return null;
            var np = NameAndParameters.Parse(spec);
            var type = InputSystem.EnsureInitialized().TryFindComposite(np.name);
            if (type == null || type.IsAbstract) return null;
            var comp = (InputBindingComposite)Activator.CreateInstance(type);
            if (np.parameters.Count > 0)
                NamedValue.ApplyAllToObject(comp, np.parameters);
            return comp;
        }

        private void ResetInteractions()
        {
            var rbs = m_ResolvedBindings;
            if (rbs == null) return;
            for (int i = 0; i < rbs.Length; i++)
            {
                var inters = rbs[i].interactions;
                if (inters == null) continue;
                for (int k = 0; k < inters.Length; k++)
                    inters[k]?.Reset();
            }
        }

        internal void EvaluateOnDeviceChange(InputDevice dev, double time)
        {
            EvaluateBindings(time, initialCheck: false);
        }

        internal void CheckTimeouts(double now)
        {
            if (!m_HasActiveTimeout || now < m_TimeoutDeadline)
                return;

            m_HasActiveTimeout = false;
            int bi = m_TimeoutBindingIndex;
            int ii = m_TimeoutInteractionIndex;
            m_TimeoutBindingIndex = -1;
            m_TimeoutInteractionIndex = -1;

            var rbs = m_ResolvedBindings;
            if (rbs == null || (uint)bi >= (uint)rbs.Length) return;
            ref var rb = ref rbs[bi];
            if (rb.interactions == null || (uint)ii >= (uint)rb.interactions.Length) return;
            var inter = rb.interactions[ii];
            if (inter == null) return;

            float mag = ComputeBindingMagnitude(ref rb);
            var ctx = new InputInteractionContext
            {
                m_Action = this,
                m_Control = rb.isComposite ? GetFirstCompositeControl(ref rb) : rb.control,
                m_Interaction = inter,
                m_Phase = m_Phase,
                m_Time = now,
                m_StartTime = m_StartTime,
                m_Magnitude = mag,
                m_TimerHasExpired = true,
            };
            inter.Process(ref ctx);
            ApplyInteractionResult(ref ctx, bi, ii, now);
        }

        private void EvaluateBindings(double time, bool initialCheck)
        {
            var rbs = m_ResolvedBindings;
            if (rbs == null || rbs.Length == 0) return;

            // Update composite part press times (0 B alloc)
            for (int i = 0; i < rbs.Length; i++)
            {
                ref var rb = ref rbs[i];
                if (!rb.isComposite || rb.parts == null) continue;
                for (int p = 0; p < rb.parts.Length; p++)
                {
                    var ctrl = rb.parts[p].control;
                    if (ctrl == null) continue;
                    bool pressed = ctrl.EvaluateMagnitude() >= InputSystem.settings.defaultButtonPressPoint;
                    if (pressed && !rb.parts[p].wasPressed)
                        rb.parts[p].pressTime = time;
                    else if (!pressed)
                        rb.parts[p].pressTime = 0.0;
                    rb.parts[p].wasPressed = pressed;
                }
            }

            if (m_Type == InputActionType.PassThrough)
            {
                EvaluatePassThrough(time);
                return;
            }

            // Pick highest-magnitude binding (disambiguation).
            // Controls without a scalar magnitude (e.g. QuaternionControl, IntegerControl,
            // DoubleControl, TouchPhaseControl, TouchControl, PoseControl) return -1f from
            // EvaluateMagnitude; treat non-default state on such controls as actuated (rank 1f)
            // and default state as unactuated (rank 0f) so Value actions start/perform/cancel properly.
            // When already active (Started/Performed), prefer the currently active binding on ties
            // so releasing its control delivers the release to the active interaction/state!
            int bestIdx = -1;
            float bestMag = float.NegativeInfinity;
            float bestRank = float.NegativeInfinity;
            if ((m_Phase == InputActionPhase.Started || m_Phase == InputActionPhase.Performed) &&
                m_ActiveBindingIndex >= 0 && m_ActiveBindingIndex < rbs.Length)
            {
                bestIdx = m_ActiveBindingIndex;
                bestMag = ComputeBindingMagnitude(ref rbs[bestIdx]);
                bestRank = bestMag >= 0f ? bestMag : (IsNonMagnitudeBindingActuated(ref rbs[bestIdx]) ? 1f : 0f);
            }
            for (int i = 0; i < rbs.Length; i++)
            {
                if (i == bestIdx) continue;
                float m = ComputeBindingMagnitude(ref rbs[i]);
                float rank = m >= 0f ? m : (IsNonMagnitudeBindingActuated(ref rbs[i]) ? 1f : 0f);
                if (rank > bestRank)
                {
                    bestRank = rank;
                    bestMag = m;
                    bestIdx = i;
                }
            }
            if (bestIdx < 0) return;

            ref var best = ref rbs[bestIdx];
            InputControl bestCtrl = best.isComposite ? GetFirstCompositeControl(ref best) : best.control;

            // Custom interaction pipeline
            if (best.hasCustomInteractions)
            {
                m_ActiveBindingIndex = bestIdx;
                m_ActiveControl = bestCtrl;
                m_LastMagnitude = bestMag;
                UpdatePressedState(bestMag, bestCtrl);

                for (int k = 0; k < best.interactions.Length; k++)
                {
                    var inter = best.interactions[k];
                    if (inter == null) continue;
                    var ctx = new InputInteractionContext
                    {
                        m_Action = this,
                        m_Control = bestCtrl,
                        m_Interaction = inter,
                        m_Phase = m_Phase,
                        m_Time = time,
                        m_StartTime = m_StartTime,
                        m_Magnitude = bestMag,
                        m_TimerHasExpired = false,
                    };
                    inter.Process(ref ctx);
                    ApplyInteractionResult(ref ctx, bestIdx, k, time);
                    if (!m_Enabled || m_Disposed || !ReferenceEquals(m_ResolvedBindings, rbs))
                        break;
                }
                return;
            }

            // Default Button interaction
            if (m_Type == InputActionType.Button)
            {
                bool wasPressedBtn = m_IsPressed;
                m_ActiveBindingIndex = bestIdx;
                m_ActiveControl = bestCtrl;
                m_LastMagnitude = bestMag;
                bool nowPressed = UpdatePressedState(bestMag, bestCtrl);

                if (nowPressed && !wasPressedBtn)
                {
                    m_StartTime = time;
                    if (!initialCheck)
                    {
                        FireTransition(InputActionPhase.Started, time, bestCtrl, null);
                        if (m_Enabled && !m_Disposed)
                            FireTransition(InputActionPhase.Performed, time, bestCtrl, null);
                    }
                    else
                    {
                        m_Phase = InputActionPhase.Performed;
                    }
                }
                else if (!nowPressed && wasPressedBtn)
                {
                    FireTransition(InputActionPhase.Canceled, time, bestCtrl, null);
                    if (m_Enabled && !m_Disposed) m_Phase = InputActionPhase.Waiting;
                }
                return;
            }

            // Default Value interaction
            Vector4 val = ReadBindingAsVec4(ref best);
            bool changed = !m_HasCachedValue || val != m_CachedValue;
            m_CachedValue = val;
            m_HasCachedValue = true;
            m_ActiveBindingIndex = bestIdx;
            m_ActiveControl = bestCtrl;
            m_LastMagnitude = bestMag;

            bool actuated = bestMag >= 0f ? (bestMag > 0.0001f) : IsNonMagnitudeBindingActuated(ref best);
            UpdatePressedState(bestMag >= 0f ? bestMag : (actuated ? 1f : 0f), bestCtrl);

            if (actuated)
            {
                if (m_Phase == InputActionPhase.Waiting)
                {
                    m_StartTime = time;
                    FireTransition(InputActionPhase.Started, time, bestCtrl, null);
                    if (m_Enabled)
                        FireTransition(InputActionPhase.Performed, time, bestCtrl, null);
                }
                else if (changed)
                {
                    FireTransition(InputActionPhase.Performed, time, bestCtrl, null);
                }
            }
            else if (m_Phase == InputActionPhase.Started || m_Phase == InputActionPhase.Performed)
            {
                FireTransition(InputActionPhase.Canceled, time, bestCtrl, null);
                if (m_Enabled) m_Phase = InputActionPhase.Waiting;
            }
        }

        private bool UpdatePressedState(float mag, InputControl ctrl)
        {
            float pressPt = (ctrl is Controls.ButtonControl bc) ? bc.pressPointOrDefault : InputSystem.settings.defaultButtonPressPoint;
            float releasePt = pressPt * InputSystem.settings.buttonReleaseThreshold;
            bool nowPressed = m_IsPressed ? (mag > releasePt) : (mag >= pressPt);
            if (nowPressed && !m_IsPressed)
            {
                m_IsPressed = true;
                m_LastPressedUpdateCount = InputState.s_UpdateCount;
                m_LastPressedDynamicCount = InputState.CurrentDynamicUpdateCount();
            }
            else if (!nowPressed && m_IsPressed)
            {
                m_IsPressed = false;
                m_LastReleasedUpdateCount = InputState.s_UpdateCount;
                m_LastReleasedDynamicCount = InputState.CurrentDynamicUpdateCount();
            }
            return nowPressed;
        }

        private void EvaluatePassThrough(double time)
        {
            var rbs = m_ResolvedBindings;
            for (int i = 0; i < rbs.Length; i++)
            {
                ref var rb = ref rbs[i];
                Vector4 v = ReadBindingAsVec4(ref rb);
                if (v != rb.lastVec4 || (rb.control != null && rb.control.device != null && rb.control.device.wasUpdatedThisFrame))
                {
                    bool changed = v != rb.lastVec4;
                    rb.lastVec4 = v;
                    if (changed)
                    {
                        m_ActiveBindingIndex = i;
                        m_ActiveControl = rb.isComposite ? GetFirstCompositeControl(ref rb) : rb.control;
                        m_CachedValue = v;
                        m_HasCachedValue = true;
                        float mag = ComputeBindingMagnitude(ref rb);
                        m_LastMagnitude = mag;
                        UpdatePressedState(mag, m_ActiveControl);
                        FireTransition(InputActionPhase.Performed, time, m_ActiveControl, null);
                        if (!m_Enabled || m_Disposed || !ReferenceEquals(m_ResolvedBindings, rbs))
                            break;
                        m_Phase = InputActionPhase.Waiting;
                    }
                }
            }
        }

        private void ApplyInteractionResult(ref InputInteractionContext ctx, int bindingIdx, int interactionIdx, double now)
        {
            if (ctx.m_HasNewTimeout)
            {
                m_TimeoutStartTime = now;
                m_TimeoutDuration = ctx.m_TimeoutSeconds;
                m_TimeoutDeadline = now + ctx.m_TimeoutSeconds;
                m_HasActiveTimeout = true;
                m_TimeoutBindingIndex = bindingIdx;
                m_TimeoutInteractionIndex = interactionIdx;
                InputSystem.EnsureInitialized().RegisterTimedAction(this);
            }

            switch (ctx.m_TransitionCommand)
            {
                case 1: // Waiting
                    m_HasActiveTimeout = false;
                    m_Phase = InputActionPhase.Waiting;
                    ctx.m_Interaction?.Reset();
                    break;
                case 2: // Started
                    m_StartTime = now;
                    FireTransition(InputActionPhase.Started, now, ctx.m_Control, ctx.m_Interaction);
                    break;
                case 3: // Performed (and return to Waiting)
                    m_HasActiveTimeout = false;
                    if (m_Phase == InputActionPhase.Waiting)
                    {
                        m_StartTime = now;
                        FireTransition(InputActionPhase.Started, now, ctx.m_Control, ctx.m_Interaction);
                    }
                    if (m_Enabled)
                        FireTransition(InputActionPhase.Performed, now, ctx.m_Control, ctx.m_Interaction);
                    m_LastCompletedUpdateCount = InputState.s_UpdateCount;
                    m_LastCompletedDynamicCount = InputState.CurrentDynamicUpdateCount();
                    if (m_Enabled) m_Phase = InputActionPhase.Waiting;
                    ctx.m_Interaction?.Reset();
                    break;
                case 4: // PerformedAndStayPerformed
                    m_HasActiveTimeout = false;
                    if (m_Phase == InputActionPhase.Waiting)
                    {
                        m_StartTime = now;
                        FireTransition(InputActionPhase.Started, now, ctx.m_Control, ctx.m_Interaction);
                    }
                    if (m_Enabled)
                        FireTransition(InputActionPhase.Performed, now, ctx.m_Control, ctx.m_Interaction);
                    break;
                case 5: // PerformedAndStayStarted
                    if (m_Enabled)
                    {
                        FireTransition(InputActionPhase.Performed, now, ctx.m_Control, ctx.m_Interaction);
                        if (m_Enabled) m_Phase = InputActionPhase.Started;
                    }
                    break;
                case 6: // Canceled
                    m_HasActiveTimeout = false;
                    FireTransition(InputActionPhase.Canceled, now, ctx.m_Control, ctx.m_Interaction);
                    if (m_Enabled) m_Phase = InputActionPhase.Waiting;
                    ctx.m_Interaction?.Reset();
                    break;
            }
        }

        private void FireTransition(InputActionPhase newPhase, double time, InputControl control, IInputInteraction interaction)
        {
            m_Phase = newPhase;
            m_LastTime = time;
            m_ActiveControl = control;
            m_ActiveInteraction = interaction;

            if (newPhase == InputActionPhase.Performed)
            {
                m_LastPerformedUpdateCount = InputState.s_UpdateCount;
                m_LastPerformedDynamicCount = InputState.CurrentDynamicUpdateCount();
            }
            else if (newPhase == InputActionPhase.Canceled)
            {
                m_LastCompletedUpdateCount = InputState.s_UpdateCount;
                m_LastCompletedDynamicCount = InputState.CurrentDynamicUpdateCount();
            }

            if (m_Disposed)
                return;

            var ctx = new CallbackContext
            {
                m_Action = this,
                m_Control = control,
                m_Interaction = interaction,
                m_Phase = newPhase,
                m_Time = time,
                m_StartTime = m_StartTime,
            };

            if (newPhase == InputActionPhase.Started)
                DispatchCallbacks(m_StartedCallbacks, m_StartedCount, ctx);
            else if (newPhase == InputActionPhase.Performed)
                DispatchCallbacks(m_PerformedCallbacks, m_PerformedCount, ctx);
            else if (newPhase == InputActionPhase.Canceled)
                DispatchCallbacks(m_CanceledCallbacks, m_CanceledCount, ctx);

            if (!m_Disposed)
            {
                m_ActionMap?.NotifyActionTriggered(ctx);
                InputSystem.s_Manager?.m_OnAnyActionTriggered?.Invoke(ctx);
            }

            var onActionChange = InputSystem.s_Manager?.m_OnActionChange;
            if (onActionChange != null)
            {
                if (newPhase == InputActionPhase.Started)
                    onActionChange(this, InputActionChange.ActionStarted);
                else if (newPhase == InputActionPhase.Performed)
                    onActionChange(this, InputActionChange.ActionPerformed);
                else if (newPhase == InputActionPhase.Canceled)
                    onActionChange(this, InputActionChange.ActionCanceled);
            }
        }

        private void DispatchCallbacks(Action<CallbackContext>[] arr, int count, CallbackContext ctx)
        {
            if (arr == null || count == 0 || m_Disposed) return;
            m_DispatchDepth++;
            try
            {
                int snapshotCount = count;
                for (int i = 0; i < snapshotCount; i++)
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
                        m_StartedCallbacks = null; m_StartedCount = 0;
                        m_PerformedCallbacks = null; m_PerformedCount = 0;
                        m_CanceledCallbacks = null; m_CanceledCount = 0;
                    }
                    else
                    {
                        CompactCallbacks(m_StartedCallbacks, ref m_StartedCount);
                        CompactCallbacks(m_PerformedCallbacks, ref m_PerformedCount);
                        CompactCallbacks(m_CanceledCallbacks, ref m_CanceledCount);
                    }
                }
            }
        }

        private static InputControl GetFirstCompositeControl(ref ResolvedBinding rb)
        {
            if (rb.parts != null && rb.parts.Length > 0)
                return rb.parts[0].control;
            return null;
        }

        private static bool IsNonMagnitudeBindingActuated(ref ResolvedBinding rb)
        {
            if (rb.isComposite)
                return false;
            var ctrl = rb.control;
            if (ctrl == null || ctrl.currentStatePtr == null || ctrl.defaultStatePtr == null)
                return false;
            return ctrl.CompareValue(ctrl.currentStatePtr, ctrl.defaultStatePtr);
        }

        private float ComputeBindingMagnitude(ref ResolvedBinding rb)
        {
            if (rb.isComposite && rb.composite != null)
            {
                var compCtx = new InputBindingCompositeContext { m_Parts = rb.parts };
                return rb.composite.EvaluateMagnitude(ref compCtx);
            }
            if (rb.control != null)
            {
                if (rb.processors == null || rb.processors.Length == 0)
                    return rb.control.EvaluateMagnitude();
                // Evaluate processed magnitude cleanly without allocation
                if (rb.control is InputControl<float> fc)
                {
                    float v = fc.ReadValue();
                    ApplyProcessors(rb.processors, &v, sizeof(float), rb.control);
                    return Mathf.Abs(v);
                }
                if (rb.control is InputControl<Vector2> v2c)
                {
                    Vector2 v = v2c.ReadValue();
                    ApplyProcessors(rb.processors, &v, sizeof(Vector2), rb.control);
                    return v.magnitude;
                }
                if (rb.control is InputControl<Vector3> v3c)
                {
                    Vector3 v = v3c.ReadValue();
                    ApplyProcessors(rb.processors, &v, sizeof(Vector3), rb.control);
                    return v.magnitude;
                }
                return rb.control.EvaluateMagnitude();
            }
            return 0f;
        }

        private Vector4 ReadBindingAsVec4(ref ResolvedBinding rb)
        {
            if (rb.isComposite && rb.composite != null)
            {
                var compCtx = new InputBindingCompositeContext { m_Parts = rb.parts };
                if (rb.composite is InputBindingComposite<Vector2> c2)
                {
                    var v = c2.ReadValue(ref compCtx);
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(Vector2), null);
                    return new Vector4(v.x, v.y, 0f, 0f);
                }
                if (rb.composite is InputBindingComposite<float> c1)
                {
                    float v = c1.ReadValue(ref compCtx);
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(float), null);
                    return new Vector4(v, 0f, 0f, 0f);
                }
                if (rb.composite is InputBindingComposite<Vector3> c3)
                {
                    var v = c3.ReadValue(ref compCtx);
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(Vector3), null);
                    return new Vector4(v.x, v.y, v.z, 0f);
                }
                var vt = rb.composite.valueType;
                if (vt == typeof(float))
                {
                    float v = 0f;
                    rb.composite.ReadValue(ref compCtx, &v, sizeof(float));
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(float), null);
                    return new Vector4(v, 0f, 0f, 0f);
                }
                if (vt == typeof(Vector2))
                {
                    Vector2 v = default;
                    rb.composite.ReadValue(ref compCtx, &v, sizeof(Vector2));
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(Vector2), null);
                    return new Vector4(v.x, v.y, 0f, 0f);
                }
                if (vt == typeof(Vector3))
                {
                    Vector3 v = default;
                    rb.composite.ReadValue(ref compCtx, &v, sizeof(Vector3));
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(Vector3), null);
                    return new Vector4(v.x, v.y, v.z, 0f);
                }
                if (vt == typeof(Quaternion))
                {
                    Quaternion q = default;
                    rb.composite.ReadValue(ref compCtx, &q, sizeof(Quaternion));
                    if (rb.processors != null) ApplyProcessors(rb.processors, &q, sizeof(Quaternion), null);
                    return new Vector4(q.x, q.y, q.z, q.w);
                }
                if (vt == typeof(int))
                {
                    int v = 0;
                    rb.composite.ReadValue(ref compCtx, &v, sizeof(int));
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(int), null);
                    return new Vector4(v & 0xFFFF, (v >> 16) & 0xFFFF, 0f, 0f);
                }
                if (vt == typeof(double))
                {
                    double v = 0.0;
                    rb.composite.ReadValue(ref compCtx, &v, sizeof(double));
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(double), null);
                    ulong bits = (ulong)BitConverter.DoubleToInt64Bits(v);
                    return new Vector4(bits & 0x3FFFFFul, (bits >> 22) & 0x3FFFFFul, (bits >> 44) & 0xFFFFFul, 0f);
                }
                return default;
            }
            if (rb.control != null)
            {
                if (rb.control is InputControl<float> fc)
                {
                    float v = fc.ReadValue();
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(float), rb.control);
                    return new Vector4(v, 0f, 0f, 0f);
                }
                if (rb.control is InputControl<Vector2> v2c)
                {
                    Vector2 v = v2c.ReadValue();
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(Vector2), rb.control);
                    return new Vector4(v.x, v.y, 0f, 0f);
                }
                if (rb.control is InputControl<Vector3> v3c)
                {
                    Vector3 v = v3c.ReadValue();
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(Vector3), rb.control);
                    return new Vector4(v.x, v.y, v.z, 0f);
                }
                if (rb.control is InputControl<Quaternion> qc)
                {
                    Quaternion q = qc.ReadValue();
                    if (rb.processors != null) ApplyProcessors(rb.processors, &q, sizeof(Quaternion), rb.control);
                    return new Vector4(q.x, q.y, q.z, q.w);
                }
                if (rb.control is InputControl<int> ic)
                {
                    int v = ic.ReadValue();
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(int), rb.control);
                    return new Vector4(v & 0xFFFF, (v >> 16) & 0xFFFF, 0f, 0f);
                }
                if (rb.control is InputControl<double> dc)
                {
                    double v = dc.ReadValue();
                    if (rb.processors != null) ApplyProcessors(rb.processors, &v, sizeof(double), rb.control);
                    ulong bits = (ulong)BitConverter.DoubleToInt64Bits(v);
                    return new Vector4(bits & 0x3FFFFFul, (bits >> 22) & 0x3FFFFFul, (bits >> 44) & 0xFFFFFul, 0f);
                }
                if (rb.control is InputControl<TouchPhase> tpc)
                {
                    TouchPhase tp = tpc.ReadValue();
                    return new Vector4((int)tp, 0f, 0f, 0f);
                }
                if (rb.control is InputControl<TouchState> tc)
                {
                    TouchState ts = tc.ReadValue();
                    return new Vector4(ts.touchId, (int)ts.phaseId | (ts.flags << 8) | (ts.tapCount << 16), ts.position.x, ts.position.y);
                }
                if (rb.control is InputControl<XR.PoseState> pc)
                {
                    XR.PoseState ps = pc.ReadValue();
                    return new Vector4(
                        ps.position.x + ps.rotation.x * 131f,
                        ps.position.y + ps.rotation.y * 131f,
                        ps.position.z + ps.rotation.z * 131f,
                        ps.rotation.w * 131f + (ps.isTracked ? 1f : 0f) + (float)(int)ps.trackingState * 2f);
                }
            }
            return default;
        }

        private static void ApplyProcessors(InputProcessor[] procs, void* buffer, int bufferSize, InputControl control)
        {
            if (procs == null) return;
            for (int i = 0; i < procs.Length; i++)
                procs[i]?.Process(buffer, bufferSize, control);
        }

        public TValue ReadValue<TValue>() where TValue : struct
        {
            TValue result = default;
            int sz = UnsafeUtility.SizeOf<TValue>();
            ReadValueIntoBuffer(UnsafeUtility.AddressOf(ref result), sz, typeof(TValue));
            return result;
        }

        internal void ReadValueIntoBuffer(void* buffer, int bufferSize, Type requestedType = null)
        {
            if (buffer == null || bufferSize <= 0) return;
            var rbs = m_ResolvedBindings;
            if (!m_Enabled || rbs == null || rbs.Length == 0)
            {
                UnsafeUtility.MemClear(buffer, bufferSize);
                return;
            }

            int idx = m_ActiveBindingIndex;
            if ((uint)idx >= (uint)rbs.Length)
            {
                // Pick highest magnitude binding, or index 0
                idx = 0;
                float bestRank = float.NegativeInfinity;
                for (int i = 0; i < rbs.Length; i++)
                {
                    float m = ComputeBindingMagnitude(ref rbs[i]);
                    float rank = m >= 0f ? m : (IsNonMagnitudeBindingActuated(ref rbs[i]) ? 1f : 0f);
                    if (rank > bestRank) { bestRank = rank; idx = i; }
                }
            }

            ref var rb = ref rbs[idx];
            if (rb.isComposite && rb.composite != null)
            {
                if (requestedType != null && rb.composite.valueType != requestedType)
                    throw new InvalidOperationException($"Cannot read value of type '{requestedType.Name}' from composite '{rb.composite.GetType().Name}' with value type '{rb.composite.valueType.Name}'.");
                var compCtx = new InputBindingCompositeContext { m_Parts = rb.parts };
                rb.composite.ReadValue(ref compCtx, buffer, bufferSize);
                if (rb.processors != null)
                    ApplyProcessors(rb.processors, buffer, bufferSize, null);
                return;
            }

            if (rb.control != null && rb.control.currentStatePtr != null)
            {
                if (requestedType != null && rb.control.valueType != requestedType)
                    throw new InvalidOperationException($"Cannot read value of type '{requestedType.Name}' from control '{rb.control.path}' with value type '{rb.control.valueType.Name}'.");
                rb.control.ReadValueFromStateIntoBuffer(rb.control.currentStatePtr, buffer, bufferSize);
                if (rb.processors != null)
                    ApplyProcessors(rb.processors, buffer, bufferSize, rb.control);
                return;
            }

            UnsafeUtility.MemClear(buffer, bufferSize);
        }

        public object ReadValueAsObject()
        {
            if (!m_Enabled) return null;
            var rbs = m_ResolvedBindings;
            if (rbs == null || rbs.Length == 0) return null;
            int idx = (uint)m_ActiveBindingIndex < (uint)rbs.Length ? m_ActiveBindingIndex : 0;
            ref var rb = ref rbs[idx];
            object val = null;
            if (rb.isComposite && rb.composite != null)
            {
                var compCtx = new InputBindingCompositeContext { m_Parts = rb.parts };
                val = rb.composite.ReadValueAsObject(ref compCtx);
            }
            else if (rb.control != null && rb.control.currentStatePtr != null)
            {
                val = rb.control.ReadValueFromStateAsObject(rb.control.currentStatePtr);
            }
            if (val != null && rb.processors != null)
            {
                for (int i = 0; i < rb.processors.Length; i++)
                    if (rb.processors[i] != null) val = rb.processors[i].ProcessAsObject(val, rb.control);
            }
            return val;
        }

        public float GetControlMagnitude() => m_LastMagnitude;
        public bool IsPressed() => m_IsPressed;
        public bool IsInProgress() => inProgress;
        public bool WasPressedThisFrame() => m_LastPressedUpdateCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0;
        public bool WasPressedThisDynamicUpdate() => m_LastPressedDynamicCount == InputState.CurrentDynamicUpdateCount() && m_LastPressedDynamicCount > 0;
        public bool WasReleasedThisFrame() => m_LastReleasedUpdateCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0;
        public bool WasReleasedThisDynamicUpdate() => m_LastReleasedDynamicCount == InputState.CurrentDynamicUpdateCount() && m_LastReleasedDynamicCount > 0;
        public bool WasPerformedThisFrame() => m_LastPerformedUpdateCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0;
        public bool WasPerformedThisDynamicUpdate() => m_LastPerformedDynamicCount == InputState.CurrentDynamicUpdateCount() && m_LastPerformedDynamicCount > 0;
        public bool WasCompletedThisFrame() => m_LastCompletedUpdateCount == InputState.s_UpdateCount && InputState.s_UpdateCount > 0;
        public bool WasCompletedThisDynamicUpdate() => m_LastCompletedDynamicCount == InputState.CurrentDynamicUpdateCount() && m_LastCompletedDynamicCount > 0;

        public float GetTimeoutCompletionPercentage()
        {
            if (!m_HasActiveTimeout || m_TimeoutDuration <= 0f) return 0f;
            return Mathf.Clamp01((float)((InputState.currentTime - m_TimeoutStartTime) / m_TimeoutDuration));
        }

        public override string ToString()
        {
            return m_ActionMap != null ? $"{m_ActionMap.name}/{m_Name}" : (m_Name ?? "<Unnamed>");
        }

        public unsafe partial struct CallbackContext
        {
            internal InputAction m_Action;
            internal InputControl m_Control;
            internal IInputInteraction m_Interaction;
            internal InputActionPhase m_Phase;
            internal double m_Time;
            internal double m_StartTime;

            public InputActionPhase phase => m_Phase;
            public bool started => m_Phase == InputActionPhase.Started;
            public bool performed => m_Phase == InputActionPhase.Performed;
            public bool canceled => m_Phase == InputActionPhase.Canceled;
            public InputControl control => m_Control;
            public InputAction action => m_Action;
            public IInputInteraction interaction => m_Interaction;
            public double time => m_Time;
            public double startTime => m_StartTime;
            public double duration => m_Time - m_StartTime;

            public Type valueType => m_Action?.activeValueType ?? m_Control?.valueType;

            public int valueSizeInBytes
            {
                get
                {
                    if (m_Action != null && m_Action.m_ResolvedBindings != null && (uint)m_Action.m_ActiveBindingIndex < (uint)m_Action.m_ResolvedBindings.Length)
                    {
                        ref var rb = ref m_Action.m_ResolvedBindings[m_Action.m_ActiveBindingIndex];
                        if (rb.isComposite && rb.composite != null) return rb.composite.valueSizeInBytes;
                        if (rb.control != null) return rb.control.valueSizeInBytes;
                    }
                    return m_Control?.valueSizeInBytes ?? 0;
                }
            }

            public TValue ReadValue<TValue>() where TValue : struct
            {
                if (m_Action == null) return default;
                return m_Action.ReadValue<TValue>();
            }

            public void ReadValue(void* buffer, int bufferSize)
            {
                m_Action?.ReadValueIntoBuffer(buffer, bufferSize);
            }

            public object ReadValueAsObject() => m_Action?.ReadValueAsObject();

            public bool ReadValueAsButton()
            {
                if (m_Action == null) return false;
                return m_Action.IsPressed();
            }

            public override string ToString() => $"{{ action={m_Action}, phase={m_Phase}, time={m_Time}, control={m_Control} }}";
        }
    }
}
