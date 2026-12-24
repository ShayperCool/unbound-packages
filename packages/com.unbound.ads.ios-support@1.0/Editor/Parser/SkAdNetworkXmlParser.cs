// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkXmlParser : ISkAdNetworkParser
    {
        private const string SkAdNetworkIdentifierKey = "SKAdNetworkIdentifier";

        public string GetExtension()
        {
            return SkAdNetworkFileExtension.XML;
        }

        public HashSet<string> ParseSource(string sourceContent)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(sourceContent))
            {
                return ids;
            }

            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    XmlResolver = null,
                    IgnoreComments = true,
                    IgnoreWhitespace = true
                };

                var document = new XmlDocument { XmlResolver = null };
                using (var stringReader = new StringReader(sourceContent))
                using (var xmlReader = XmlReader.Create(stringReader, settings))
                {
                    document.Load(xmlReader);
                }

                XmlNodeList keyNodes = document.GetElementsByTagName("key");
                for (int i = 0; i < keyNodes.Count; i++)
                {
                    XmlNode keyNode = keyNodes[i];
                    if (keyNode == null || !string.Equals(keyNode.InnerText, SkAdNetworkIdentifierKey, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    XmlNode sibling = keyNode.NextSibling;
                    while (sibling != null && sibling.NodeType != XmlNodeType.Element)
                    {
                        sibling = sibling.NextSibling;
                    }

                    if (sibling != null &&
                        string.Equals(sibling.Name, "string", StringComparison.Ordinal) &&
                        !string.IsNullOrWhiteSpace(sibling.InnerText))
                    {
                        ids.Add(sibling.InnerText.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to parse SKAdNetworks XML source: {ex.Message}");
                ids.Clear();
            }

            return ids;
        }
    }
}
