// Clean-room Unbound Input System implementation.
using System;
using System.Text;

namespace UnityEngine.InputSystem.Layouts
{
    [Serializable]
    public unsafe partial struct InputDeviceDescription : IEquatable<InputDeviceDescription>
    {
        [SerializeField] internal string m_InterfaceName;
        [SerializeField] internal string m_DeviceClass;
        [SerializeField] internal string m_Manufacturer;
        [SerializeField] internal string m_Product;
        [SerializeField] internal string m_Serial;
        [SerializeField] internal string m_Version;
        [SerializeField] internal string m_Capabilities;

        public string interfaceName { get => m_InterfaceName; set => m_InterfaceName = value; }
        public string deviceClass { get => m_DeviceClass; set => m_DeviceClass = value; }
        public string manufacturer { get => m_Manufacturer; set => m_Manufacturer = value; }
        public string product { get => m_Product; set => m_Product = value; }
        public string serial { get => m_Serial; set => m_Serial = value; }
        public string version { get => m_Version; set => m_Version = value; }
        public string capabilities { get => m_Capabilities; set => m_Capabilities = value; }

        public bool empty =>
            string.IsNullOrEmpty(m_InterfaceName) &&
            string.IsNullOrEmpty(m_DeviceClass) &&
            string.IsNullOrEmpty(m_Manufacturer) &&
            string.IsNullOrEmpty(m_Product) &&
            string.IsNullOrEmpty(m_Serial) &&
            string.IsNullOrEmpty(m_Version) &&
            string.IsNullOrEmpty(m_Capabilities);

        public string ToJson()
        {
            var sb = new StringBuilder(128);
            sb.Append('{');
            bool first = true;
            AppendField(sb, "interface", m_InterfaceName, ref first);
            AppendField(sb, "type", m_DeviceClass, ref first);
            AppendField(sb, "product", m_Product, ref first);
            AppendField(sb, "serial", m_Serial, ref first);
            AppendField(sb, "version", m_Version, ref first);
            AppendField(sb, "manufacturer", m_Manufacturer, ref first);
            AppendField(sb, "capabilities", m_Capabilities, ref first);
            sb.Append('}');
            return sb.ToString();
        }

        private static void AppendField(StringBuilder sb, string key, string val, ref bool first)
        {
            if (!first) sb.Append(',');
            first = false;
            sb.Append('"').Append(key).Append("\":\"");
            if (val != null)
            {
                for (int i = 0; i < val.Length; i++)
                {
                    char c = val[i];
                    if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                    else if (c == '\n') sb.Append("\\n");
                    else if (c == '\r') sb.Append("\\r");
                    else if (c == '\t') sb.Append("\\t");
                    else sb.Append(c);
                }
            }
            sb.Append('"');
        }

        public static InputDeviceDescription FromJson(string json)
        {
            var desc = new InputDeviceDescription();
            if (string.IsNullOrWhiteSpace(json))
                return desc;
            var obj = InputSystemJson.ParseObject(json);
            if (obj == null)
                return desc;
            if (obj.TryGetValue("interface", out var v)) desc.m_InterfaceName = v as string ?? "";
            if (obj.TryGetValue("type", out v)) desc.m_DeviceClass = v as string ?? "";
            if (obj.TryGetValue("product", out v)) desc.m_Product = v as string ?? "";
            if (obj.TryGetValue("serial", out v)) desc.m_Serial = v as string ?? "";
            if (obj.TryGetValue("version", out v)) desc.m_Version = v as string ?? "";
            if (obj.TryGetValue("manufacturer", out v)) desc.m_Manufacturer = v as string ?? "";
            if (obj.TryGetValue("capabilities", out v)) desc.m_Capabilities = v as string ?? "";
            return desc;
        }

        public bool Equals(InputDeviceDescription other)
        {
            return string.Equals(m_InterfaceName ?? "", other.m_InterfaceName ?? "", StringComparison.OrdinalIgnoreCase)
                && string.Equals(m_DeviceClass ?? "", other.m_DeviceClass ?? "", StringComparison.OrdinalIgnoreCase)
                && string.Equals(m_Manufacturer ?? "", other.m_Manufacturer ?? "", StringComparison.OrdinalIgnoreCase)
                && string.Equals(m_Product ?? "", other.m_Product ?? "", StringComparison.OrdinalIgnoreCase)
                && string.Equals(m_Serial ?? "", other.m_Serial ?? "", StringComparison.OrdinalIgnoreCase)
                && string.Equals(m_Version ?? "", other.m_Version ?? "", StringComparison.OrdinalIgnoreCase)
                && string.Equals(m_Capabilities ?? "", other.m_Capabilities ?? "", StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj) => obj is InputDeviceDescription other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = (m_InterfaceName ?? "").ToLowerInvariant().GetHashCode();
                h = (h * 397) ^ (m_DeviceClass ?? "").ToLowerInvariant().GetHashCode();
                h = (h * 397) ^ (m_Product ?? "").ToLowerInvariant().GetHashCode();
                return h;
            }
        }

        public static bool operator ==(InputDeviceDescription left, InputDeviceDescription right) => left.Equals(right);
        public static bool operator !=(InputDeviceDescription left, InputDeviceDescription right) => !left.Equals(right);

        public override string ToString()
        {
            bool hasProduct = !string.IsNullOrEmpty(product);
            bool hasManufacturer = !string.IsNullOrEmpty(manufacturer);
            bool hasInterface = !string.IsNullOrEmpty(interfaceName);
            if (hasProduct && hasManufacturer) return $"{manufacturer} {product}";
            if (hasProduct) return product;
            if (hasInterface) return $"{interfaceName}:{deviceClass}";
            return deviceClass ?? string.Empty;
        }
    }
}
