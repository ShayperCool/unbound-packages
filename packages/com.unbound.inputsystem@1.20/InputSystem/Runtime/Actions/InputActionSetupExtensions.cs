// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;

namespace UnityEngine.InputSystem
{
    public static unsafe partial class InputActionSetupExtensions
    {
        public static InputActionMap AddActionMap(this InputActionAsset asset, string name)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            var map = new InputActionMap(name);
            asset.AddActionMap(map);
            return map;
        }

        public static void AddActionMap(this InputActionAsset asset, InputActionMap map)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            if (map == null) throw new ArgumentNullException(nameof(map));
            map.m_Asset = asset;
            var old = asset.m_ActionMaps;
            var next = new InputActionMap[(old?.Length ?? 0) + 1];
            if (old != null) Array.Copy(old, next, old.Length);
            next[next.Length - 1] = map;
            asset.m_ActionMaps = next;
        }

        public static void RemoveActionMap(this InputActionAsset asset, InputActionMap map)
        {
            if (asset == null || map == null || asset.m_ActionMaps == null) return;
            var list = new List<InputActionMap>(asset.m_ActionMaps);
            if (list.Remove(map))
            {
                map.m_Asset = null;
                asset.m_ActionMaps = list.ToArray();
            }
        }

        public static void RemoveActionMap(this InputActionAsset asset, string nameOrId)
        {
            var m = asset?.FindActionMap(nameOrId, false);
            if (m != null) asset.RemoveActionMap(m);
        }

        public static InputAction AddAction(this InputActionMap map, string name, InputActionType type = InputActionType.Value, string binding = null, string interactions = null, string processors = null, string groups = null, string expectedControlLayout = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            var action = new InputAction
            {
                m_Name = name,
                m_Type = type,
                m_Interactions = interactions,
                m_Processors = processors,
                m_ExpectedControlType = expectedControlLayout,
                m_Id = Guid.NewGuid().ToString(),
                m_ActionMap = map,
            };
            var old = map.m_Actions;
            var next = new InputAction[(old?.Length ?? 0) + 1];
            if (old != null) Array.Copy(old, next, old.Length);
            next[next.Length - 1] = action;
            map.m_Actions = next;

            if (!string.IsNullOrEmpty(binding))
                action.AddBinding(binding, interactions: null, processors: null, groups: groups);

            return action;
        }

        public static void RemoveAction(this InputAction action)
        {
            if (action == null || action.m_ActionMap == null) return;
            var map = action.m_ActionMap;
            action.Disable();
            var list = new List<InputAction>(map.m_Actions ?? Array.Empty<InputAction>());
            if (list.Remove(action))
            {
                map.m_Actions = list.ToArray();
                action.m_ActionMap = null;
            }
        }

        public static void RemoveAction(this InputActionAsset asset, string nameOrId)
        {
            var act = asset?.FindAction(nameOrId, false);
            act?.RemoveAction();
        }

        public static void Rename(this InputAction action, string newName)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (string.IsNullOrEmpty(newName)) throw new ArgumentNullException(nameof(newName));
            string oldName = action.m_Name;
            action.m_Name = newName;
            if (action.m_ActionMap?.m_Bindings != null)
            {
                for (int i = 0; i < action.m_ActionMap.m_Bindings.Length; i++)
                {
                    if (string.Equals(action.m_ActionMap.m_Bindings[i].m_Action, oldName, StringComparison.OrdinalIgnoreCase))
                        action.m_ActionMap.m_Bindings[i].m_Action = newName;
                }
            }
        }

        private static int AppendBinding(InputAction action, InputActionMap map, InputBinding binding)
        {
            binding.GenerateId();
            if (map != null)
            {
                if (string.IsNullOrEmpty(binding.m_Action) && action != null)
                    binding.m_Action = action.m_Name;
                var old = map.m_Bindings;
                var next = new InputBinding[(old?.Length ?? 0) + 1];
                if (old != null) Array.Copy(old, next, old.Length);
                next[next.Length - 1] = binding;
                map.m_Bindings = next;
                if (action != null && action.enabled) action.ResolveBindings();
                return next.Length - 1;
            }
            else if (action != null)
            {
                if (string.IsNullOrEmpty(binding.m_Action))
                    binding.m_Action = action.m_Name;
                var old = action.m_SingletonActionBindings;
                var next = new InputBinding[(old?.Length ?? 0) + 1];
                if (old != null) Array.Copy(old, next, old.Length);
                next[next.Length - 1] = binding;
                action.m_SingletonActionBindings = next;
                if (action.enabled) action.ResolveBindings();
                return next.Length - 1;
            }
            return -1;
        }

        public static BindingSyntax AddBinding(this InputAction action, string path, string interactions = null, string processors = null, string groups = null)
            => action.AddBinding(new InputBinding(path, action.m_Name, groups, processors, interactions));

        public static BindingSyntax AddBinding(this InputAction action, InputControl control)
            => action.AddBinding(control?.path);

        public static BindingSyntax AddBinding(this InputAction action, InputBinding binding = default)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            int idx = AppendBinding(action, action.m_ActionMap, binding);
            return new BindingSyntax(action.m_ActionMap, idx, action);
        }

        public static BindingSyntax AddBinding(this InputActionMap actionMap, string path, string interactions = null, string groups = null, string action = null, string processors = null)
            => actionMap.AddBinding(new InputBinding(path, action, groups, processors, interactions));

        public static BindingSyntax AddBinding(this InputActionMap actionMap, string path, InputAction action, string interactions = null, string groups = null)
            => actionMap.AddBinding(new InputBinding(path, action?.m_Name, groups, null, interactions));

        public static BindingSyntax AddBinding(this InputActionMap actionMap, string path, Guid action, string interactions = null, string groups = null)
            => actionMap.AddBinding(new InputBinding(path, action.ToString(), groups, null, interactions));

        public static BindingSyntax AddBinding(this InputActionMap actionMap, InputBinding binding)
        {
            if (actionMap == null) throw new ArgumentNullException(nameof(actionMap));
            int idx = AppendBinding(null, actionMap, binding);
            return new BindingSyntax(actionMap, idx, null);
        }

        public static CompositeSyntax AddCompositeBinding(this InputAction action, string composite, string interactions = null, string processors = null)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var b = new InputBinding
            {
                m_Name = composite,
                m_Path = composite,
                m_Action = action.m_Name,
                m_Interactions = interactions,
                m_Processors = processors,
                isComposite = true,
            };
            int idx = AppendBinding(action, action.m_ActionMap, b);
            return new CompositeSyntax(action, action.m_ActionMap, idx);
        }

        public static BindingSyntax ChangeBinding(this InputAction action, int index)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            return new BindingSyntax(action.m_ActionMap, MapActionBindingIndexToRaw(action, index), action);
        }

        public static BindingSyntax ChangeBinding(this InputAction action, string name)
        {
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
                if (string.Equals(bs[i].name, name, StringComparison.OrdinalIgnoreCase))
                    return action.ChangeBinding(i);
            return default;
        }

        public static BindingSyntax ChangeBinding(this InputActionMap actionMap, int index) => new BindingSyntax(actionMap, index, null);

        public static BindingSyntax ChangeBindingWithId(this InputAction action, string id) => ChangeBinding(action, new InputBinding { m_Id = id });
        public static BindingSyntax ChangeBindingWithId(this InputAction action, Guid id) => ChangeBinding(action, new InputBinding { m_Id = id.ToString() });
        public static BindingSyntax ChangeBindingWithGroup(this InputAction action, string group) => ChangeBinding(action, InputBinding.MaskByGroup(group));
        public static BindingSyntax ChangeBindingWithPath(this InputAction action, string path) => ChangeBinding(action, new InputBinding { path = path });
        public static BindingSyntax ChangeBinding(this InputAction action, InputBinding match)
        {
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
                if (match.Matches(bs[i]))
                    return action.ChangeBinding(i);
            return default;
        }

        public static BindingSyntax ChangeCompositeBinding(this InputAction action, string compositeName)
        {
            var bs = action.bindings;
            for (int i = 0; i < bs.Count; i++)
                if (bs[i].isComposite && (string.IsNullOrEmpty(compositeName) || string.Equals(bs[i].name, compositeName, StringComparison.OrdinalIgnoreCase) || string.Equals(bs[i].GetNameOfComposite(), compositeName, StringComparison.OrdinalIgnoreCase)))
                    return action.ChangeBinding(i);
            return default;
        }

        internal static int MapActionBindingIndexToRaw(InputAction action, int actionBindingIndex)
        {
            if (action.m_ActionMap == null)
                return actionBindingIndex;
            var all = action.m_ActionMap.m_Bindings;
            if (all == null) return -1;
            int seen = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (action.BindingBelongsToThisAction(ref all[i]))
                {
                    if (seen == actionBindingIndex) return i;
                    seen++;
                }
            }
            return -1;
        }

        public static void AddControlScheme(this InputActionAsset asset, InputControlScheme controlScheme)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            var old = asset.m_ControlSchemes;
            var next = new InputControlScheme[(old?.Length ?? 0) + 1];
            if (old != null) Array.Copy(old, next, old.Length);
            next[next.Length - 1] = controlScheme;
            asset.m_ControlSchemes = next;
        }

        public static ControlSchemeSyntax AddControlScheme(this InputActionAsset asset, string name)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            var scheme = new InputControlScheme(name);
            asset.AddControlScheme(scheme);
            return new ControlSchemeSyntax(asset, asset.m_ControlSchemes.Length - 1);
        }

        public static void RemoveControlScheme(this InputActionAsset asset, string name)
        {
            if (asset == null || asset.m_ControlSchemes == null) return;
            int idx = asset.FindControlSchemeIndex(name);
            if (idx < 0) return;
            var list = new List<InputControlScheme>(asset.m_ControlSchemes);
            list.RemoveAt(idx);
            asset.m_ControlSchemes = list.ToArray();
        }

        public static InputControlScheme WithBindingGroup(this InputControlScheme scheme, string bindingGroup) { scheme.bindingGroup = bindingGroup; return scheme; }
        public static InputControlScheme WithDevice(this InputControlScheme scheme, string controlPath, bool required) => AddReq(scheme, controlPath, !required, false);
        public static InputControlScheme WithRequiredDevice(this InputControlScheme scheme, string controlPath) => AddReq(scheme, controlPath, false, false);
        public static InputControlScheme WithOptionalDevice(this InputControlScheme scheme, string controlPath) => AddReq(scheme, controlPath, true, false);
        public static InputControlScheme OrWithRequiredDevice(this InputControlScheme scheme, string controlPath) => AddReq(scheme, controlPath, false, true);
        public static InputControlScheme OrWithOptionalDevice(this InputControlScheme scheme, string controlPath) => AddReq(scheme, controlPath, true, true);

        private static InputControlScheme AddReq(InputControlScheme scheme, string path, bool optional, bool isOr)
        {
            var old = scheme.m_DeviceRequirements;
            var next = new InputControlScheme.DeviceRequirement[(old?.Length ?? 0) + 1];
            if (old != null) Array.Copy(old, next, old.Length);
            next[next.Length - 1] = new InputControlScheme.DeviceRequirement { controlPath = path, isOptional = optional, isOR = isOr };
            scheme.m_DeviceRequirements = next;
            return scheme;
        }

        public unsafe partial struct BindingSyntax
        {
            private readonly InputActionMap m_ActionMap;
            private readonly InputAction m_Action;
            private int m_BindingIndex;

            internal BindingSyntax(InputActionMap map, int index, InputAction action)
            {
                m_ActionMap = map;
                m_Action = action;
                m_BindingIndex = index;
            }

            private InputBinding[] ArrayRef => m_ActionMap != null ? m_ActionMap.m_Bindings : m_Action?.m_SingletonActionBindings;
            public bool valid => ArrayRef != null && m_BindingIndex >= 0 && m_BindingIndex < ArrayRef.Length;
            public int bindingIndex => m_BindingIndex;
            public InputBinding binding => valid ? ArrayRef[m_BindingIndex] : default;

            private void Update(InputBinding b)
            {
                if (!valid) return;
                ArrayRef[m_BindingIndex] = b;
                if (m_Action != null && m_Action.enabled) m_Action.ResolveBindings();
                else m_ActionMap?.RebindEnabledActions();
            }

            public BindingSyntax WithName(string name) { var b = binding; b.name = name; Update(b); return this; }
            public BindingSyntax WithPath(string path) { var b = binding; b.path = path; Update(b); return this; }
            public BindingSyntax WithGroup(string group) { var b = binding; b.groups = string.IsNullOrEmpty(b.groups) ? group : $"{b.groups};{group}"; Update(b); return this; }
            public BindingSyntax WithGroups(string groups) { var b = binding; b.groups = groups; Update(b); return this; }
            public BindingSyntax WithInteraction(string interaction) { var b = binding; b.interactions = string.IsNullOrEmpty(b.interactions) ? interaction : $"{b.interactions};{interaction}"; Update(b); return this; }
            public BindingSyntax WithInteraction<TInteraction>() where TInteraction : IInputInteraction => WithInteraction(typeof(TInteraction).Name);
            public BindingSyntax WithInteractions(string interactions) { var b = binding; b.interactions = interactions; Update(b); return this; }
            public BindingSyntax WithProcessor(string processor) { var b = binding; b.processors = string.IsNullOrEmpty(b.processors) ? processor : $"{b.processors};{processor}"; Update(b); return this; }
            public BindingSyntax WithProcessor<TProcessor>() where TProcessor : InputProcessor => WithProcessor(typeof(TProcessor).Name);
            public BindingSyntax WithProcessors(string processors) { var b = binding; b.processors = processors; Update(b); return this; }
            public BindingSyntax Triggering(InputAction action) { var b = binding; b.action = action?.name; Update(b); return this; }
            public BindingSyntax To(InputBinding binding) { Update(binding); return this; }

            public BindingSyntax NextBinding() => new BindingSyntax(m_ActionMap, m_BindingIndex + 1, m_Action);
            public BindingSyntax PreviousBinding() => new BindingSyntax(m_ActionMap, m_BindingIndex - 1, m_Action);
            public BindingSyntax NextPartBinding(string partName) => NextBinding();
            public BindingSyntax PreviousPartBinding(string partName) => PreviousBinding();
            public BindingSyntax NextCompositeBinding(string compositeName = null) => NextBinding();
            public BindingSyntax PreviousCompositeBinding(string compositeName = null) => PreviousBinding();

            public BindingSyntax InsertPartBinding(string partName, string path)
            {
                var b = new InputBinding(path, binding.action, name: partName) { isPartOfComposite = true };
                int idx = AppendBinding(m_Action, m_ActionMap, b);
                return new BindingSyntax(m_ActionMap, idx, m_Action);
            }

            public void Erase()
            {
                if (!valid) return;
                var list = new List<InputBinding>(ArrayRef);
                list.RemoveAt(m_BindingIndex);
                if (m_ActionMap != null) m_ActionMap.m_Bindings = list.ToArray();
                else if (m_Action != null) m_Action.m_SingletonActionBindings = list.ToArray();
                m_BindingIndex = -1;
            }
        }

        public unsafe partial struct CompositeSyntax
        {
            private readonly InputAction m_Action;
            private readonly InputActionMap m_ActionMap;
            private readonly int m_BindingIndex;

            internal CompositeSyntax(InputAction action, InputActionMap map, int index)
            {
                m_Action = action;
                m_ActionMap = map;
                m_BindingIndex = index;
            }

            public int bindingIndex => m_BindingIndex;

            public CompositeSyntax With(string name, string binding, string groups = null, string processors = null)
            {
                var part = new InputBinding
                {
                    m_Name = name,
                    m_Path = binding,
                    m_Action = m_Action?.m_Name,
                    m_Groups = groups,
                    m_Processors = processors,
                    isPartOfComposite = true,
                };
                AppendBinding(m_Action, m_ActionMap, part);
                return this;
            }
        }

        public unsafe partial struct ControlSchemeSyntax
        {
            private readonly InputActionAsset m_Asset;
            private readonly int m_Index;

            internal ControlSchemeSyntax(InputActionAsset asset, int index)
            {
                m_Asset = asset;
                m_Index = index;
            }

            public ControlSchemeSyntax WithBindingGroup(string bindingGroup)
            {
                m_Asset.m_ControlSchemes[m_Index] = m_Asset.m_ControlSchemes[m_Index].WithBindingGroup(bindingGroup);
                return this;
            }

            public ControlSchemeSyntax WithRequiredDevice(string controlPath)
            {
                m_Asset.m_ControlSchemes[m_Index] = m_Asset.m_ControlSchemes[m_Index].WithRequiredDevice(controlPath);
                return this;
            }

            public ControlSchemeSyntax WithRequiredDevice<TDevice>() where TDevice : InputDevice => WithRequiredDevice($"<{typeof(TDevice).Name}>");
            public ControlSchemeSyntax WithOptionalDevice(string controlPath)
            {
                m_Asset.m_ControlSchemes[m_Index] = m_Asset.m_ControlSchemes[m_Index].WithOptionalDevice(controlPath);
                return this;
            }
            public ControlSchemeSyntax WithOptionalDevice<TDevice>() where TDevice : InputDevice => WithOptionalDevice($"<{typeof(TDevice).Name}>");
            public ControlSchemeSyntax OrWithRequiredDevice(string controlPath)
            {
                m_Asset.m_ControlSchemes[m_Index] = m_Asset.m_ControlSchemes[m_Index].OrWithRequiredDevice(controlPath);
                return this;
            }
            public ControlSchemeSyntax OrWithRequiredDevice<TDevice>() where TDevice : InputDevice => OrWithRequiredDevice($"<{typeof(TDevice).Name}>");
            public ControlSchemeSyntax OrWithOptionalDevice(string controlPath)
            {
                m_Asset.m_ControlSchemes[m_Index] = m_Asset.m_ControlSchemes[m_Index].OrWithOptionalDevice(controlPath);
                return this;
            }
            public ControlSchemeSyntax OrWithOptionalDevice<TDevice>() where TDevice : InputDevice => OrWithOptionalDevice($"<{typeof(TDevice).Name}>");

            public InputControlScheme Done() => m_Asset.m_ControlSchemes[m_Index];
        }
    }
}
