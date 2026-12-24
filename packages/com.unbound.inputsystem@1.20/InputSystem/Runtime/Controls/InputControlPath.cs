// Clean-room Unbound Input System implementation.
using System;
using System.Collections.Generic;

namespace UnityEngine.InputSystem
{
    public static unsafe partial class InputControlPath
    {
        public const string Wildcard = "*";
        public const string DoubleWildcard = "**";
        public const char Separator = '/';

        public static string Combine(InputControl parent, string path)
        {
            if (parent == null)
                return string.IsNullOrEmpty(path) ? string.Empty : path;
            if (string.IsNullOrEmpty(path))
                return parent.path;
            if (path[0] == Separator)
                return parent.path + path;
            return parent.path + Separator + path;
        }

        public static string TryGetDeviceLayout(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            int idx = path[0] == Separator ? 1 : 0;
            int slash = path.IndexOf(Separator, idx);
            string seg = slash < 0 ? path.Substring(idx) : path.Substring(idx, slash - idx);
            var comp = ParseComponent(seg);
            return string.IsNullOrEmpty(comp.m_Layout) ? null : comp.m_Layout;
        }

        public static string TryGetControlLayout(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            int lastSlash = path.LastIndexOf(Separator);
            string seg = lastSlash < 0 ? path : path.Substring(lastSlash + 1);
            var comp = ParseComponent(seg);
            return string.IsNullOrEmpty(comp.m_Layout) ? null : comp.m_Layout;
        }

        public static string[] TryGetDeviceUsages(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            int idx = path[0] == Separator ? 1 : 0;
            int slash = path.IndexOf(Separator, idx);
            string seg = slash < 0 ? path.Substring(idx) : path.Substring(idx, slash - idx);
            var comp = ParseComponent(seg);
            return comp.m_Usages != null && comp.m_Usages.Length > 0 ? comp.m_Usages : null;
        }

        public static IEnumerable<ParsedPathComponent> Parse(string path)
        {
            var list = new List<ParsedPathComponent>();
            if (string.IsNullOrEmpty(path)) return list;
            int start = path[0] == Separator ? 1 : 0;
            while (start < path.Length)
            {
                int slash = path.IndexOf(Separator, start);
                string seg = slash < 0 ? path.Substring(start) : path.Substring(start, slash - start);
                if (seg.Length > 0)
                    list.Add(ParseComponent(seg));
                if (slash < 0) break;
                start = slash + 1;
            }
            return list;
        }

        internal static ParsedPathComponent ParseComponent(string seg)
        {
            var comp = new ParsedPathComponent();
            if (string.IsNullOrEmpty(seg)) return comp;
            List<string> usages = null;
            int i = 0;
            while (i < seg.Length)
            {
                char c = seg[i];
                if (c == '<')
                {
                    int end = seg.IndexOf('>', i + 1);
                    if (end < 0) break;
                    comp.m_Layout = seg.Substring(i + 1, end - i - 1);
                    i = end + 1;
                }
                else if (c == '{')
                {
                    int end = seg.IndexOf('}', i + 1);
                    if (end < 0) break;
                    if (usages == null) usages = new List<string>();
                    usages.Add(seg.Substring(i + 1, end - i - 1));
                    i = end + 1;
                }
                else if (c == '#' && i + 1 < seg.Length && seg[i + 1] == '(')
                {
                    int end = seg.IndexOf(')', i + 2);
                    if (end < 0) break;
                    comp.m_DisplayName = seg.Substring(i + 2, end - i - 2);
                    i = end + 1;
                }
                else
                {
                    int start = i;
                    while (i < seg.Length && seg[i] != '<' && seg[i] != '{' && !(seg[i] == '#' && i + 1 < seg.Length && seg[i + 1] == '('))
                        i++;
                    comp.m_Name = seg.Substring(start, i - start);
                }
            }
            if (usages != null) comp.m_Usages = usages.ToArray();
            return comp;
        }

        public static bool Matches(string expected, InputControl control)
        {
            if (string.IsNullOrEmpty(expected) || control == null)
                return false;
            var comps = ParseList(expected);
            if (comps.Count == 0) return false;

            // Collect chain from device root down to control
            var chain = new List<InputControl>(4);
            var cur = control;
            while (cur != null)
            {
                chain.Add(cur);
                cur = cur.parent;
            }
            chain.Reverse();

            return MatchChain(comps, 0, chain, 0, matchPrefix: false);
        }

        public static bool MatchesPrefix(string expected, InputControl control)
        {
            if (string.IsNullOrEmpty(expected) || control == null)
                return false;
            var comps = ParseList(expected);
            if (comps.Count == 0) return false;

            var chain = new List<InputControl>(4);
            var cur = control;
            while (cur != null)
            {
                chain.Add(cur);
                cur = cur.parent;
            }
            chain.Reverse();

            return MatchChain(comps, 0, chain, 0, matchPrefix: true);
        }

        private static List<ParsedPathComponent> ParseList(string path)
        {
            var list = new List<ParsedPathComponent>(4);
            if (string.IsNullOrEmpty(path)) return list;
            int start = path[0] == Separator ? 1 : 0;
            while (start < path.Length)
            {
                int slash = path.IndexOf(Separator, start);
                string seg = slash < 0 ? path.Substring(start) : path.Substring(start, slash - start);
                if (seg.Length > 0)
                    list.Add(ParseComponent(seg));
                if (slash < 0) break;
                start = slash + 1;
            }
            return list;
        }

        private static bool MatchChain(List<ParsedPathComponent> comps, int ci, List<InputControl> chain, int chi, bool matchPrefix)
        {
            if (ci == comps.Count)
                return matchPrefix || chi == chain.Count;
            if (chi >= chain.Count)
                return false;

            var comp = comps[ci];
            if (comp.m_Name == DoubleWildcard)
            {
                for (int k = chi; k <= chain.Count; k++)
                {
                    if (MatchChain(comps, ci + 1, chain, k, matchPrefix))
                        return true;
                }
                return false;
            }

            if (comp.Matches(chain[chi]))
            {
                if (MatchChain(comps, ci + 1, chain, chi + 1, matchPrefix))
                    return true;
            }

            // Allow matching a descendant usage directly when path has `*/{Usage}` (e.g. `*/{Submit}` -> `<Keyboard>/enter`)
            if (ci == 1 && comps.Count == 2 && comp.m_Usages != null && comp.m_Usages.Length > 0 && string.IsNullOrEmpty(comp.m_Name) && string.IsNullOrEmpty(comp.m_Layout))
            {
                if (comp.Matches(chain[chain.Count - 1]))
                    return true;
            }

            return false;
        }

        public static InputControl TryFindControl(InputControl control, string path, int indexInPath = 0)
        {
            if (control == null || string.IsNullOrEmpty(path))
                return null;
            string sub = indexInPath > 0 ? path.Substring(indexInPath) : path;
            var comps = ParseList(sub);
            if (comps.Count == 0) return null;
            return FindControlRecursive(control, comps, 0);
        }

        public static TControl TryFindControl<TControl>(InputControl control, string path, int indexInPath = 0) where TControl : InputControl
        {
            return TryFindControl(control, path, indexInPath) as TControl;
        }

        public static InputControl TryFindChild(InputControl control, string path, int indexInPath = 0)
        {
            if (control == null || string.IsNullOrEmpty(path))
                return null;
            string sub = indexInPath > 0 ? path.Substring(indexInPath) : path;
            var comps = ParseList(sub);
            if (comps.Count == 0) return null;
            for (int i = 0; i < control.m_Children.Length; i++)
            {
                var found = FindControlRecursive(control.m_Children[i], comps, 0);
                if (found != null) return found;
            }
            // Also check allControls of device if single usage lookup
            if (comps.Count == 1 && comps[0].m_Usages != null && comps[0].m_Usages.Length > 0 && control is InputDevice dev)
            {
                var all = dev.allControls;
                for (int i = 0; i < all.Count; i++)
                {
                    if (comps[0].Matches(all[i])) return all[i];
                }
            }
            return null;
        }

        public static TControl TryFindChild<TControl>(InputControl control, string path, int indexInPath = 0) where TControl : InputControl
        {
            return TryFindChild(control, path, indexInPath) as TControl;
        }

        private static InputControl FindControlRecursive(InputControl current, List<ParsedPathComponent> comps, int index)
        {
            if (current == null || index >= comps.Count)
                return null;
            var comp = comps[index];

            // Double wildcard (`**`): matches 0 or more path segments at this position
            if (comp.m_Name == DoubleWildcard && string.IsNullOrEmpty(comp.m_Layout) &&
                (comp.m_Usages == null || comp.m_Usages.Length == 0) && string.IsNullOrEmpty(comp.m_DisplayName))
            {
                if (index == comps.Count - 1)
                    return current;
                // 0 segments consumed: try matching next component on `current` itself
                var zeroMatch = FindControlRecursive(current, comps, index + 1);
                if (zeroMatch != null) return zeroMatch;
                // 1+ segments consumed: keep `**` active on children
                for (int i = 0; i < current.m_Children.Length; i++)
                {
                    var childMatch = FindControlRecursive(current.m_Children[i], comps, index);
                    if (childMatch != null) return childMatch;
                }
                return null;
            }

            if (!comp.Matches(current))
                return null;
            if (index == comps.Count - 1)
                return current;

            // If next component is `**` and we can also consume 0 segments on children:
            // Standard recursion onto children with index + 1 handles both 0-segment (matching child directly)
            // and 1+-segment (skipping child and descending further)!
            // Also if next component is trailing `**`, `current` itself matches (0 trailing segments).
            var next = comps[index + 1];
            if (next.m_Name == DoubleWildcard && string.IsNullOrEmpty(next.m_Layout) &&
                (next.m_Usages == null || next.m_Usages.Length == 0) && string.IsNullOrEmpty(next.m_DisplayName))
            {
                if (index + 1 == comps.Count - 1)
                    return current;
                // Try matching after `**` directly on `current`? No: `current` matched `comps[index]`,
                // so `comps[index + 2]` must match a child (0 segments skipped between `current` and child) or deeper descendant!
                for (int i = 0; i < current.m_Children.Length; i++)
                {
                    var found = FindControlRecursive(current.m_Children[i], comps, index + 1);
                    if (found != null) return found;
                }
                return null;
            }

            // Check direct children first
            for (int i = 0; i < current.m_Children.Length; i++)
            {
                var found = FindControlRecursive(current.m_Children[i], comps, index + 1);
                if (found != null) return found;
            }

            // If next component is a usage-only selector (e.g. `{Submit}`), search all descendants
            if (index + 1 == comps.Count - 1 && next.m_Usages != null && next.m_Usages.Length > 0 && string.IsNullOrEmpty(next.m_Name) && string.IsNullOrEmpty(next.m_Layout))
            {
                return FindDescendantMatching(current, next);
            }

            return null;
        }

        private static InputControl FindDescendantMatching(InputControl parent, ParsedPathComponent comp)
        {
            for (int i = 0; i < parent.m_Children.Length; i++)
            {
                var c = parent.m_Children[i];
                if (comp.Matches(c)) return c;
                var d = FindDescendantMatching(c, comp);
                if (d != null) return d;
            }
            return null;
        }

        public static InputControl[] TryFindControls(InputControl control, string path, int indexInPath = 0)
        {
            var list = new List<InputControl>();
            CollectControls(control, path, indexInPath, list);
            return list.ToArray();
        }

        public static int TryFindControls(InputControl control, string path, ref InputControlList<InputControl> matches, int indexInPath = 0)
        {
            return TryFindControls<InputControl>(control, path, indexInPath, ref matches);
        }

        public static int TryFindControls<TControl>(InputControl control, string path, int indexInPath, ref InputControlList<TControl> matches) where TControl : InputControl
        {
            var list = new List<InputControl>();
            CollectControls(control, path, indexInPath, list);
            int added = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] is TControl tc)
                {
                    matches.Add(tc);
                    added++;
                }
            }
            return added;
        }

        internal static void CollectControls(InputControl root, string path, int indexInPath, List<InputControl> results)
        {
            if (root == null || string.IsNullOrEmpty(path)) return;
            string sub = indexInPath > 0 ? path.Substring(indexInPath) : path;
            var comps = ParseList(sub);
            if (comps.Count == 0) return;
            CollectControlsRecursive(root, comps, 0, results);
        }

        private static void CollectControlsRecursive(InputControl current, List<ParsedPathComponent> comps, int index, List<InputControl> results)
        {
            if (current == null || index >= comps.Count) return;
            var comp = comps[index];

            // Double wildcard (`**`): matches 0 or more path segments at this position
            if (comp.m_Name == DoubleWildcard && string.IsNullOrEmpty(comp.m_Layout) &&
                (comp.m_Usages == null || comp.m_Usages.Length == 0) && string.IsNullOrEmpty(comp.m_DisplayName))
            {
                if (index == comps.Count - 1)
                {
                    AddUniqueControl(results, current);
                    for (int i = 0; i < current.m_Children.Length; i++)
                        CollectControlsRecursive(current.m_Children[i], comps, index, results);
                    return;
                }
                // 0 segments consumed: try matching next component on `current`
                CollectControlsRecursive(current, comps, index + 1, results);
                // 1+ segments consumed: keep `**` active on children
                for (int i = 0; i < current.m_Children.Length; i++)
                    CollectControlsRecursive(current.m_Children[i], comps, index, results);
                return;
            }

            if (!comp.Matches(current)) return;
            if (index == comps.Count - 1)
            {
                AddUniqueControl(results, current);
                return;
            }

            var next = comps[index + 1];
            if (next.m_Name == DoubleWildcard && string.IsNullOrEmpty(next.m_Layout) &&
                (next.m_Usages == null || next.m_Usages.Length == 0) && string.IsNullOrEmpty(next.m_DisplayName))
            {
                if (index + 1 == comps.Count - 1)
                    AddUniqueControl(results, current);
                for (int i = 0; i < current.m_Children.Length; i++)
                    CollectControlsRecursive(current.m_Children[i], comps, index + 1, results);
                return;
            }

            int before = results.Count;
            for (int i = 0; i < current.m_Children.Length; i++)
                CollectControlsRecursive(current.m_Children[i], comps, index + 1, results);

            // If next component is usage-only (e.g., */{Submit}), search all descendants
            if (results.Count == before && index + 1 == comps.Count - 1 && next.m_Usages != null && next.m_Usages.Length > 0 && string.IsNullOrEmpty(next.m_Name) && string.IsNullOrEmpty(next.m_Layout))
            {
                CollectDescendantsMatching(current, next, results);
            }
        }

        private static void AddUniqueControl(List<InputControl> results, InputControl ctrl)
        {
            for (int i = 0; i < results.Count; i++)
                if (ReferenceEquals(results[i], ctrl)) return;
            results.Add(ctrl);
        }

        private static void CollectDescendantsMatching(InputControl parent, ParsedPathComponent comp, List<InputControl> results)
        {
            for (int i = 0; i < parent.m_Children.Length; i++)
            {
                var c = parent.m_Children[i];
                if (comp.Matches(c)) results.Add(c);
                CollectDescendantsMatching(c, comp, results);
            }
        }

        public static string ToHumanReadableString(string path, HumanReadableStringOptions options = HumanReadableStringOptions.None, InputControl control = default)
        {
            return ToHumanReadableString(path, out _, out _, options, control);
        }

        public static string ToHumanReadableString(string path, out string deviceLayoutName, out string controlPath, HumanReadableStringOptions options = HumanReadableStringOptions.None, InputControl control = default)
        {
            deviceLayoutName = TryGetDeviceLayout(path);
            controlPath = path;
            if (string.IsNullOrEmpty(path)) return string.Empty;
            if (control != null)
                return (options & HumanReadableStringOptions.UseShortNames) != 0 ? control.shortDisplayName : control.displayName;
            int slash = path.IndexOf(Separator, path[0] == Separator ? 1 : 0);
            string tail = slash >= 0 ? path.Substring(slash + 1) : path;
            controlPath = tail;
            if ((options & HumanReadableStringOptions.OmitDevice) != 0 || string.IsNullOrEmpty(deviceLayoutName))
                return tail;
            return $"{tail} [{deviceLayoutName}]";
        }

        internal static bool WildcardMatch(string pattern, string text)
        {
            if (string.IsNullOrEmpty(pattern) || pattern == Wildcard) return true;
            if (string.IsNullOrEmpty(text)) return false;
            int pi = 0, ti = 0, starIdx = -1, matchIdx = 0;
            while (ti < text.Length)
            {
                if (pi < pattern.Length && (char.ToLowerInvariant(pattern[pi]) == char.ToLowerInvariant(text[ti])))
                {
                    pi++; ti++;
                }
                else if (pi < pattern.Length && pattern[pi] == '*')
                {
                    starIdx = pi++;
                    matchIdx = ti;
                }
                else if (starIdx != -1)
                {
                    pi = starIdx + 1;
                    ti = ++matchIdx;
                }
                else return false;
            }
            while (pi < pattern.Length && pattern[pi] == '*') pi++;
            return pi == pattern.Length;
        }

        internal static bool LayoutMatches(string expectedLayout, InputControl control)
        {
            if (string.IsNullOrEmpty(expectedLayout) || expectedLayout == Wildcard) return true;
            if (WildcardMatch(expectedLayout, control.layout)) return true;
            if (InputSystem.IsFirstLayoutBasedOnSecond(control.layout, expectedLayout)) return true;
            // Check class inheritance hierarchy for device/control layouts (e.g. <Pointer> matches Mouse/Pen/Touchscreen, <Gamepad> matches XInputController/DualShockGamepad)
            var t = control.GetType();
            while (t != null && t != typeof(object))
            {
                if (string.Equals(t.Name, expectedLayout, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (t.Name.EndsWith("Control", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(t.Name.Substring(0, t.Name.Length - 7), expectedLayout, StringComparison.OrdinalIgnoreCase))
                    return true;
                t = t.BaseType;
            }
            return false;
        }

        [Flags]
        public enum HumanReadableStringOptions
        {
            None = 0,
            OmitDevice = 2,
            UseShortNames = 4,
        }

        public unsafe partial struct ParsedPathComponent
        {
            internal string m_Layout;
            internal string[] m_Usages;
            internal string m_Name;
            internal string m_DisplayName;

            public string layout => m_Layout;
            public IEnumerable<string> usages => m_Usages ?? Array.Empty<string>();
            public string name => m_Name;
            public string displayName => m_DisplayName;

            public bool Matches(InputControl control)
            {
                if (control == null) return false;
                if (!string.IsNullOrEmpty(m_Layout) && !LayoutMatches(m_Layout, control))
                    return false;
                if (!string.IsNullOrEmpty(m_Name) && m_Name != Wildcard)
                {
                    bool nameHit = WildcardMatch(m_Name, control.name);
                    if (!nameHit)
                    {
                        for (int i = 0; i < control.m_Aliases.Length; i++)
                        {
                            if (WildcardMatch(m_Name, control.m_Aliases[i].ToString()))
                            {
                                nameHit = true;
                                break;
                            }
                        }
                    }
                    if (!nameHit) return false;
                }
                if (m_Usages != null && m_Usages.Length > 0)
                {
                    for (int i = 0; i < m_Usages.Length; i++)
                    {
                        if (!control.HasUsage(m_Usages[i]))
                            return false;
                    }
                }
                if (!string.IsNullOrEmpty(m_DisplayName))
                {
                    if (!string.Equals(m_DisplayName, control.displayName, StringComparison.OrdinalIgnoreCase))
                        return false;
                }
                return true;
            }
        }
    }
}
