// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public static unsafe partial class InputActionRebindingExtensions
    {
        public static void ApplyBindingOverride(this InputAction action, int bindingIndex, string path)
            => ApplyBindingOverride(action, bindingIndex, new InputBinding { overridePath = path });

        public static void ApplyBindingOverride(this InputAction action, int bindingIndex, InputBinding bindingOverride)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            int raw = InputActionSetupExtensions.MapActionBindingIndexToRaw(action, bindingIndex);
            var arr = action.m_ActionMap != null ? action.m_ActionMap.m_Bindings : action.m_SingletonActionBindings;
            if (arr == null || (uint)raw >= (uint)arr.Length)
                throw new ArgumentOutOfRangeException(nameof(bindingIndex));

            if (bindingOverride.overridePath != null) arr[raw].overridePath = bindingOverride.overridePath;
            if (bindingOverride.overrideInteractions != null) arr[raw].overrideInteractions = bindingOverride.overrideInteractions;
            if (bindingOverride.overrideProcessors != null) arr[raw].overrideProcessors = bindingOverride.overrideProcessors;
            if (action.enabled) action.ResolveBindings();
        }

        public static void ApplyBindingOverride(this InputAction action, string newPath, string group = null, string path = null)
            => ApplyBindingOverride(action, new InputBinding { overridePath = newPath, groups = group, path = path });

        public static void ApplyBindingOverride(this InputAction action, InputBinding bindingOverride)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var arr = action.m_ActionMap != null ? action.m_ActionMap.m_Bindings : action.m_SingletonActionBindings;
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (!action.BindingBelongsToThisAction(ref arr[i])) continue;
                if (bindingOverride.Matches(arr[i]))
                {
                    if (bindingOverride.overridePath != null) arr[i].overridePath = bindingOverride.overridePath;
                    if (bindingOverride.overrideInteractions != null) arr[i].overrideInteractions = bindingOverride.overrideInteractions;
                    if (bindingOverride.overrideProcessors != null) arr[i].overrideProcessors = bindingOverride.overrideProcessors;
                }
            }
            if (action.enabled) action.ResolveBindings();
        }

        public static void ApplyBindingOverride(this InputActionMap actionMap, int bindingIndex, InputBinding bindingOverride)
        {
            if (actionMap == null) throw new ArgumentNullException(nameof(actionMap));
            if (actionMap.m_Bindings == null || (uint)bindingIndex >= (uint)actionMap.m_Bindings.Length)
                throw new ArgumentOutOfRangeException(nameof(bindingIndex));
            if (bindingOverride.overridePath != null) actionMap.m_Bindings[bindingIndex].overridePath = bindingOverride.overridePath;
            if (bindingOverride.overrideInteractions != null) actionMap.m_Bindings[bindingIndex].overrideInteractions = bindingOverride.overrideInteractions;
            if (bindingOverride.overrideProcessors != null) actionMap.m_Bindings[bindingIndex].overrideProcessors = bindingOverride.overrideProcessors;
            actionMap.RebindEnabledActions();
        }

        public static int ApplyBindingOverride(this InputActionMap actionMap, InputBinding bindingOverride)
        {
            if (actionMap == null || actionMap.m_Bindings == null) return 0;
            int count = 0;
            for (int i = 0; i < actionMap.m_Bindings.Length; i++)
            {
                if (bindingOverride.Matches(actionMap.m_Bindings[i]))
                {
                    if (bindingOverride.overridePath != null) actionMap.m_Bindings[i].overridePath = bindingOverride.overridePath;
                    if (bindingOverride.overrideInteractions != null) actionMap.m_Bindings[i].overrideInteractions = bindingOverride.overrideInteractions;
                    if (bindingOverride.overrideProcessors != null) actionMap.m_Bindings[i].overrideProcessors = bindingOverride.overrideProcessors;
                    count++;
                }
            }
            if (count > 0) actionMap.RebindEnabledActions();
            return count;
        }

        public static void ApplyBindingOverrides(this InputActionMap actionMap, IEnumerable<InputBinding> overrides)
        {
            if (actionMap == null || overrides == null) return;
            foreach (var ov in overrides) actionMap.ApplyBindingOverride(ov);
        }

        public static int ApplyBindingOverridesOnMatchingControls(this InputAction action, InputControl control) => 0;
        public static int ApplyBindingOverridesOnMatchingControls(this InputActionMap actionMap, InputControl control) => 0;

        public static void RemoveBindingOverride(this InputAction action, int bindingIndex)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            int raw = InputActionSetupExtensions.MapActionBindingIndexToRaw(action, bindingIndex);
            var arr = action.m_ActionMap != null ? action.m_ActionMap.m_Bindings : action.m_SingletonActionBindings;
            if (arr == null || (uint)raw >= (uint)arr.Length) return;
            arr[raw].overridePath = null;
            arr[raw].overrideInteractions = null;
            arr[raw].overrideProcessors = null;
            if (action.enabled) action.ResolveBindings();
        }

        public static void RemoveBindingOverride(this InputAction action, InputBinding bindingMask)
        {
            if (action == null) return;
            var arr = action.m_ActionMap != null ? action.m_ActionMap.m_Bindings : action.m_SingletonActionBindings;
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (action.BindingBelongsToThisAction(ref arr[i]) && bindingMask.Matches(arr[i]))
                {
                    arr[i].overridePath = null;
                    arr[i].overrideInteractions = null;
                    arr[i].overrideProcessors = null;
                }
            }
            if (action.enabled) action.ResolveBindings();
        }

        public static void RemoveBindingOverrides(this InputActionMap actionMap, IEnumerable<InputBinding> overrides)
        {
            if (actionMap == null || overrides == null || actionMap.m_Bindings == null) return;
            foreach (var ov in overrides)
            {
                for (int i = 0; i < actionMap.m_Bindings.Length; i++)
                {
                    if (ov.Matches(actionMap.m_Bindings[i]))
                    {
                        actionMap.m_Bindings[i].overridePath = null;
                        actionMap.m_Bindings[i].overrideInteractions = null;
                        actionMap.m_Bindings[i].overrideProcessors = null;
                    }
                }
            }
            actionMap.RebindEnabledActions();
        }

        public static void RemoveAllBindingOverrides(this InputAction action)
        {
            if (action == null) return;
            var arr = action.m_ActionMap != null ? action.m_ActionMap.m_Bindings : action.m_SingletonActionBindings;
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
            {
                if (action.BindingBelongsToThisAction(ref arr[i]))
                {
                    arr[i].overridePath = null;
                    arr[i].overrideInteractions = null;
                    arr[i].overrideProcessors = null;
                }
            }
            if (action.enabled) action.ResolveBindings();
        }

        public static void RemoveAllBindingOverrides(this IInputActionCollection2 actions)
        {
            if (actions == null) return;
            if (actions is InputActionAsset asset && asset.m_ActionMaps != null)
            {
                for (int i = 0; i < asset.m_ActionMaps.Length; i++)
                    RemoveAllOverridesInMap(asset.m_ActionMaps[i]);
            }
            else if (actions is InputActionMap map)
            {
                RemoveAllOverridesInMap(map);
            }
            else
            {
                foreach (var a in actions)
                    a?.RemoveAllBindingOverrides();
            }
        }

        private static void RemoveAllOverridesInMap(InputActionMap map)
        {
            if (map?.m_Bindings == null) return;
            for (int i = 0; i < map.m_Bindings.Length; i++)
            {
                map.m_Bindings[i].overridePath = null;
                map.m_Bindings[i].overrideInteractions = null;
                map.m_Bindings[i].overrideProcessors = null;
            }
            map.RebindEnabledActions();
        }

        public static string SaveBindingOverridesAsJson(this IInputActionCollection2 actions)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));
            var sb = new StringBuilder(256);
            sb.Append("{\"bindings\":[");
            bool first = true;
            if (actions is InputActionAsset asset && asset.m_ActionMaps != null)
            {
                for (int m = 0; m < asset.m_ActionMaps.Length; m++)
                    AppendMapOverrides(sb, asset.m_ActionMaps[m], ref first);
            }
            else if (actions is InputActionMap map)
            {
                AppendMapOverrides(sb, map, ref first);
            }
            else
            {
                foreach (var b in actions.bindings)
                {
                    if (!b.hasOverrides) continue;
                    AppendBindingOverride(sb, b.action, b, ref first);
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public static string SaveBindingOverridesAsJson(this InputAction action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var sb = new StringBuilder(128);
            sb.Append("{\"bindings\":[");
            bool first = true;
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
            {
                if (bs[i].hasOverrides)
                    AppendBindingOverride(sb, action.m_ActionMap != null ? $"{action.m_ActionMap.name}/{action.name}" : action.name, bs[i], ref first);
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static void AppendMapOverrides(StringBuilder sb, InputActionMap map, ref bool first)
        {
            if (map?.m_Bindings == null) return;
            for (int i = 0; i < map.m_Bindings.Length; i++)
            {
                var b = map.m_Bindings[i];
                if (!b.hasOverrides) continue;
                string actKey = string.IsNullOrEmpty(map.name) ? b.action : $"{map.name}/{b.action}";
                AppendBindingOverride(sb, actKey, b, ref first);
            }
        }

        private static void AppendBindingOverride(StringBuilder sb, string actionKey, InputBinding b, ref bool first)
        {
            if (!first) sb.Append(',');
            first = false;
            sb.Append("{\"action\":");
            InputSystemJson.AppendEscapedString(sb, actionKey ?? "");
            sb.Append(",\"id\":");
            InputSystemJson.AppendEscapedString(sb, b.m_Id ?? "");
            if (b.overridePath != null)
            {
                sb.Append(",\"path\":");
                InputSystemJson.AppendEscapedString(sb, b.overridePath);
            }
            if (b.overrideInteractions != null)
            {
                sb.Append(",\"interactions\":");
                InputSystemJson.AppendEscapedString(sb, b.overrideInteractions);
            }
            if (b.overrideProcessors != null)
            {
                sb.Append(",\"processors\":");
                InputSystemJson.AppendEscapedString(sb, b.overrideProcessors);
            }
            sb.Append('}');
        }

        public static void LoadBindingOverridesFromJson(this IInputActionCollection2 actions, string json, bool removeExisting = true)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));
            if (removeExisting) actions.RemoveAllBindingOverrides();
            if (string.IsNullOrWhiteSpace(json)) return;

            var root = InputSystemJson.ParseObject(json);
            var arr = InputSystemJson.GetArray(root, "bindings");
            if (arr == null) return;

            for (int i = 0; i < arr.Count; i++)
            {
                if (!(arr[i] is Dictionary<string, object> bo)) continue;
                string actKey = InputSystemJson.GetString(bo, "action", "");
                string bid = InputSystemJson.GetString(bo, "id", "");
                bool hasPath = bo.TryGetValue("path", out var pathObj) && pathObj is string;
                string path = hasPath ? (string)pathObj : null;
                bool hasInter = bo.TryGetValue("interactions", out var interObj) && interObj is string;
                string inter = hasInter ? (string)interObj : null;
                bool hasProcs = bo.TryGetValue("processors", out var procsObj) && procsObj is string;
                string procs = hasProcs ? (string)procsObj : null;

                var act = !string.IsNullOrEmpty(actKey) ? actions.FindAction(actKey, false) : null;
                if (act == null && !string.IsNullOrEmpty(bid))
                    actions.FindBinding(new InputBinding { m_Id = bid }, out act);
                if (act == null) continue;

                var bindArr = act.m_ActionMap != null ? act.m_ActionMap.m_Bindings : act.m_SingletonActionBindings;
                if (bindArr == null) continue;
                for (int j = 0; j < bindArr.Length; j++)
                {
                    if (!act.BindingBelongsToThisAction(ref bindArr[j])) continue;
                    if (!string.IsNullOrEmpty(bid) && !string.Equals(bindArr[j].m_Id, bid, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (hasPath) bindArr[j].overridePath = path;
                    if (hasInter) bindArr[j].overrideInteractions = inter;
                    if (hasProcs) bindArr[j].overrideProcessors = procs;
                    break;
                }
                if (act.enabled) act.ResolveBindings();
            }
        }

        public static void LoadBindingOverridesFromJson(this InputAction action, string json, bool removeExisting = true)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (removeExisting) action.RemoveAllBindingOverrides();
            if (string.IsNullOrWhiteSpace(json)) return;

            var root = InputSystemJson.ParseObject(json);
            var arr = InputSystemJson.GetArray(root, "bindings");
            if (arr == null) return;

            var bindArr = action.m_ActionMap != null ? action.m_ActionMap.m_Bindings : action.m_SingletonActionBindings;
            if (bindArr == null) return;
            for (int i = 0; i < arr.Count; i++)
            {
                if (!(arr[i] is Dictionary<string, object> bo)) continue;
                string bid = InputSystemJson.GetString(bo, "id", "");
                bool hasPath = bo.TryGetValue("path", out var pathObj) && pathObj is string;
                string path = hasPath ? (string)pathObj : null;
                bool hasInter = bo.TryGetValue("interactions", out var interObj) && interObj is string;
                string inter = hasInter ? (string)interObj : null;
                bool hasProcs = bo.TryGetValue("processors", out var procsObj) && procsObj is string;
                string procs = hasProcs ? (string)procsObj : null;
                for (int j = 0; j < bindArr.Length; j++)
                {
                    if (!action.BindingBelongsToThisAction(ref bindArr[j])) continue;
                    if (!string.IsNullOrEmpty(bid) && !string.Equals(bindArr[j].m_Id, bid, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (hasPath) bindArr[j].overridePath = path;
                    if (hasInter) bindArr[j].overrideInteractions = inter;
                    if (hasProcs) bindArr[j].overrideProcessors = procs;
                    break;
                }
            }
            if (action.enabled) action.ResolveBindings();
        }

        public static int GetBindingIndex(this InputAction action, InputBinding bindingMask)
        {
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
                if (bindingMask.Matches(bs[i])) return i;
            return -1;
        }

        public static int GetBindingIndex(this InputActionMap actionMap, InputBinding bindingMask)
        {
            var bs = actionMap.bindings;
            for (int i = 0; i < bs.Count; i++)
                if (bindingMask.Matches(bs[i])) return i;
            return -1;
        }

        public static int GetBindingIndex(this InputAction action, string group = null, string path = null)
            => GetBindingIndex(action, new InputBinding { groups = group, path = path });

        public static InputBinding? GetBindingForControl(this InputAction action, InputControl control)
        {
            int idx = GetBindingIndexForControl(action, control);
            return idx >= 0 ? action.bindings[idx] : (InputBinding?)null;
        }

        public static int GetBindingIndexForControl(this InputAction action, InputControl control)
        {
            if (action == null || control == null) return -1;
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
                if (!string.IsNullOrEmpty(bs[i].effectivePath) && InputControlPath.Matches(bs[i].effectivePath, control))
                    return i;
            return -1;
        }

        public static string GetBindingDisplayString(this InputAction action, InputBinding.DisplayStringOptions options = default, string group = null)
        {
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
            {
                if (string.IsNullOrEmpty(group) || InputBinding.GroupsOverlap(group, bs[i].groups ?? ""))
                    return bs[i].ToDisplayString(options);
            }
            return string.Empty;
        }

        public static string GetBindingDisplayString(this InputAction action, InputBinding bindingMask, InputBinding.DisplayStringOptions options = default)
        {
            int idx = action.GetBindingIndex(bindingMask);
            return idx >= 0 ? action.bindings[idx].ToDisplayString(options) : string.Empty;
        }

        public static string GetBindingDisplayString(this InputAction action, int bindingIndex, InputBinding.DisplayStringOptions options = default)
            => GetBindingDisplayString(action, bindingIndex, out _, out _, options);

        public static string GetBindingDisplayString(this InputAction action, int bindingIndex, out string deviceLayoutName, out string controlPath, InputBinding.DisplayStringOptions options = default)
        {
            deviceLayoutName = null;
            controlPath = null;
            if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count) return string.Empty;
            return action.bindings[bindingIndex].ToDisplayString(out deviceLayoutName, out controlPath, options);
        }

        public static PrimitiveValue? GetParameterValue(this InputAction action, string name, InputBinding bindingMask = default) => null;
        public static PrimitiveValue? GetParameterValue(this InputAction action, string name, int bindingIndex) => null;
        public static TValue? GetParameterValue<TObject, TValue>(this InputAction action, Expression<Func<TObject, TValue>> expr, InputBinding bindingMask = default) where TValue : struct => null;
        public static void ApplyParameterOverride<TObject, TValue>(this InputActionAsset asset, Expression<Func<TObject, TValue>> expr, TValue value, InputBinding bindingMask = default) where TValue : struct { }
        public static void ApplyParameterOverride<TObject, TValue>(this InputActionMap actionMap, Expression<Func<TObject, TValue>> expr, TValue value, InputBinding bindingMask = default) where TValue : struct { }
        public static void ApplyParameterOverride<TObject, TValue>(this InputAction action, Expression<Func<TObject, TValue>> expr, TValue value, InputBinding bindingMask = default) where TValue : struct { }
        public static void ApplyParameterOverride(this InputActionAsset asset, string name, PrimitiveValue value, InputBinding bindingMask = default) { }
        public static void ApplyParameterOverride(this InputActionMap actionMap, string name, PrimitiveValue value, InputBinding bindingMask = default) { }
        public static void ApplyParameterOverride(this InputAction action, string name, PrimitiveValue value, InputBinding bindingMask = default) { }
        public static void ApplyParameterOverride(this InputAction action, string name, PrimitiveValue value, int bindingIndex) { }

        public static RebindingOperation PerformInteractiveRebinding(this InputAction action, int bindingIndex = -1)
        {
            var op = new RebindingOperation().WithAction(action);
            if (bindingIndex >= 0) op.WithTargetBinding(bindingIndex);
            return op;
        }

        public sealed unsafe partial class RebindingOperation : IDisposable
        {
            public const float kDefaultMagnitudeThreshold = 0.2f;

            private InputAction m_Action;
            private InputBinding? m_BindingMask;
            private InputControlList<InputControl> m_Candidates;
            private float[] m_Scores = Array.Empty<float>();
            private float[] m_Magnitudes = Array.Empty<float>();
            private int m_ScoreCount;
            private Action<RebindingOperation> m_OnComplete;
            private Action<RebindingOperation> m_OnCancel;
            private Action<RebindingOperation> m_OnPotentialMatch;
            private Action<RebindingOperation, string> m_OnApplyBinding;
            private Func<InputControl, InputEventPtr, float> m_OnComputeScore;
            private Func<InputControl, string> m_OnGeneratePath;
            private int m_TargetBindingIndex = -1;

            private bool m_SuppressMatchingEvents = true;
            private bool m_SuppressActionNotifications;
            private string m_CancelPath;
            private InputControl m_CancelControl;
            private float m_MagnitudeThreshold = kDefaultMagnitudeThreshold;
            private bool m_IgnoreNoisyControls = true;
            private bool m_GeneralizePath = true;
            private bool m_AddNewBinding;
            private string m_AddNewBindingGroup;
            private float m_MatchWaitSeconds;
            private double m_LastMatchTime;
            private List<string> m_MustMatchPaths;
            private List<string> m_ExcludePaths;
            private bool m_Hooked;
            private readonly Action<InputEventPtr, InputDevice> m_OnEventDelegate;
            private readonly Action m_OnAfterUpdateDelegate;
            private byte* m_EventScratch;
            private int m_EventScratchCapacity;
            private bool m_EventScratchInUse;

            ~RebindingOperation()
            {
                FreeEventScratch();
            }

            private byte* EnsureEventScratch(int requiredBytes)
            {
                if (requiredBytes <= 0) return null;
                if (m_EventScratch == null || m_EventScratchCapacity < requiredBytes)
                {
                    FreeEventScratch();
                    int newCap = Math.Max(requiredBytes, Math.Max(256, m_EventScratchCapacity * 2));
                    m_EventScratch = (byte*)System.Runtime.InteropServices.Marshal.AllocHGlobal(newCap);
                    m_EventScratchCapacity = newCap;
                }
                return m_EventScratch;
            }

            private void FreeEventScratch()
            {
                if (m_EventScratch != null)
                {
                    System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)m_EventScratch);
                    m_EventScratch = null;
                    m_EventScratchCapacity = 0;
                }
            }

            public InputAction action => m_Action;
            public InputBinding? bindingMask => m_BindingMask;
            public InputControlList<InputControl> candidates => m_Candidates;
            public ReadOnlyArray<float> scores => new ReadOnlyArray<float>(m_Scores, 0, m_ScoreCount);
            public ReadOnlyArray<float> magnitudes => new ReadOnlyArray<float>(m_Magnitudes, 0, m_ScoreCount);
            public InputControl selectedControl => m_Candidates.Count > 0 ? m_Candidates[0] : null;
            public bool started { get; private set; }
            public bool completed { get; private set; }
            public bool canceled { get; private set; }
            public double startTime { get; private set; }
            public float timeout { get; private set; }
            public string expectedControlType { get; private set; }

            public RebindingOperation()
            {
                m_OnEventDelegate = OnEvent;
                m_OnAfterUpdateDelegate = OnAfterUpdate;
            }

            public RebindingOperation WithAction(InputAction action) { m_Action = action; return this; }
            public RebindingOperation WithMatchingEventsBeingSuppressed(bool value = true) { m_SuppressMatchingEvents = value; return this; }
            public RebindingOperation WithActionEventNotificationsBeingSuppressed(bool value = true) { m_SuppressActionNotifications = value; return this; }
            public RebindingOperation WithCancelingThrough(string binding) { m_CancelPath = binding; return this; }
            public RebindingOperation WithCancelingThrough(InputControl control) { m_CancelControl = control; return this; }
            public RebindingOperation WithExpectedControlType(string layoutName) { expectedControlType = layoutName; return this; }
            public RebindingOperation WithExpectedControlType(Type type)
            {
                if (type == null) { expectedControlType = null; return this; }
                string n = type.Name;
                if (n.EndsWith("Control", StringComparison.Ordinal) && n.Length > 7)
                    n = n.Substring(0, n.Length - 7);
                expectedControlType = n;
                return this;
            }
            public RebindingOperation WithExpectedControlType<TControl>() where TControl : InputControl => WithExpectedControlType(typeof(TControl));
            public RebindingOperation WithTargetBinding(int bindingIndex) { m_TargetBindingIndex = bindingIndex; return this; }
            public RebindingOperation WithBindingMask(InputBinding? bindingMask) { m_BindingMask = bindingMask; return this; }
            public RebindingOperation WithBindingGroup(string group) { m_BindingMask = InputBinding.MaskByGroup(group); return this; }
            public RebindingOperation WithoutGeneralizingPathOfSelectedControl() { m_GeneralizePath = false; return this; }
            public RebindingOperation WithRebindAddingNewBinding(string group = null) { m_AddNewBinding = true; m_AddNewBindingGroup = group; return this; }
            public RebindingOperation WithMagnitudeHavingToBeGreaterThan(float magnitude) { m_MagnitudeThreshold = magnitude; return this; }
            public RebindingOperation WithoutIgnoringNoisyControls() { m_IgnoreNoisyControls = false; return this; }

            public RebindingOperation WithControlsHavingToMatchPath(string path)
            {
                if (!string.IsNullOrEmpty(path))
                {
                    if (m_MustMatchPaths == null) m_MustMatchPaths = new List<string>();
                    m_MustMatchPaths.Add(path);
                }
                return this;
            }

            public RebindingOperation WithControlsExcluding(string path)
            {
                if (!string.IsNullOrEmpty(path))
                {
                    if (m_ExcludePaths == null) m_ExcludePaths = new List<string>();
                    m_ExcludePaths.Add(path);
                }
                return this;
            }

            public RebindingOperation WithTimeout(float timeInSeconds) { timeout = timeInSeconds; return this; }
            public RebindingOperation OnComplete(Action<RebindingOperation> callback) { m_OnComplete = callback; return this; }
            public RebindingOperation OnCancel(Action<RebindingOperation> callback) { m_OnCancel = callback; return this; }
            public RebindingOperation OnPotentialMatch(Action<RebindingOperation> callback) { m_OnPotentialMatch = callback; return this; }
            public RebindingOperation OnGeneratePath(Func<InputControl, string> callback) { m_OnGeneratePath = callback; return this; }
            public RebindingOperation OnComputeScore(Func<InputControl, InputEventPtr, float> callback) { m_OnComputeScore = callback; return this; }
            public RebindingOperation OnApplyBinding(Action<RebindingOperation, string> callback) { m_OnApplyBinding = callback; return this; }
            public RebindingOperation OnMatchWaitForAnother(float seconds) { m_MatchWaitSeconds = seconds; return this; }

            public RebindingOperation Start()
            {
                if (started) return this;
                started = true;
                completed = false;
                canceled = false;
                startTime = InputState.currentTime;
                m_LastMatchTime = 0.0;
                m_Candidates.Clear();
                m_ScoreCount = 0;
                HookEvents();
                return this;
            }

            public void Cancel()
            {
                if (!started) return;
                UnhookEvents();
                started = false;
                canceled = true;
                m_OnCancel?.Invoke(this);
            }

            public void Complete()
            {
                if (!started) return;
                UnhookEvents();
                started = false;
                completed = true;
                if (selectedControl != null && m_Action != null)
                {
                    string path = m_OnGeneratePath != null
                        ? m_OnGeneratePath(selectedControl)
                        : GenerateControlPath(selectedControl);

                    if (m_OnApplyBinding != null)
                    {
                        m_OnApplyBinding(this, path);
                    }
                    else if (m_AddNewBinding)
                    {
                        m_Action.AddBinding(path, groups: m_AddNewBindingGroup);
                    }
                    else if (m_TargetBindingIndex >= 0)
                    {
                        m_Action.ApplyBindingOverride(m_TargetBindingIndex, path);
                    }
                    else if (m_BindingMask.HasValue)
                    {
                        var ov = m_BindingMask.Value;
                        ov.overridePath = path;
                        m_Action.ApplyBindingOverride(ov);
                    }
                    else if (m_Action.bindings.Count > 0)
                    {
                        m_Action.ApplyBindingOverride(0, path);
                    }
                }
                m_OnComplete?.Invoke(this);
            }

            private string GenerateControlPath(InputControl control)
            {
                if (!m_GeneralizePath || control.device == null)
                    return control.path;
                string devPrefix = "/" + control.device.name + "/";
                string rel = control.path.StartsWith(devPrefix, StringComparison.OrdinalIgnoreCase)
                    ? control.path.Substring(devPrefix.Length)
                    : control.name;
                return "<" + control.device.layout + ">/" + rel;
            }

            private void HookEvents()
            {
                if (m_Hooked) return;
                m_Hooked = true;
                InputSystem.onEvent += m_OnEventDelegate;
                InputSystem.onAfterUpdate += m_OnAfterUpdateDelegate;
            }

            private void UnhookEvents()
            {
                if (!m_Hooked) return;
                m_Hooked = false;
                InputSystem.onEvent -= m_OnEventDelegate;
                InputSystem.onAfterUpdate -= m_OnAfterUpdateDelegate;
            }

            private void OnEvent(InputEventPtr evPtr, InputDevice dev)
            {
                if (!started || dev == null || !evPtr.valid) return;
                if (evPtr.type != StateEvent.Type && evPtr.type != DeltaStateEvent.Type) return;

                void* statePtr = null;
                uint stateSize = 0;
                if (evPtr.type == StateEvent.Type)
                {
                    var se = (StateEvent*)evPtr.data;
                    statePtr = se->state;
                    stateSize = se->stateSizeInBytes;
                }
                else
                {
                    var de = (DeltaStateEvent*)evPtr.data;
                    if (dev.m_CurrentStatePtr == null || dev.m_StateSizeInBytes <= 0)
                        return;
                    int sz = dev.m_StateSizeInBytes;
                    if (sz <= 1024)
                    {
                        byte* tmp = stackalloc byte[sz];
                        Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(tmp, dev.m_CurrentStatePtr, sz);
                        InputManager.ApplyDeltaStateEvent(tmp, sz, de, null, sameUpdate: false);
                        EvaluateEventControls(evPtr, dev, tmp, (uint)sz);
                        return;
                    }
                    byte* heapTmp = null;
                    bool usedShared = false;
                    bool usedTemp = false;
                    if (!m_EventScratchInUse)
                    {
                        heapTmp = EnsureEventScratch(sz);
                        m_EventScratchInUse = true;
                        usedShared = true;
                    }
                    else
                    {
                        heapTmp = (byte*)System.Runtime.InteropServices.Marshal.AllocHGlobal(sz);
                        usedTemp = true;
                    }
                    try
                    {
                        if (heapTmp == null) return;
                        Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(heapTmp, dev.m_CurrentStatePtr, sz);
                        InputManager.ApplyDeltaStateEvent(heapTmp, sz, de, null, sameUpdate: false);
                        EvaluateEventControls(evPtr, dev, heapTmp, (uint)sz);
                    }
                    finally
                    {
                        if (usedShared) m_EventScratchInUse = false;
                        if (usedTemp && heapTmp != null) System.Runtime.InteropServices.Marshal.FreeHGlobal((IntPtr)heapTmp);
                    }
                    return;
                }

                EvaluateEventControls(evPtr, dev, statePtr, stateSize);
            }

            private void EvaluateEventControls(InputEventPtr evPtr, InputDevice dev, void* statePtr, uint stateSize)
            {
                if (statePtr == null || stateSize == 0) return;

                var controls = dev.allControls;
                bool matchedAny = false;

                for (int i = 0; i < controls.Count; i++)
                {
                    var ctrl = controls[i];
                    if (ctrl == null || ctrl.synthetic || ctrl.m_StateBlock.sizeInBits == 0) continue;
                    uint ctrlEnd = ctrl.m_StateBlock.effectiveByteOffset + ((ctrl.m_StateBlock.effectiveBitOffset + ctrl.m_StateBlock.sizeInBits + 7u) >> 3);
                    if (ctrlEnd > stateSize) continue;

                    float mag = ctrl.EvaluateMagnitude(statePtr);
                    if (mag <= m_MagnitudeThreshold) continue;

                    float prevMag = dev.m_CurrentStatePtr != null ? ctrl.EvaluateMagnitude(dev.m_CurrentStatePtr) : 0f;
                    if (prevMag > m_MagnitudeThreshold && Math.Abs(mag - prevMag) < 0.01f) continue;

                    // Check cancel path / control first
                    if ((m_CancelControl != null && ReferenceEquals(ctrl, m_CancelControl)) ||
                        (!string.IsNullOrEmpty(m_CancelPath) && InputControlPath.Matches(m_CancelPath, ctrl)))
                    {
                        if (m_SuppressMatchingEvents) evPtr.handled = true;
                        Cancel();
                        return;
                    }

                    if (m_IgnoreNoisyControls && ctrl.noisy) continue;
                    if (!MatchesFilters(ctrl)) continue;

                    float score = m_OnComputeScore != null ? m_OnComputeScore(ctrl, evPtr) : mag;
                    AddCandidate(ctrl, score, mag);
                    matchedAny = true;
                }

                if (matchedAny)
                {
                    m_LastMatchTime = InputState.currentTime;
                    if (m_SuppressMatchingEvents) evPtr.handled = true;
                    m_OnPotentialMatch?.Invoke(this);
                    if (started && m_MatchWaitSeconds <= 0f)
                        Complete();
                }
            }

            private bool MatchesFilters(InputControl ctrl)
            {
                if (!string.IsNullOrEmpty(expectedControlType))
                {
                    if (!string.Equals(ctrl.layout, expectedControlType, StringComparison.OrdinalIgnoreCase) &&
                        !InputSystem.IsFirstLayoutBasedOnSecond(ctrl.layout, expectedControlType))
                        return false;
                }
                if (m_ExcludePaths != null)
                {
                    for (int i = 0; i < m_ExcludePaths.Count; i++)
                        if (InputControlPath.Matches(m_ExcludePaths[i], ctrl))
                            return false;
                }
                if (m_MustMatchPaths != null && m_MustMatchPaths.Count > 0)
                {
                    bool any = false;
                    for (int i = 0; i < m_MustMatchPaths.Count; i++)
                    {
                        if (InputControlPath.Matches(m_MustMatchPaths[i], ctrl))
                        {
                            any = true;
                            break;
                        }
                    }
                    if (!any) return false;
                }
                return true;
            }

            private void OnAfterUpdate()
            {
                if (!started) return;
                double now = InputState.currentTime;
                if (timeout > 0f && (now - startTime) >= timeout)
                {
                    Cancel();
                    return;
                }
                if (m_MatchWaitSeconds > 0f && m_Candidates.Count > 0 && (now - m_LastMatchTime) >= m_MatchWaitSeconds)
                {
                    Complete();
                }
            }

            public void AddCandidate(InputControl control, float score, float magnitude = -1.0f)
            {
                if (control == null) return;
                int existing = m_Candidates.IndexOf(control);
                if (existing >= 0)
                {
                    if (existing < m_ScoreCount && score > m_Scores[existing])
                    {
                        m_Scores[existing] = score;
                        m_Magnitudes[existing] = magnitude;
                        // Bubble up to keep candidates sorted by descending score so selectedControl (index 0) updates!
                        while (existing > 0 && m_Scores[existing] > m_Scores[existing - 1])
                        {
                            float tmpScore = m_Scores[existing - 1];
                            float tmpMag = m_Magnitudes[existing - 1];
                            var tmpCtrl = m_Candidates[existing - 1];
                            m_Scores[existing - 1] = m_Scores[existing];
                            m_Magnitudes[existing - 1] = m_Magnitudes[existing];
                            m_Candidates[existing - 1] = m_Candidates[existing];
                            m_Scores[existing] = tmpScore;
                            m_Magnitudes[existing] = tmpMag;
                            m_Candidates[existing] = tmpCtrl;
                            existing--;
                        }
                    }
                    return;
                }

                // Insert sorted by descending score
                int insertIdx = m_ScoreCount;
                for (int i = 0; i < m_ScoreCount; i++)
                {
                    if (score > m_Scores[i])
                    {
                        insertIdx = i;
                        break;
                    }
                }

                if (m_ScoreCount >= m_Scores.Length)
                {
                    int newLen = Math.Max(4, m_Scores.Length * 2);
                    Array.Resize(ref m_Scores, newLen);
                    Array.Resize(ref m_Magnitudes, newLen);
                }

                m_Candidates.Add(control);
                for (int i = m_ScoreCount; i > insertIdx; i--)
                {
                    m_Scores[i] = m_Scores[i - 1];
                    m_Magnitudes[i] = m_Magnitudes[i - 1];
                    m_Candidates[i] = m_Candidates[i - 1];
                }
                m_Scores[insertIdx] = score;
                m_Magnitudes[insertIdx] = magnitude;
                m_Candidates[insertIdx] = control;
                m_ScoreCount++;
            }

            public void RemoveCandidate(InputControl control)
            {
                if (control == null) return;
                int idx = m_Candidates.IndexOf(control);
                if (idx < 0) return;
                m_Candidates.RemoveAt(idx);
                if (idx < m_ScoreCount)
                {
                    for (int i = idx; i < m_ScoreCount - 1; i++)
                    {
                        m_Scores[i] = m_Scores[i + 1];
                        m_Magnitudes[i] = m_Magnitudes[i + 1];
                    }
                    m_ScoreCount--;
                }
            }

            public RebindingOperation Reset()
            {
                UnhookEvents();
                started = false;
                completed = false;
                canceled = false;
                m_Candidates.Clear();
                m_ScoreCount = 0;
                return this;
            }

            public void Dispose()
            {
                UnhookEvents();
                started = false;
                m_Candidates.Dispose();
                m_ScoreCount = 0;
                FreeEventScratch();
            }
        }
    }
}
