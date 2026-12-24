// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem.Layouts
{
    public unsafe partial class InputControlLayout
    {
        public const string VariantSeparator = ";";
        private static readonly InternedString s_DefaultVariant = new InternedString("Default");

        internal InternedString m_Name;
        internal Type m_Type;
        internal InternedString m_Variants;
        internal FourCC m_StateFormat;
        internal int m_StateSizeInBytes;
        internal bool? m_UpdateBeforeRender;
        internal bool? m_CanRunInBackground;
        internal bool m_IsGenericTypeOfDevice;
        internal bool m_HideInUI;
        internal bool m_IsNoisy;
        internal bool m_IsOverride;
        internal string m_DisplayName;
        internal InternedString[] m_BaseLayouts = Array.Empty<InternedString>();
        internal InternedString[] m_AppliedOverrides = Array.Empty<InternedString>();
        internal InternedString[] m_CommonUsages = Array.Empty<InternedString>();
        internal ControlItem[] m_Controls = Array.Empty<ControlItem>();

        public static InternedString DefaultVariant => s_DefaultVariant;
        public IEnumerable<InternedString> appliedOverrides => m_AppliedOverrides;
        public IEnumerable<InternedString> baseLayouts => m_BaseLayouts;
        public bool? canRunInBackground => m_CanRunInBackground;
        public ReadOnlyArray<InternedString> commonUsages => new ReadOnlyArray<InternedString>(m_CommonUsages);
        public ReadOnlyArray<ControlItem> controls => new ReadOnlyArray<ControlItem>(m_Controls);
        public string displayName => m_DisplayName;
        public bool hideInUI => m_HideInUI;
        public bool isControlLayout => !isDeviceLayout;
        public bool isDeviceLayout => m_Type != null && typeof(InputDevice).IsAssignableFrom(m_Type);
        public bool isGenericTypeOfDevice => m_IsGenericTypeOfDevice;
        public bool isNoisy => m_IsNoisy;
        public bool isOverride => m_IsOverride;
        public InternedString name => m_Name;
        public FourCC stateFormat => m_StateFormat;
        public int stateSizeInBytes => m_StateSizeInBytes;
        public Type type => m_Type;
        public bool updateBeforeRender => m_UpdateBeforeRender ?? false;
        public InternedString variants => m_Variants.IsEmpty() ? DefaultVariant : m_Variants;

        public ControlItem this[string path]
        {
            get
            {
                var found = FindControl(new InternedString(path));
                if (!found.HasValue)
                    throw new KeyNotFoundException($"Cannot find control '{path}' in layout '{m_Name}'.");
                return found.Value;
            }
        }

        public ControlItem? FindControl(InternedString path)
        {
            if (path.IsEmpty() || m_Controls == null) return null;
            string p = path.ToString();
            for (int i = 0; i < m_Controls.Length; i++)
            {
                if (string.Equals(m_Controls[i].m_Name.ToString(), p, StringComparison.OrdinalIgnoreCase))
                    return m_Controls[i];
            }
            return null;
        }

        public ControlItem? FindControlIncludingArrayElements(string path, out int arrayIndex)
        {
            arrayIndex = -1;
            if (string.IsNullOrEmpty(path) || m_Controls == null) return null;
            var exact = FindControl(new InternedString(path));
            if (exact.HasValue) return exact;

            for (int i = 0; i < m_Controls.Length; i++)
            {
                if (!m_Controls[i].isArray) continue;
                string prefix = m_Controls[i].m_Name.ToString();
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && path.Length > prefix.Length)
                {
                    if (int.TryParse(path.Substring(prefix.Length), out int idx) && idx >= 0 && idx < m_Controls[i].arraySize)
                    {
                        arrayIndex = idx;
                        return m_Controls[i];
                    }
                }
            }
            return null;
        }

        public Type GetValueType()
        {
            if (m_Type == null) return null;
            var cur = m_Type;
            while (cur != null)
            {
                if (cur.IsGenericType && cur.GetGenericTypeDefinition() == typeof(InputControl<>))
                    return cur.GetGenericArguments()[0];
                cur = cur.BaseType;
            }
            return typeof(byte[]);
        }

        public void MergeLayout(InputControlLayout other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (other.m_Type != null) m_Type = other.m_Type;
            if (other.m_StateFormat != default) m_StateFormat = other.m_StateFormat;
            if (other.m_StateSizeInBytes > m_StateSizeInBytes) m_StateSizeInBytes = other.m_StateSizeInBytes;
            if (!string.IsNullOrEmpty(other.m_DisplayName)) m_DisplayName = other.m_DisplayName;
            if (other.m_UpdateBeforeRender.HasValue) m_UpdateBeforeRender = other.m_UpdateBeforeRender;
            if (other.m_CanRunInBackground.HasValue) m_CanRunInBackground = other.m_CanRunInBackground;
            if (other.m_HideInUI) m_HideInUI = true;
            if (other.m_IsNoisy) m_IsNoisy = true;

            if (other.m_Controls != null && other.m_Controls.Length > 0)
            {
                var merged = new List<ControlItem>(m_Controls);
                for (int i = 0; i < other.m_Controls.Length; i++)
                {
                    var item = other.m_Controls[i];
                    int existing = -1;
                    for (int j = 0; j < merged.Count; j++)
                    {
                        if (string.Equals(merged[j].m_Name.ToString(), item.m_Name.ToString(), StringComparison.OrdinalIgnoreCase))
                        {
                            existing = j;
                            break;
                        }
                    }
                    if (existing >= 0)
                        merged[existing] = merged[existing].Merge(item);
                    else
                        merged.Add(item);
                }
                m_Controls = merged.ToArray();
            }
        }

        public static InputControlLayout FromType(string name, Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            var layout = new InputControlLayout
            {
                m_Name = new InternedString(string.IsNullOrEmpty(name) ? type.Name : name),
                m_Type = type,
            };

            var attr = type.GetCustomAttribute<InputControlLayoutAttribute>(false);
            if (attr != null)
            {
                layout.m_DisplayName = attr.displayName;
                layout.m_IsGenericTypeOfDevice = attr.isGenericTypeOfDevice;
                layout.m_HideInUI = attr.hideInUI;
                layout.m_IsNoisy = attr.isNoisy;
                if (!string.IsNullOrEmpty(attr.stateFormat))
                    layout.m_StateFormat = new FourCC(attr.stateFormat);
                if (!string.IsNullOrEmpty(attr.variants))
                    layout.m_Variants = new InternedString(attr.variants);
                if (attr.commonUsages != null && attr.commonUsages.Length > 0)
                {
                    layout.m_CommonUsages = new InternedString[attr.commonUsages.Length];
                    for (int i = 0; i < attr.commonUsages.Length; i++)
                        layout.m_CommonUsages[i] = new InternedString(attr.commonUsages[i]);
                }
                if (attr.updateBeforeRenderInternal.HasValue)
                    layout.m_UpdateBeforeRender = attr.updateBeforeRenderInternal;
                if (attr.canRunInBackgroundInternal.HasValue)
                    layout.m_CanRunInBackground = attr.canRunInBackgroundInternal;
            }

            if (type.BaseType != null && type.BaseType != typeof(object) && type.BaseType != typeof(InputControl) && type.BaseType != typeof(InputDevice))
                layout.m_BaseLayouts = new[] { new InternedString(type.BaseType.Name) };

            var items = new List<ControlItem>();
            if (attr != null && attr.stateType != null && attr.stateType.IsValueType)
            {
                try
                {
                    layout.m_StateSizeInBytes = Marshal.SizeOf(attr.stateType);
                }
                catch { }
                if (typeof(IInputStateTypeInfo).IsAssignableFrom(attr.stateType))
                {
                    try
                    {
                        var inst = (IInputStateTypeInfo)Activator.CreateInstance(attr.stateType);
                        if (layout.m_StateFormat == default)
                            layout.m_StateFormat = inst.format;
                    }
                    catch { }
                }
                CollectControlItemsFromType(attr.stateType, items, isStateStruct: true);
            }
            CollectControlItemsFromType(type, items, isStateStruct: false);
            layout.m_Controls = items.ToArray();
            return layout;
        }

        private static void CollectControlItemsFromType(Type sourceType, List<ControlItem> items, bool isStateStruct)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var field in sourceType.GetFields(flags))
            {
                if (field.Name.IndexOf('<') >= 0 || field.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false))
                    continue;
                var attrs = field.GetCustomAttributes<InputControlAttribute>(false);
                bool hasAny = false;
                uint fieldOffset = InputStateBlock.AutomaticOffset;
                if (isStateStruct)
                {
                    try { fieldOffset = (uint)Marshal.OffsetOf(sourceType, field.Name).ToInt32(); }
                    catch { }
                }
                foreach (var a in attrs)
                {
                    hasAny = true;
                    items.Add(CreateControlItemFromAttribute(a, field.Name, field.FieldType, fieldOffset));
                }
                if (!hasAny && !isStateStruct && typeof(InputControl).IsAssignableFrom(field.FieldType))
                {
                    items.Add(new ControlItem
                    {
                        m_Name = new InternedString(field.Name),
                        m_Layout = new InternedString(InferLayoutName(field.FieldType)),
                        m_Offset = InputStateBlock.AutomaticOffset,
                        m_Bit = 0u,
                    });
                }
            }
            foreach (var prop in sourceType.GetProperties(flags))
            {
                foreach (var a in prop.GetCustomAttributes<InputControlAttribute>(false))
                    items.Add(CreateControlItemFromAttribute(a, prop.Name, prop.PropertyType, InputStateBlock.AutomaticOffset));
            }
        }

        private static ControlItem CreateControlItemFromAttribute(InputControlAttribute a, string memberName, Type memberType, uint fieldOffset)
        {
            string ctrlName = !string.IsNullOrEmpty(a.name) ? a.name : memberName;
            string layoutName = !string.IsNullOrEmpty(a.layout) ? a.layout : InferLayoutName(memberType);
            var item = new ControlItem
            {
                m_Name = new InternedString(ctrlName),
                m_Layout = new InternedString(layoutName),
                m_Variants = !string.IsNullOrEmpty(a.variants) ? new InternedString(a.variants) : default,
                m_DisplayName = a.displayName,
                m_ShortDisplayName = a.shortDisplayName,
                m_UseStateFrom = a.useStateFrom,
                m_Offset = a.offset != InputStateBlock.InvalidOffset ? a.offset : fieldOffset,
                m_Bit = a.bit != InputStateBlock.InvalidOffset ? a.bit : 0u,
                m_SizeInBits = a.sizeInBits,
                m_Format = !string.IsNullOrEmpty(a.format) ? new FourCC(a.format) : InferFormat(memberType, layoutName),
                m_ArraySize = a.arraySize,
                m_IsNoisy = a.noisy,
                m_DontReset = a.dontReset,
                m_IsSynthetic = a.synthetic,
                m_IsFirstDefinedInThisLayout = true,
            };
            if (a.defaultState != null) item.m_DefaultState = PrimitiveValue.FromObject(a.defaultState);
            if (a.minValue != null) item.m_MinValue = PrimitiveValue.FromObject(a.minValue);
            if (a.maxValue != null) item.m_MaxValue = PrimitiveValue.FromObject(a.maxValue);
            if (!string.IsNullOrEmpty(a.parameters)) item.m_Parameters = NamedValue.ParseMultiple(a.parameters);
            if (!string.IsNullOrEmpty(a.processors)) item.m_Processors = ParseProcessorsArray(a.processors);
            if (!string.IsNullOrEmpty(a.usage))
                item.m_Usages = new[] { new InternedString(a.usage) };
            else if (a.usages != null && a.usages.Length > 0)
            {
                item.m_Usages = new InternedString[a.usages.Length];
                for (int i = 0; i < a.usages.Length; i++) item.m_Usages[i] = new InternedString(a.usages[i]);
            }
            if (!string.IsNullOrEmpty(a.alias))
                item.m_Aliases = new[] { new InternedString(a.alias) };
            else if (a.aliases != null && a.aliases.Length > 0)
            {
                item.m_Aliases = new InternedString[a.aliases.Length];
                for (int i = 0; i < a.aliases.Length; i++) item.m_Aliases[i] = new InternedString(a.aliases[i]);
            }
            return item;
        }

        private static string InferLayoutName(Type t)
        {
            if (t == typeof(bool)) return "Button";
            if (t == typeof(float) || t == typeof(double)) return "Axis";
            if (t == typeof(int) || t == typeof(uint) || t == typeof(short) || t == typeof(ushort) || t == typeof(byte) || t == typeof(sbyte)) return "Integer";
            if (t == typeof(Vector2)) return "Vector2";
            if (t == typeof(Vector3)) return "Vector3";
            if (t == typeof(Quaternion)) return "Quaternion";
            if (typeof(InputControl).IsAssignableFrom(t))
            {
                string n = t.Name;
                if (n.EndsWith("Control", StringComparison.Ordinal) && n.Length > 7)
                    return n.Substring(0, n.Length - 7);
                return n;
            }
            return "Button";
        }

        private static FourCC InferFormat(Type t, string layoutName)
        {
            if (t == typeof(float)) return InputStateBlock.FormatFloat;
            if (t == typeof(double)) return InputStateBlock.FormatDouble;
            if (t == typeof(int)) return InputStateBlock.FormatInt;
            if (t == typeof(uint)) return InputStateBlock.FormatUInt;
            if (t == typeof(short)) return InputStateBlock.FormatShort;
            if (t == typeof(ushort)) return InputStateBlock.FormatUShort;
            if (t == typeof(byte)) return InputStateBlock.FormatByte;
            if (t == typeof(sbyte)) return InputStateBlock.FormatSByte;
            if (t == typeof(Vector2)) return InputStateBlock.FormatVector2;
            if (t == typeof(Vector3)) return InputStateBlock.FormatVector3;
            if (t == typeof(Quaternion)) return InputStateBlock.FormatQuaternion;
            if (t == typeof(bool)) return InputStateBlock.FormatBit;
            if (string.Equals(layoutName, "Axis", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatFloat;
            if (string.Equals(layoutName, "Double", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatDouble;
            if (string.Equals(layoutName, "Vector2", StringComparison.OrdinalIgnoreCase) || string.Equals(layoutName, "Stick", StringComparison.OrdinalIgnoreCase) || string.Equals(layoutName, "Delta", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatVector2;
            if (string.Equals(layoutName, "Vector3", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatVector3;
            if (string.Equals(layoutName, "Quaternion", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatQuaternion;
            if (string.Equals(layoutName, "Pose", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatPose;
            if (string.Equals(layoutName, "Integer", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatInt;
            if (string.Equals(layoutName, "Touch", StringComparison.OrdinalIgnoreCase)) return TouchState.Format;
            if (string.Equals(layoutName, "TouchPhase", StringComparison.OrdinalIgnoreCase) || string.Equals(layoutName, "TouchPress", StringComparison.OrdinalIgnoreCase)) return InputStateBlock.FormatByte;
            if (string.Equals(layoutName, "Button", StringComparison.OrdinalIgnoreCase)
                || string.Equals(layoutName, "Digital", StringComparison.OrdinalIgnoreCase)
                || string.Equals(layoutName, "Key", StringComparison.OrdinalIgnoreCase)
                || string.Equals(layoutName, "DiscreteButton", StringComparison.OrdinalIgnoreCase)
                || string.Equals(layoutName, "AnyKey", StringComparison.OrdinalIgnoreCase)
                || string.Equals(layoutName, "Dpad", StringComparison.OrdinalIgnoreCase))
            {
                return InputStateBlock.FormatBit;
            }
            return default;
        }

        public static InputControlLayout FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentNullException(nameof(json));
            var obj = InputSystemJson.ParseObject(json);
            if (obj == null) return null;

            var layout = new InputControlLayout
            {
                m_Name = new InternedString(InputSystemJson.GetString(obj, "name", "")),
                m_DisplayName = InputSystemJson.GetString(obj, "displayName", null),
                m_IsGenericTypeOfDevice = InputSystemJson.GetBool(obj, "isGenericTypeOfDevice", false),
                m_HideInUI = InputSystemJson.GetBool(obj, "hideInUI", false),
            };
            string fmt = InputSystemJson.GetString(obj, "format", null);
            if (!string.IsNullOrEmpty(fmt)) layout.m_StateFormat = new FourCC(fmt);
            string variant = InputSystemJson.GetString(obj, "variant", null);
            if (!string.IsNullOrEmpty(variant)) layout.m_Variants = new InternedString(variant);
            if (obj.TryGetValue("beforeRender", out var brObj) && brObj != null)
            {
                if (brObj is bool brBool) layout.m_UpdateBeforeRender = brBool;
                else if (brObj is string brStr)
                {
                    if (string.Equals(brStr, "Update", StringComparison.OrdinalIgnoreCase) || string.Equals(brStr, "true", StringComparison.OrdinalIgnoreCase))
                        layout.m_UpdateBeforeRender = true;
                    else if (string.Equals(brStr, "Ignore", StringComparison.OrdinalIgnoreCase) || string.Equals(brStr, "false", StringComparison.OrdinalIgnoreCase))
                        layout.m_UpdateBeforeRender = false;
                }
            }
            if (obj.TryGetValue("runInBackground", out var ribObj) && ribObj != null)
            {
                if (ribObj is bool ribBool) layout.m_CanRunInBackground = ribBool;
                else if (ribObj is string ribStr)
                {
                    if (string.Equals(ribStr, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(ribStr, "CanRunInBackground", StringComparison.OrdinalIgnoreCase))
                        layout.m_CanRunInBackground = true;
                    else if (string.Equals(ribStr, "false", StringComparison.OrdinalIgnoreCase))
                        layout.m_CanRunInBackground = false;
                }
            }

            var bases = new List<InternedString>();
            string ext = InputSystemJson.GetString(obj, "extend", null);
            if (!string.IsNullOrEmpty(ext)) bases.Add(new InternedString(ext));
            var extMulti = InputSystemJson.GetArray(obj, "extendMultiple");
            if (extMulti != null)
            {
                for (int i = 0; i < extMulti.Count; i++)
                    if (extMulti[i] is string s && !string.IsNullOrEmpty(s))
                        bases.Add(new InternedString(s));
            }
            layout.m_BaseLayouts = bases.ToArray();

            var cu = InputSystemJson.GetArray(obj, "commonUsages");
            if (cu != null && cu.Count > 0)
            {
                layout.m_CommonUsages = new InternedString[cu.Count];
                for (int i = 0; i < cu.Count; i++)
                    layout.m_CommonUsages[i] = new InternedString(cu[i]?.ToString() ?? "");
            }

            var ctrlArr = InputSystemJson.GetArray(obj, "controls");
            if (ctrlArr != null && ctrlArr.Count > 0)
            {
                var list = new List<ControlItem>(ctrlArr.Count);
                uint maxByteEnd = 0;
                for (int i = 0; i < ctrlArr.Count; i++)
                {
                    if (!(ctrlArr[i] is Dictionary<string, object> co)) continue;
                    string cname = InputSystemJson.GetString(co, "name", "");
                    string clayout = InputSystemJson.GetString(co, "layout", "");
                    string cfmt = InputSystemJson.GetString(co, "format", "");
                    uint off = co.ContainsKey("offset") ? (uint)InputSystemJson.GetInt(co, "offset", 0) : InputStateBlock.AutomaticOffset;
                    uint bit = co.ContainsKey("bit") ? (uint)InputSystemJson.GetInt(co, "bit", 0) : 0u;
                    uint sizeBits = (uint)InputSystemJson.GetInt(co, "sizeInBits", 0);

                    var ci = new ControlItem
                    {
                        m_Name = new InternedString(cname),
                        m_Layout = new InternedString(clayout),
                        m_Variants = new InternedString(InputSystemJson.GetString(co, "variants", "")),
                        m_DisplayName = InputSystemJson.GetString(co, "displayName", null),
                        m_ShortDisplayName = InputSystemJson.GetString(co, "shortDisplayName", null),
                        m_UseStateFrom = InputSystemJson.GetString(co, "useStateFrom", null),
                        m_Offset = off,
                        m_Bit = bit,
                        m_SizeInBits = sizeBits,
                        m_Format = !string.IsNullOrEmpty(cfmt)
                            ? new FourCC(cfmt)
                            : (!string.IsNullOrEmpty(clayout) ? InferFormat(typeof(object), clayout) : default),
                        m_ArraySize = InputSystemJson.GetInt(co, "arraySize", 0),
                        m_IsNoisy = InputSystemJson.GetBool(co, "noisy", false),
                        m_DontReset = InputSystemJson.GetBool(co, "dontReset", false),
                        m_IsSynthetic = InputSystemJson.GetBool(co, "synthetic", false),
                        m_IsFirstDefinedInThisLayout = true,
                    };

                    if (co.TryGetValue("defaultState", out var defObj) && defObj != null)
                        ci.m_DefaultState = PrimitiveValue.FromObject(defObj);
                    if (co.TryGetValue("minValue", out var minObj) && minObj != null)
                        ci.m_MinValue = PrimitiveValue.FromObject(minObj);
                    if (co.TryGetValue("maxValue", out var maxObj) && maxObj != null)
                        ci.m_MaxValue = PrimitiveValue.FromObject(maxObj);
                    string cparams = InputSystemJson.GetString(co, "parameters", null);
                    if (!string.IsNullOrEmpty(cparams))
                        ci.m_Parameters = NamedValue.ParseMultiple(cparams);
                    string cprocs = InputSystemJson.GetString(co, "processors", null);
                    if (!string.IsNullOrEmpty(cprocs))
                        ci.m_Processors = ParseProcessorsArray(cprocs);

                    var usages = new List<InternedString>();
                    string u1 = InputSystemJson.GetString(co, "usage", null);
                    if (!string.IsNullOrEmpty(u1)) usages.Add(new InternedString(u1));
                    var uArr = InputSystemJson.GetArray(co, "usages");
                    if (uArr != null)
                        for (int k = 0; k < uArr.Count; k++)
                            if (uArr[k] is string us && !string.IsNullOrEmpty(us)) usages.Add(new InternedString(us));
                    if (usages.Count > 0) ci.m_Usages = usages.ToArray();

                    var aliases = new List<InternedString>();
                    string a1 = InputSystemJson.GetString(co, "alias", null);
                    if (!string.IsNullOrEmpty(a1)) aliases.Add(new InternedString(a1));
                    var aArr = InputSystemJson.GetArray(co, "aliases");
                    if (aArr != null)
                        for (int k = 0; k < aArr.Count; k++)
                            if (aArr[k] is string als && !string.IsNullOrEmpty(als)) aliases.Add(new InternedString(als));
                    if (aliases.Count > 0) ci.m_Aliases = aliases.ToArray();

                    if (off != InputStateBlock.AutomaticOffset)
                    {
                        uint byteLen = sizeBits > 0 ? (bit + sizeBits + 7u) / 8u : 4u;
                        if (off + byteLen > maxByteEnd) maxByteEnd = off + byteLen;
                    }
                    list.Add(ci);
                }
                layout.m_Controls = list.ToArray();
                if (maxByteEnd > 0) layout.m_StateSizeInBytes = (int)maxByteEnd;
            }
            return layout;
        }

        public string ToJson()
        {
            var sb = new StringBuilder(256);
            sb.Append("{\"name\":\"");
            sb.Append(m_Name.ToString());
            sb.Append('"');
            if (m_BaseLayouts.Length == 1)
            {
                sb.Append(",\"extend\":\"");
                sb.Append(m_BaseLayouts[0].ToString());
                sb.Append('"');
            }
            if (m_StateFormat != default)
            {
                sb.Append(",\"format\":\"");
                sb.Append(m_StateFormat.ToString());
                sb.Append('"');
            }
            if (!string.IsNullOrEmpty(m_DisplayName))
            {
                sb.Append(",\"displayName\":\"");
                sb.Append(m_DisplayName);
                sb.Append('"');
            }
            sb.Append(",\"controls\":[");
            for (int i = 0; i < m_Controls.Length; i++)
            {
                if (i > 0) sb.Append(',');
                var c = m_Controls[i];
                sb.Append("{\"name\":\""); sb.Append(c.m_Name.ToString());
                sb.Append("\",\"layout\":\""); sb.Append(c.m_Layout.ToString());
                sb.Append('"');
                if (c.m_Format != default) { sb.Append(",\"format\":\""); sb.Append(c.m_Format.ToString()); sb.Append('"'); }
                if (c.m_Offset != InputStateBlock.AutomaticOffset) { sb.Append(",\"offset\":"); sb.Append(c.m_Offset); }
                if (c.m_Bit != 0) { sb.Append(",\"bit\":"); sb.Append(c.m_Bit); }
                if (c.m_SizeInBits != 0) { sb.Append(",\"sizeInBits\":"); sb.Append(c.m_SizeInBits); }
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public unsafe partial class Builder
        {
            private readonly List<ControlItem> m_Controls = new List<ControlItem>();
            private ControlItem[] m_ControlsCache = Array.Empty<ControlItem>();

            public ReadOnlyArray<ControlItem> controls
            {
                get
                {
                    if (m_ControlsCache.Length != m_Controls.Count)
                        m_ControlsCache = m_Controls.ToArray();
                    return new ReadOnlyArray<ControlItem>(m_ControlsCache);
                }
            }
            public string displayName { get; set; }
            public string extendsLayout { get; set; }
            public string name { get; set; }
            public FourCC stateFormat { get; set; }
            public int stateSizeInBytes { get; set; }
            public Type type { get; set; }
            public bool? updateBeforeRender { get; set; }

            public Builder() { }

            public ControlBuilder AddControl(string name)
            {
                var item = new ControlItem
                {
                    m_Name = new InternedString(name),
                    m_Offset = InputStateBlock.AutomaticOffset,
                    m_IsFirstDefinedInThisLayout = true,
                };
                int idx = m_Controls.Count;
                m_Controls.Add(item);
                m_ControlsCache = Array.Empty<ControlItem>();
                return new ControlBuilder { m_Builder = this, m_Index = idx };
            }

            public Builder Extend(string baseLayoutName) { extendsLayout = baseLayoutName; return this; }
            public Builder WithDisplayName(string displayName) { this.displayName = displayName; return this; }
            public Builder WithFormat(string format) { stateFormat = new FourCC(format); return this; }
            public Builder WithFormat(FourCC format) { stateFormat = format; return this; }
            public Builder WithName(string name) { this.name = name; return this; }
            public Builder WithSizeInBytes(int sizeInBytes) { stateSizeInBytes = sizeInBytes; return this; }
            public Builder WithType<T>() where T : InputControl { type = typeof(T); return this; }

            public InputControlLayout Build()
            {
                var layout = new InputControlLayout
                {
                    m_Name = new InternedString(name ?? ""),
                    m_DisplayName = displayName,
                    m_Type = type,
                    m_StateFormat = stateFormat,
                    m_StateSizeInBytes = stateSizeInBytes,
                    m_UpdateBeforeRender = updateBeforeRender,
                    m_Controls = m_Controls.ToArray(),
                };
                if (!string.IsNullOrEmpty(extendsLayout))
                    layout.m_BaseLayouts = new[] { new InternedString(extendsLayout) };
                return layout;
            }

            internal ref ControlItem GetItem(int idx)
            {
                var arr = m_Controls.ToArray();
                return ref arr[idx];
            }

            internal void UpdateItem(int idx, ControlItem item)
            {
                m_Controls[idx] = item;
                m_ControlsCache = Array.Empty<ControlItem>();
            }

            public unsafe partial struct ControlBuilder
            {
                internal Builder m_Builder;
                internal int m_Index;

                private ControlItem Item => m_Builder.m_Controls[m_Index];
                private ControlBuilder Set(ControlItem item) { m_Builder.UpdateItem(m_Index, item); return this; }

                public ControlBuilder AsArrayOfControlsWithSize(int arraySize) { var i = Item; i.m_ArraySize = arraySize; return Set(i); }
                public ControlBuilder DontReset(bool value) { var i = Item; i.m_DontReset = value; return Set(i); }
                public ControlBuilder IsNoisy(bool value) { var i = Item; i.m_IsNoisy = value; return Set(i); }
                public ControlBuilder IsSynthetic(bool value) { var i = Item; i.m_IsSynthetic = value; return Set(i); }
                public ControlBuilder UsingStateFrom(string path) { var i = Item; i.m_UseStateFrom = path; return Set(i); }
                public ControlBuilder WithBitOffset(uint bit) { var i = Item; i.m_Bit = bit; return Set(i); }
                public ControlBuilder WithByteOffset(uint offset) { var i = Item; i.m_Offset = offset; return Set(i); }
                public ControlBuilder WithDefaultState(PrimitiveValue value) { var i = Item; i.m_DefaultState = value; return Set(i); }
                public ControlBuilder WithDisplayName(string displayName) { var i = Item; i.m_DisplayName = displayName; return Set(i); }
                public ControlBuilder WithFormat(string format) { var i = Item; i.m_Format = new FourCC(format); return Set(i); }
                public ControlBuilder WithFormat(FourCC format) { var i = Item; i.m_Format = format; return Set(i); }
                public ControlBuilder WithLayout(string layout) { var i = Item; i.m_Layout = new InternedString(layout); return Set(i); }
                public ControlBuilder WithParameters(string parameters)
                {
                    var i = Item;
                    i.m_Parameters = !string.IsNullOrEmpty(parameters) ? NamedValue.ParseMultiple(parameters) : null;
                    return Set(i);
                }
                public ControlBuilder WithProcessors(string processors)
                {
                    var i = Item;
                    i.m_Processors = !string.IsNullOrEmpty(processors) ? ParseProcessorsArray(processors) : null;
                    return Set(i);
                }
                public ControlBuilder WithRange(float minValue, float maxValue) { var i = Item; i.m_MinValue = new PrimitiveValue(minValue); i.m_MaxValue = new PrimitiveValue(maxValue); return Set(i); }
                public ControlBuilder WithSizeInBits(uint sizeInBits) { var i = Item; i.m_SizeInBits = sizeInBits; return Set(i); }
                public ControlBuilder WithUsages(IEnumerable<string> usages)
                {
                    var list = new List<InternedString>();
                    if (usages != null) foreach (var u in usages) if (!string.IsNullOrEmpty(u)) list.Add(new InternedString(u));
                    var i = Item; i.m_Usages = list.ToArray(); return Set(i);
                }
                public ControlBuilder WithUsages(params string[] usages) => WithUsages((IEnumerable<string>)usages);
                public ControlBuilder WithUsages(params InternedString[] usages) { var i = Item; i.m_Usages = usages ?? Array.Empty<InternedString>(); return Set(i); }
            }
        }

        public unsafe partial struct ControlItem
        {
            internal InternedString m_Name;
            internal InternedString m_Layout;
            internal InternedString m_Variants;
            internal string m_DisplayName;
            internal string m_ShortDisplayName;
            internal string m_UseStateFrom;
            internal uint m_Offset;
            internal uint m_Bit;
            internal uint m_SizeInBits;
            internal FourCC m_Format;
            internal int m_ArraySize;
            internal bool m_DontReset;
            internal bool m_IsNoisy;
            internal bool m_IsSynthetic;
            internal bool m_IsFirstDefinedInThisLayout;
            internal bool m_IsModifyingExistingControl;
            internal PrimitiveValue m_DefaultState;
            internal PrimitiveValue m_MinValue;
            internal PrimitiveValue m_MaxValue;
            internal InternedString[] m_Aliases;
            internal InternedString[] m_Usages;
            internal NamedValue[] m_Parameters;
            internal NameAndParameters[] m_Processors;

            public ReadOnlyArray<InternedString> aliases => new ReadOnlyArray<InternedString>(m_Aliases ?? Array.Empty<InternedString>());
            public int arraySize => m_ArraySize;
            public uint bit => m_Bit;
            public PrimitiveValue defaultState => m_DefaultState;
            public string displayName => m_DisplayName;
            public bool dontReset => m_DontReset;
            public FourCC format => m_Format;
            public bool isArray => m_ArraySize > 0;
            public bool isFirstDefinedInThisLayout => m_IsFirstDefinedInThisLayout;
            public bool isModifyingExistingControl => m_IsModifyingExistingControl;
            public bool isNoisy => m_IsNoisy;
            public bool isSynthetic => m_IsSynthetic;
            public InternedString layout => m_Layout;
            public PrimitiveValue maxValue => m_MaxValue;
            public PrimitiveValue minValue => m_MinValue;
            public InternedString name => m_Name;
            public uint offset => m_Offset;
            public ReadOnlyArray<NamedValue> parameters => new ReadOnlyArray<NamedValue>(m_Parameters ?? Array.Empty<NamedValue>());
            public ReadOnlyArray<NameAndParameters> processors => new ReadOnlyArray<NameAndParameters>(m_Processors ?? Array.Empty<NameAndParameters>());
            public string shortDisplayName => m_ShortDisplayName;
            public uint sizeInBits => m_SizeInBits;
            public ReadOnlyArray<InternedString> usages => new ReadOnlyArray<InternedString>(m_Usages ?? Array.Empty<InternedString>());
            public string useStateFrom => m_UseStateFrom;
            public InternedString variants => m_Variants;

            public ControlItem Merge(ControlItem other)
            {
                var result = this;
                if (!other.m_Layout.IsEmpty()) result.m_Layout = other.m_Layout;
                if (!other.m_Variants.IsEmpty()) result.m_Variants = other.m_Variants;
                if (!string.IsNullOrEmpty(other.m_DisplayName)) result.m_DisplayName = other.m_DisplayName;
                if (!string.IsNullOrEmpty(other.m_ShortDisplayName)) result.m_ShortDisplayName = other.m_ShortDisplayName;
                if (!string.IsNullOrEmpty(other.m_UseStateFrom)) result.m_UseStateFrom = other.m_UseStateFrom;
                if (other.m_Offset != InputStateBlock.AutomaticOffset) result.m_Offset = other.m_Offset;
                if (other.m_Bit != 0) result.m_Bit = other.m_Bit;
                if (other.m_SizeInBits != 0) result.m_SizeInBits = other.m_SizeInBits;
                if (other.m_Format != default) result.m_Format = other.m_Format;
                if (other.m_ArraySize > 0) result.m_ArraySize = other.m_ArraySize;
                if (other.m_Aliases != null && other.m_Aliases.Length > 0) result.m_Aliases = other.m_Aliases;
                if (other.m_Usages != null && other.m_Usages.Length > 0) result.m_Usages = other.m_Usages;
                if (!other.m_DefaultState.isEmpty) result.m_DefaultState = other.m_DefaultState;
                if (!other.m_MinValue.isEmpty) result.m_MinValue = other.m_MinValue;
                if (!other.m_MaxValue.isEmpty) result.m_MaxValue = other.m_MaxValue;
                if (other.m_Parameters != null && other.m_Parameters.Length > 0) result.m_Parameters = other.m_Parameters;
                if (other.m_Processors != null && other.m_Processors.Length > 0) result.m_Processors = other.m_Processors;
                if (other.m_DontReset) result.m_DontReset = true;
                if (other.m_IsNoisy) result.m_IsNoisy = true;
                if (other.m_IsSynthetic) result.m_IsSynthetic = true;
                result.m_IsModifyingExistingControl = true;
                return result;
            }
        }

        private static NameAndParameters[] ParseProcessorsArray(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var list = new List<NameAndParameters>();
            foreach (var np in NameAndParameters.ParseMultiple(text))
                list.Add(np);
            return list.Count > 0 ? list.ToArray() : null;
        }

        [Serializable]
        internal partial struct ControlItemJson
        {
            public string name;
            public string layout;
            public string variants;
            public string usage;
            public string alias;
            public string useStateFrom;
            public uint offset;
            public uint bit;
            public uint sizeInBits;
            public string format;
            public int arraySize;
            public string[] usages;
            public string[] aliases;
            public string parameters;
            public string processors;
            public string displayName;
            public string shortDisplayName;
            public bool noisy;
            public bool dontReset;
            public bool synthetic;
            public string defaultState;
            public string minValue;
            public string maxValue;
        }

        [Serializable]
        internal partial struct LayoutJson
        {
            public string name;
            public string extend;
            public string[] extendMultiple;
            public string format;
            public string beforeRender;
            public string runInBackground;
            public string[] commonUsages;
            public string displayName;
            public string description;
            public string type;
            public string variant;
            public bool isGenericTypeOfDevice;
            public bool hideInUI;
            public ControlItemJson[] controls;
        }

        [Serializable]
        internal partial class LayoutJsonNameAndDescriptorOnly
        {
            public string name;
            public string extend;
            public string[] extendMultiple;
            public InputDeviceMatcher.MatcherJson device;
        }

        public unsafe partial class LayoutNotFoundException : Exception
        {
            public string layout { get; }
            public LayoutNotFoundException() { }
            protected LayoutNotFoundException(SerializationInfo info, StreamingContext context) : base(info, context) { }
            public LayoutNotFoundException(string name) : base($"Cannot find control layout '{name}'") { layout = name; }
            public LayoutNotFoundException(string message, Exception innerException) : base(message, innerException) { }
            public LayoutNotFoundException(string name, string message) : base(message) { layout = name; }
        }
    }
}
