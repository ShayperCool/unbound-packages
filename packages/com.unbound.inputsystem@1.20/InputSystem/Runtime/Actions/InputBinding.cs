// Clean-room Unbound Input System implementation.
using System;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    [Serializable]
    public unsafe partial struct InputBinding : IEquatable<InputBinding>
    {
        public const char Separator = ';';

        [SerializeField] internal string m_Name;
        [SerializeField] internal string m_Id;
        [SerializeField] internal string m_Path;
        [SerializeField] internal string m_Interactions;
        [SerializeField] internal string m_Processors;
        [SerializeField] internal string m_Groups;
        [SerializeField] internal string m_Action;
        [SerializeField] internal Flags m_Flags;

        [NonSerialized] private string m_OverridePath;
        [NonSerialized] private string m_OverrideInteractions;
        [NonSerialized] private string m_OverrideProcessors;

        public string name { get => m_Name; set => m_Name = value; }

        public Guid id
        {
            get
            {
                if (string.IsNullOrEmpty(m_Id))
                    return default;
                return Guid.TryParse(m_Id, out var g) ? g : default;
            }
            set => m_Id = value.ToString();
        }

        public string path { get => m_Path; set => m_Path = value; }
        public string overridePath { get => m_OverridePath; set => m_OverridePath = value; }
        public string interactions { get => m_Interactions; set => m_Interactions = value; }
        public string overrideInteractions { get => m_OverrideInteractions; set => m_OverrideInteractions = value; }
        public string processors { get => m_Processors; set => m_Processors = value; }
        public string overrideProcessors { get => m_OverrideProcessors; set => m_OverrideProcessors = value; }
        public string groups { get => m_Groups; set => m_Groups = value; }
        public string action { get => m_Action; set => m_Action = value; }

        public bool isComposite
        {
            get => (m_Flags & Flags.Composite) != 0;
            set
            {
                if (value) m_Flags |= Flags.Composite;
                else m_Flags &= ~Flags.Composite;
            }
        }

        public bool isPartOfComposite
        {
            get => (m_Flags & Flags.PartOfComposite) != 0;
            set
            {
                if (value) m_Flags |= Flags.PartOfComposite;
                else m_Flags &= ~Flags.PartOfComposite;
            }
        }

        public bool hasOverrides => m_OverridePath != null || m_OverrideProcessors != null || m_OverrideInteractions != null;
        public string effectivePath => m_OverridePath ?? m_Path;
        public string effectiveInteractions => m_OverrideInteractions ?? m_Interactions;
        public string effectiveProcessors => m_OverrideProcessors ?? m_Processors;

        public InputBinding(string path, string action = null, string groups = null, string processors = null, string interactions = null, string name = null)
        {
            m_Path = path;
            m_Action = action;
            m_Groups = groups;
            m_Processors = processors;
            m_Interactions = interactions;
            m_Name = name;
            m_Id = null;
            m_Flags = Flags.None;
            m_OverridePath = null;
            m_OverrideInteractions = null;
            m_OverrideProcessors = null;
        }

        internal void GenerateId()
        {
            if (string.IsNullOrEmpty(m_Id))
                m_Id = Guid.NewGuid().ToString();
        }

        public string GetNameOfComposite()
        {
            if (!isComposite || string.IsNullOrEmpty(path))
                return null;
            int paren = path.IndexOf('(');
            return paren >= 0 ? path.Substring(0, paren).Trim() : path.Trim();
        }

        public static InputBinding MaskByGroup(string group)
        {
            return new InputBinding { groups = group };
        }

        public static InputBinding MaskByGroups(params string[] groups)
        {
            if (groups == null || groups.Length == 0)
                return default;
            return new InputBinding { groups = string.Join(";", groups) };
        }

        public bool Matches(InputBinding binding)
        {
            if (!string.IsNullOrEmpty(m_Id) && !string.Equals(m_Id, binding.m_Id, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.IsNullOrEmpty(m_Action) && !string.Equals(m_Action, binding.m_Action, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.IsNullOrEmpty(m_Name) && !string.Equals(m_Name, binding.m_Name, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.IsNullOrEmpty(m_Path) && !string.Equals(m_Path, binding.effectivePath, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.IsNullOrEmpty(m_Groups))
            {
                if (string.IsNullOrEmpty(binding.m_Groups))
                    return false;
                if (!GroupsOverlap(m_Groups, binding.m_Groups))
                    return false;
            }
            return true;
        }

        internal static bool GroupsOverlap(string maskGroups, string bindingGroups)
        {
            // Zero-alloc substring scan across ';' separated group tokens
            int mStart = 0;
            while (mStart < maskGroups.Length)
            {
                int mEnd = maskGroups.IndexOf(Separator, mStart);
                if (mEnd < 0) mEnd = maskGroups.Length;
                int mLen = mEnd - mStart;
                if (mLen > 0)
                {
                    int bStart = 0;
                    while (bStart < bindingGroups.Length)
                    {
                        int bEnd = bindingGroups.IndexOf(Separator, bStart);
                        if (bEnd < 0) bEnd = bindingGroups.Length;
                        int bLen = bEnd - bStart;
                        if (bLen == mLen && string.Compare(maskGroups, mStart, bindingGroups, bStart, mLen, StringComparison.OrdinalIgnoreCase) == 0)
                            return true;
                        bStart = bEnd + 1;
                    }
                }
                mStart = mEnd + 1;
            }
            return false;
        }

        public string ToDisplayString(DisplayStringOptions options = default, InputControl control = default)
            => ToDisplayString(out _, out _, options, control);

        public string ToDisplayString(out string deviceLayoutName, out string controlPath, DisplayStringOptions options = default, InputControl control = default)
        {
            string p = (options & DisplayStringOptions.IgnoreBindingOverrides) != 0 ? path : effectivePath;
            var hrOpts = InputControlPath.HumanReadableStringOptions.None;
            if ((options & DisplayStringOptions.DontOmitDevice) == 0)
                hrOpts |= InputControlPath.HumanReadableStringOptions.OmitDevice;
            if ((options & DisplayStringOptions.DontUseShortDisplayNames) == 0)
                hrOpts |= InputControlPath.HumanReadableStringOptions.UseShortNames;
            return InputControlPath.ToHumanReadableString(p, out deviceLayoutName, out controlPath, hrOpts, control);
        }

        public bool Equals(InputBinding other)
        {
            return string.Equals(effectivePath, other.effectivePath, StringComparison.OrdinalIgnoreCase)
                && string.Equals(effectiveInteractions, other.effectiveInteractions, StringComparison.OrdinalIgnoreCase)
                && string.Equals(effectiveProcessors, other.effectiveProcessors, StringComparison.OrdinalIgnoreCase)
                && string.Equals(groups, other.groups, StringComparison.OrdinalIgnoreCase)
                && string.Equals(action, other.action, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj) => obj is InputBinding other && Equals(other);
        public override int GetHashCode() => (effectivePath ?? "").ToLowerInvariant().GetHashCode();
        public static bool operator ==(InputBinding left, InputBinding right) => left.Equals(right);
        public static bool operator !=(InputBinding left, InputBinding right) => !left.Equals(right);

        public override string ToString()
        {
            return string.IsNullOrEmpty(action) ? (effectivePath ?? "") : $"{action}:{effectivePath}";
        }

        [Flags]
        public enum DisplayStringOptions
        {
            DontUseShortDisplayNames = 1,
            DontOmitDevice = 2,
            DontIncludeInteractions = 4,
            IgnoreBindingOverrides = 8,
        }
    }
}
