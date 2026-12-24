// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatQueryLayout
    {
        private static readonly Regex kBoundsRegex = new Regex(
            @"\[(?<x1>-?\d+),(?<y1>-?\d+)\]\[(?<x2>-?\d+),(?<y2>-?\d+)\]",
            RegexOptions.Compiled);

        private sealed class AttributePriorityComparer : IComparer<string>
        {
            internal static readonly AttributePriorityComparer Instance = new AttributePriorityComparer();

            private static int GetPriorityRank(string key)
            {
                if (string.Equals(key, "class", StringComparison.Ordinal)) return 0;
                if (string.Equals(key, "bounds", StringComparison.Ordinal)) return 1;
                if (string.Equals(key, "resource-id", StringComparison.Ordinal)) return 2;
                if (string.Equals(key, "text", StringComparison.Ordinal)) return 3;
                return 4;
            }

            public int Compare(string x, string y)
            {
                int rx = GetPriorityRank(x);
                int ry = GetPriorityRank(y);
                if (rx != ry)
                    return rx.CompareTo(ry);
                return string.Compare(x, y, StringComparison.Ordinal);
            }
        }

        internal class LayoutNode
        {
            internal int Id { get; }
            internal string ClassName { get; }
            internal string ResourceId { get; }
            internal Rect Bounds { get; }
            internal List<LayoutNode> Childs { get; } = new List<LayoutNode>();
            internal SortedDictionary<string, string> Values { get; } =
                new SortedDictionary<string, string>(AttributePriorityComparer.Instance);

            internal LayoutNode(int id, string className, string resourceId, Rect bounds)
            {
                Id = id;
                ClassName = className ?? string.Empty;
                ResourceId = resourceId ?? string.Empty;
                Bounds = bounds;
            }

            internal Rect BoundsToScreen(Vector2 deviceDisplaySize, Rect uiWindow)
            {
                if (deviceDisplaySize.x <= 0f || deviceDisplaySize.y <= 0f)
                    return Rect.zero;

                float scaleX = uiWindow.width / deviceDisplaySize.x;
                float scaleY = uiWindow.height / deviceDisplaySize.y;

                return new Rect(
                    uiWindow.x + Bounds.x * scaleX,
                    uiWindow.y + Bounds.y * scaleY,
                    Mathf.Ceil(Bounds.width * scaleX),
                    Mathf.Ceil(Bounds.height * scaleY));
            }
        }

        internal class LoadResult : IAndroidLogcatTaskResult
        {
            internal string RawLayout { get; }
            internal AndroidScreenRotation Rotation { get; }
            internal Vector2 DisplaySize { get; }
            internal Vector2? OverridenDisplaySize { get; }
            internal string Error { get; }

            internal LoadResult(
                string rawLayout,
                AndroidScreenRotation rotation,
                Vector2 displaySize,
                Vector2? overridenDisplaySize,
                string error = null)
            {
                RawLayout = rawLayout ?? string.Empty;
                Rotation = rotation;
                DisplaySize = displaySize;
                OverridenDisplaySize = overridenDisplaySize;
                Error = error ?? string.Empty;
            }

            internal Vector2 DisplaySizeRotated
            {
                get
                {
                    var baseSize = OverridenDisplaySize ?? DisplaySize;
                    if (Rotation == AndroidScreenRotation.Landscape || Rotation == AndroidScreenRotation.LandscapeReversed)
                        return new Vector2(baseSize.y, baseSize.x);
                    return baseSize;
                }
            }
        }

        private readonly AndroidLogcatRuntimeBase m_Runtime;

        internal event Action<LoadResult> LayoutLoaded;

        internal AndroidLogcatQueryLayout(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        internal void QueryAsync(IAndroidLogcatDevice device, bool synchronous = false)
        {
            if (device == null || device.State != IAndroidLogcatDevice.DeviceState.Connected)
                return;

            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<IAndroidLogcatDevice> { data = device },
                ExecuteQuery,
                res => LayoutLoaded?.Invoke(res as LoadResult),
                synchronous);
        }

        private IAndroidLogcatTaskResult ExecuteQuery(IAndroidLogcatTaskInput input)
        {
            var device = ((AndroidLogcatTaskInput<IAndroidLogcatDevice>)input).data;
            var adb = AndroidBridge.ADB.GetInstance();
            if (adb == null || device == null)
                return new LoadResult(string.Empty, AndroidScreenRotation.Portrait, Vector2.zero, null, "ADB or device unavailable.");

            device.QueryDisplaySize(out var displaySize, out var overridenDisplaySize);

            var rawOutput = adb.Run(
                new[] { "-s", device.Id, "shell", "uiautomator", "dump", "/dev/tty" },
                $"Failed to dump UI layout from '{device.Id}'") ?? string.Empty;

            var xml = ExtractLayoutXmlFromOutput(rawOutput);
            if (string.IsNullOrEmpty(xml))
            {
                // Fallback: dump to /sdcard/window_dump.xml and cat it.
                const string remoteDump = "/sdcard/window_dump.xml";
                adb.Run(new[] { "-s", device.Id, "shell", "uiautomator", "dump", remoteDump }, "Failed to dump UI layout to sdcard");
                var catOutput = adb.Run(new[] { "-s", device.Id, "shell", "cat", remoteDump }, "Failed to read dumped UI layout") ?? string.Empty;
                adb.Run(new[] { "-s", device.Id, "shell", "rm", "-f", remoteDump }, "Failed to remove temporary layout dump");
                xml = ExtractLayoutXmlFromOutput(catOutput);
            }

            if (string.IsNullOrEmpty(xml))
                return new LoadResult(string.Empty, AndroidScreenRotation.Portrait, displaySize, overridenDisplaySize, "Failed to extract UI hierarchy XML.");

            try
            {
                var tempNodes = new List<LayoutNode>();
                ParseNodes(tempNodes, out var rotation, xml);
                return new LoadResult(xml, rotation, displaySize, overridenDisplaySize);
            }
            catch (Exception ex)
            {
                return new LoadResult(xml, AndroidScreenRotation.Portrait, displaySize, overridenDisplaySize, ex.Message);
            }
        }

        internal static string ExtractLayoutXmlFromOutput(string rawOutput)
        {
            if (string.IsNullOrEmpty(rawOutput))
                return string.Empty;

            const string startMarker = "<?xml";
            const string endMarker = "</hierarchy>";

            int startIdx = rawOutput.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
            if (startIdx < 0)
                return string.Empty;

            int endIdx = rawOutput.IndexOf(endMarker, startIdx, StringComparison.OrdinalIgnoreCase);
            if (endIdx < 0 || endIdx < startIdx)
                return string.Empty;

            return rawOutput.Substring(startIdx, (endIdx + endMarker.Length) - startIdx);
        }

        internal static void ParseNodes(List<LayoutNode> nodes, out AndroidScreenRotation rotation, string rawLayout)
        {
            if (nodes == null)
                throw new ArgumentNullException(nameof(nodes));

            nodes.Clear();
            if (string.IsNullOrWhiteSpace(rawLayout))
                throw new ArgumentException("Layout XML is empty.", nameof(rawLayout));

            var doc = new XmlDocument();
            doc.XmlResolver = null;
            using (var sr = new StringReader(rawLayout))
            using (var reader = XmlReader.Create(sr, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            {
                doc.Load(reader);
            }

            var root = doc.DocumentElement;
            if (root == null)
                throw new Exception("Layout XML has no root element.");

            var rotationAttr = root.Attributes?["rotation"];
            if (rotationAttr == null || !int.TryParse(rotationAttr.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rotInt))
                throw new Exception("Layout XML root element is missing required 'rotation' attribute.");

            rotation = (AndroidScreenRotation)rotInt;

            int nextId = 0;
            var rootNode = new LayoutNode(nextId++, root.Name, string.Empty, Rect.zero);
            rootNode.Values["rotation"] = $"{rotation}({(int)rotation})";
            if (root.Attributes != null)
            {
                foreach (XmlAttribute attr in root.Attributes)
                {
                    if (!string.Equals(attr.Name, "rotation", StringComparison.Ordinal))
                        rootNode.Values[attr.Name] = attr.Value;
                }
            }

            ParseChildElements(root, rootNode, ref nextId);
            nodes.Add(rootNode);
        }

        private static void ParseChildElements(XmlElement parentElem, LayoutNode parentNode, ref int nextId)
        {
            for (var child = parentElem.FirstChild; child != null; child = child.NextSibling)
            {
                if (!(child is XmlElement elem))
                    continue;

                var className = elem.GetAttribute("class");
                var resourceId = elem.GetAttribute("resource-id");
                var boundsStr = elem.GetAttribute("bounds");
                var bounds = ParseBounds(boundsStr);

                var node = new LayoutNode(nextId++, className, resourceId, bounds);
                if (elem.Attributes != null)
                {
                    foreach (XmlAttribute attr in elem.Attributes)
                        node.Values[attr.Name] = attr.Value;
                }

                parentNode.Childs.Add(node);
                ParseChildElements(elem, node, ref nextId);
            }
        }

        internal static Rect ParseBounds(string boundsAttr)
        {
            if (string.IsNullOrEmpty(boundsAttr))
                return Rect.zero;

            var match = kBoundsRegex.Match(boundsAttr);
            if (!match.Success)
                return Rect.zero;

            int x1 = int.Parse(match.Groups["x1"].Value, CultureInfo.InvariantCulture);
            int y1 = int.Parse(match.Groups["y1"].Value, CultureInfo.InvariantCulture);
            int x2 = int.Parse(match.Groups["x2"].Value, CultureInfo.InvariantCulture);
            int y2 = int.Parse(match.Groups["y2"].Value, CultureInfo.InvariantCulture);
            return new Rect(x1, y1, x2 - x1, y2 - y1);
        }
    }
}
