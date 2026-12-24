// Clean-room Unbound Input System implementation (v0/v1 JSON round-trip).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public unsafe partial class InputActionAsset : ScriptableObject, IInputActionCollection2
    {
        public const string Extension = "inputactions";

        [SerializeField] internal InputActionMap[] m_ActionMaps;
        [SerializeField] internal InputControlScheme[] m_ControlSchemes;
        [SerializeField] internal bool m_IsProjectWide;

        [NonSerialized] private InputBinding? m_BindingMask;
        [NonSerialized] private ReadOnlyArray<InputDevice>? m_Devices;

        public bool enabled
        {
            get
            {
                if (m_ActionMaps == null) return false;
                for (int i = 0; i < m_ActionMaps.Length; i++)
                    if (m_ActionMaps[i] != null && m_ActionMaps[i].enabled) return true;
                return false;
            }
        }

        public ReadOnlyArray<InputActionMap> actionMaps => new ReadOnlyArray<InputActionMap>(m_ActionMaps);
        public ReadOnlyArray<InputControlScheme> controlSchemes => new ReadOnlyArray<InputControlScheme>(m_ControlSchemes);

        public IEnumerable<InputBinding> bindings
        {
            get
            {
                if (m_ActionMaps == null) yield break;
                for (int i = 0; i < m_ActionMaps.Length; i++)
                {
                    var map = m_ActionMaps[i];
                    if (map == null || map.m_Bindings == null) continue;
                    for (int j = 0; j < map.m_Bindings.Length; j++)
                        yield return map.m_Bindings[j];
                }
            }
        }

        public InputBinding? bindingMask
        {
            get => m_BindingMask;
            set
            {
                m_BindingMask = value;
                if (m_ActionMaps != null)
                {
                    for (int i = 0; i < m_ActionMaps.Length; i++)
                        m_ActionMaps[i]?.RebindEnabledActions();
                }
            }
        }

        public ReadOnlyArray<InputDevice>? devices
        {
            get => m_Devices;
            set
            {
                m_Devices = value;
                if (m_ActionMaps != null)
                {
                    for (int i = 0; i < m_ActionMaps.Length; i++)
                        m_ActionMaps[i]?.RebindEnabledActions();
                }
            }
        }

        public InputAction this[string actionNameOrId]
        {
            get
            {
                var act = FindAction(actionNameOrId, throwIfNotFound: false);
                if (act == null)
                    throw new KeyNotFoundException($"Cannot find action '{actionNameOrId}' in '{this}'.");
                return act;
            }
        }

        public InputActionAsset() { }

        public string ToJson()
        {
            return SerializeMapsAndSchemesToJson(name, m_ActionMaps, m_ControlSchemes);
        }

        public void LoadFromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new ArgumentNullException(nameof(json));

            var root = InputSystemJson.ParseObject(json);
            if (root == null)
                throw new ArgumentException("Invalid InputActionAsset JSON.", nameof(json));

            string assetName = InputSystemJson.GetString(root, "name", null);
            if (!string.IsNullOrEmpty(assetName))
                name = assetName;

            var mapsList = new List<InputActionMap>();
            var mapsJson = InputSystemJson.GetArray(root, "maps");
            if (mapsJson != null)
            {
                for (int i = 0; i < mapsJson.Count; i++)
                {
                    if (!(mapsJson[i] is Dictionary<string, object> mo)) continue;
                    var map = new InputActionMap
                    {
                        m_Name = InputSystemJson.GetString(mo, "name", ""),
                        m_Id = InputSystemJson.GetString(mo, "id", ""),
                        m_Asset = this,
                    };
                    if (string.IsNullOrEmpty(map.m_Id))
                        map.m_Id = Guid.NewGuid().ToString();

                    var actsList = new List<InputAction>();
                    var actsJson = InputSystemJson.GetArray(mo, "actions");
                    if (actsJson != null)
                    {
                        for (int a = 0; a < actsJson.Count; a++)
                        {
                            if (!(actsJson[a] is Dictionary<string, object> ao)) continue;
                            string typeStr = InputSystemJson.GetString(ao, "type", "Value");
                            InputActionType actType = InputActionType.Value;
                            if (string.Equals(typeStr, "Button", StringComparison.OrdinalIgnoreCase))
                                actType = InputActionType.Button;
                            else if (string.Equals(typeStr, "PassThrough", StringComparison.OrdinalIgnoreCase) || InputSystemJson.GetBool(ao, "passThrough", false))
                                actType = InputActionType.PassThrough;

                            string expCtrl = InputSystemJson.GetString(ao, "expectedControlType", "");
                            if (string.IsNullOrEmpty(expCtrl))
                                expCtrl = InputSystemJson.GetString(ao, "expectedControlLayout", "");

                            var act = new InputAction
                            {
                                m_Name = InputSystemJson.GetString(ao, "name", ""),
                                m_Id = InputSystemJson.GetString(ao, "id", ""),
                                m_Type = actType,
                                m_ExpectedControlType = expCtrl,
                                m_Processors = InputSystemJson.GetString(ao, "processors", ""),
                                m_Interactions = InputSystemJson.GetString(ao, "interactions", ""),
                                m_Priority = InputSystemJson.GetInt(ao, "priority", 0),
                                m_ActionMap = map,
                            };
                            if (string.IsNullOrEmpty(act.m_Id))
                                act.m_Id = Guid.NewGuid().ToString();
                            if (InputSystemJson.GetBool(ao, "initialStateCheck", false))
                                act.m_Flags |= InputAction.ActionFlags.WantsInitialStateCheck;
                            actsList.Add(act);
                        }
                    }
                    map.m_Actions = actsList.ToArray();

                    var bindsList = new List<InputBinding>();
                    var bindsJson = InputSystemJson.GetArray(mo, "bindings");
                    if (bindsJson != null)
                    {
                        for (int b = 0; b < bindsJson.Count; b++)
                        {
                            if (!(bindsJson[b] is Dictionary<string, object> bo)) continue;
                            var binding = new InputBinding
                            {
                                m_Name = InputSystemJson.GetString(bo, "name", ""),
                                m_Id = InputSystemJson.GetString(bo, "id", ""),
                                m_Path = InputSystemJson.GetString(bo, "path", ""),
                                m_Interactions = InputSystemJson.GetString(bo, "interactions", ""),
                                m_Processors = InputSystemJson.GetString(bo, "processors", ""),
                                m_Groups = InputSystemJson.GetString(bo, "groups", ""),
                                m_Action = InputSystemJson.GetString(bo, "action", ""),
                            };
                            if (string.IsNullOrEmpty(binding.m_Id))
                                binding.m_Id = Guid.NewGuid().ToString();
                            binding.isComposite = InputSystemJson.GetBool(bo, "isComposite", false);
                            binding.isPartOfComposite = InputSystemJson.GetBool(bo, "isPartOfComposite", false);
                            bindsList.Add(binding);
                        }
                    }
                    map.m_Bindings = bindsList.ToArray();
                    mapsList.Add(map);
                }
            }
            m_ActionMaps = mapsList.ToArray();

            var schemesList = new List<InputControlScheme>();
            var schemesJson = InputSystemJson.GetArray(root, "controlSchemes");
            if (schemesJson != null)
            {
                for (int i = 0; i < schemesJson.Count; i++)
                {
                    if (!(schemesJson[i] is Dictionary<string, object> so)) continue;
                    var reqs = new List<InputControlScheme.DeviceRequirement>();
                    var devsJson = InputSystemJson.GetArray(so, "devices");
                    if (devsJson != null)
                    {
                        for (int d = 0; d < devsJson.Count; d++)
                        {
                            if (!(devsJson[d] is Dictionary<string, object> dro)) continue;
                            var req = new InputControlScheme.DeviceRequirement
                            {
                                controlPath = InputSystemJson.GetString(dro, "devicePath", ""),
                                isOptional = InputSystemJson.GetBool(dro, "isOptional", false),
                                isOR = InputSystemJson.GetBool(dro, "isOR", false),
                            };
                            reqs.Add(req);
                        }
                    }
                    schemesList.Add(new InputControlScheme
                    {
                        m_Name = InputSystemJson.GetString(so, "name", ""),
                        m_BindingGroup = InputSystemJson.GetString(so, "bindingGroup", ""),
                        m_DeviceRequirements = reqs.ToArray(),
                    });
                }
            }
            m_ControlSchemes = schemesList.ToArray();
        }

        public static InputActionAsset FromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new ArgumentNullException(nameof(json));
            var asset = CreateInstance<InputActionAsset>();
            asset.LoadFromJson(json);
            return asset;
        }

        internal static string SerializeMapsAndSchemesToJson(string assetName, InputActionMap[] maps, InputControlScheme[] schemes)
        {
            var sb = new StringBuilder(1024);
            sb.Append("{\"version\":1,");
            if (!string.IsNullOrEmpty(assetName))
            {
                sb.Append("\"name\":");
                InputSystemJson.AppendEscapedString(sb, assetName);
                sb.Append(',');
            }
            sb.Append("\"maps\":[");
            if (maps != null)
            {
                for (int i = 0; i < maps.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    var m = maps[i];
                    sb.Append("{\"name\":");
                    InputSystemJson.AppendEscapedString(sb, m.m_Name ?? "");
                    sb.Append(",\"id\":");
                    InputSystemJson.AppendEscapedString(sb, m.id.ToString());
                    sb.Append(",\"actions\":[");
                    if (m.m_Actions != null)
                    {
                        for (int a = 0; a < m.m_Actions.Length; a++)
                        {
                            if (a > 0) sb.Append(',');
                            var act = m.m_Actions[a];
                            sb.Append("{\"name\":");
                            InputSystemJson.AppendEscapedString(sb, act.m_Name ?? "");
                            sb.Append(",\"type\":");
                            InputSystemJson.AppendEscapedString(sb, act.m_Type.ToString());
                            sb.Append(",\"id\":");
                            InputSystemJson.AppendEscapedString(sb, act.id.ToString());
                            sb.Append(",\"expectedControlType\":");
                            InputSystemJson.AppendEscapedString(sb, act.m_ExpectedControlType ?? "");
                            sb.Append(",\"processors\":");
                            InputSystemJson.AppendEscapedString(sb, act.m_Processors ?? "");
                            sb.Append(",\"interactions\":");
                            InputSystemJson.AppendEscapedString(sb, act.m_Interactions ?? "");
                            sb.Append(",\"initialStateCheck\":");
                            sb.Append((act.m_Flags & InputAction.ActionFlags.WantsInitialStateCheck) != 0 ? "true" : "false");
                            sb.Append(",\"priority\":");
                            sb.Append(act.m_Priority);
                            sb.Append('}');
                        }
                    }
                    sb.Append("],\"bindings\":[");
                    if (m.m_Bindings != null)
                    {
                        for (int b = 0; b < m.m_Bindings.Length; b++)
                        {
                            if (b > 0) sb.Append(',');
                            var bind = m.m_Bindings[b];
                            sb.Append("{\"name\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Name ?? "");
                            sb.Append(",\"id\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Id ?? "");
                            sb.Append(",\"path\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Path ?? "");
                            sb.Append(",\"interactions\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Interactions ?? "");
                            sb.Append(",\"processors\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Processors ?? "");
                            sb.Append(",\"groups\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Groups ?? "");
                            sb.Append(",\"action\":");
                            InputSystemJson.AppendEscapedString(sb, bind.m_Action ?? "");
                            sb.Append(",\"isComposite\":");
                            sb.Append(bind.isComposite ? "true" : "false");
                            sb.Append(",\"isPartOfComposite\":");
                            sb.Append(bind.isPartOfComposite ? "true" : "false");
                            sb.Append('}');
                        }
                    }
                    sb.Append("]}");
                }
            }
            sb.Append("],\"controlSchemes\":[");
            if (schemes != null)
            {
                for (int i = 0; i < schemes.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    var s = schemes[i];
                    sb.Append("{\"name\":");
                    InputSystemJson.AppendEscapedString(sb, s.m_Name ?? "");
                    sb.Append(",\"bindingGroup\":");
                    InputSystemJson.AppendEscapedString(sb, s.bindingGroup ?? "");
                    sb.Append(",\"devices\":[");
                    if (s.m_DeviceRequirements != null)
                    {
                        for (int d = 0; d < s.m_DeviceRequirements.Length; d++)
                        {
                            if (d > 0) sb.Append(',');
                            var req = s.m_DeviceRequirements[d];
                            sb.Append("{\"devicePath\":");
                            InputSystemJson.AppendEscapedString(sb, req.controlPath ?? "");
                            sb.Append(",\"isOptional\":");
                            sb.Append(req.isOptional ? "true" : "false");
                            sb.Append(",\"isOR\":");
                            sb.Append(req.isOR ? "true" : "false");
                            sb.Append('}');
                        }
                    }
                    sb.Append("]}");
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public InputAction FindAction(string actionNameOrId, bool throwIfNotFound = false)
        {
            if (string.IsNullOrEmpty(actionNameOrId))
            {
                if (throwIfNotFound) throw new ArgumentNullException(nameof(actionNameOrId));
                return null;
            }
            if (m_ActionMaps != null)
            {
                int slash = actionNameOrId.IndexOf('/');
                if (slash >= 0)
                {
                    string mapName = actionNameOrId.Substring(0, slash);
                    string actName = actionNameOrId.Substring(slash + 1);
                    var map = FindActionMap(mapName, false);
                    var found = map?.FindAction(actName, false);
                    if (found != null) return found;
                }
                else
                {
                    for (int i = 0; i < m_ActionMaps.Length; i++)
                    {
                        var found = m_ActionMaps[i]?.FindAction(actionNameOrId, false);
                        if (found != null) return found;
                    }
                }
            }
            if (throwIfNotFound)
                throw new ArgumentException($"No action '{actionNameOrId}' in '{this}'.", nameof(actionNameOrId));
            return null;
        }

        public InputAction FindAction(Guid guid) => FindAction(guid.ToString(), false);

        public int FindBinding(InputBinding mask, out InputAction action)
        {
            action = null;
            if (m_ActionMaps == null) return -1;
            for (int i = 0; i < m_ActionMaps.Length; i++)
            {
                int idx = m_ActionMaps[i].FindBinding(mask, out action);
                if (idx >= 0) return idx;
            }
            return -1;
        }

        public InputActionMap FindActionMap(string nameOrId, bool throwIfNotFound = false)
        {
            if (string.IsNullOrEmpty(nameOrId))
            {
                if (throwIfNotFound) throw new ArgumentNullException(nameof(nameOrId));
                return null;
            }
            if (m_ActionMaps != null)
            {
                for (int i = 0; i < m_ActionMaps.Length; i++)
                {
                    var m = m_ActionMaps[i];
                    if (m == null) continue;
                    if (string.Equals(m.m_Name, nameOrId, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(m.m_Id, nameOrId, StringComparison.OrdinalIgnoreCase))
                        return m;
                }
            }
            if (throwIfNotFound)
                throw new ArgumentException($"Cannot find action map '{nameOrId}' in '{this}'.", nameof(nameOrId));
            return null;
        }

        public InputActionMap FindActionMap(Guid id) => FindActionMap(id.ToString(), false);

        public int FindControlSchemeIndex(string name)
        {
            if (string.IsNullOrEmpty(name) || m_ControlSchemes == null) return -1;
            for (int i = 0; i < m_ControlSchemes.Length; i++)
            {
                if (string.Equals(m_ControlSchemes[i].m_Name, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public InputControlScheme? FindControlScheme(string name)
        {
            int idx = FindControlSchemeIndex(name);
            return idx >= 0 ? m_ControlSchemes[idx] : (InputControlScheme?)null;
        }

        public bool IsUsableWithDevice(InputDevice device)
        {
            if (device == null || m_ActionMaps == null) return false;
            for (int i = 0; i < m_ActionMaps.Length; i++)
                if (m_ActionMaps[i] != null && m_ActionMaps[i].IsUsableWithDevice(device)) return true;
            return false;
        }

        public void Enable()
        {
            if (m_ActionMaps == null) return;
            for (int i = 0; i < m_ActionMaps.Length; i++)
                m_ActionMaps[i]?.Enable();
        }

        public void Disable()
        {
            if (m_ActionMaps == null) return;
            for (int i = 0; i < m_ActionMaps.Length; i++)
                m_ActionMaps[i]?.Disable();
        }

        public bool Contains(InputAction action)
        {
            if (action == null || m_ActionMaps == null) return false;
            for (int i = 0; i < m_ActionMaps.Length; i++)
                if (m_ActionMaps[i] != null && m_ActionMaps[i].Contains(action)) return true;
            return false;
        }

        public IEnumerator<InputAction> GetEnumerator()
        {
            if (m_ActionMaps == null) yield break;
            for (int i = 0; i < m_ActionMaps.Length; i++)
            {
                var m = m_ActionMaps[i];
                if (m == null || m.m_Actions == null) continue;
                for (int j = 0; j < m.m_Actions.Length; j++)
                    yield return m.m_Actions[j];
            }
        }

        IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        [Serializable]
        internal partial struct ReadFileJson
        {
            public int version;
            public string name;
            public InputActionMap.ReadMapJson[] maps;
            public InputControlScheme.SchemeJson[] controlSchemes;
        }

        [Serializable]
        internal partial struct WriteFileJson
        {
            public int version;
            public string name;
            public InputActionMap.WriteMapJson[] maps;
            public InputControlScheme.SchemeJson[] controlSchemes;
        }

        [Serializable]
        internal partial struct WriteFileJsonNoName
        {
            public InputActionMap.WriteMapJson[] maps;
            public InputControlScheme.SchemeJson[] controlSchemes;
        }
    }
}
