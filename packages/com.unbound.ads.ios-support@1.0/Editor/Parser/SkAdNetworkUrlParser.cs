// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkUrlParser : ISkAdNetworkParser
    {
        private readonly SkAdNetworkXmlParser m_XmlParser;
        private readonly SkAdNetworkJsonParser m_JsonParser;

        public SkAdNetworkUrlParser()
            : this(new SkAdNetworkXmlParser(), new SkAdNetworkJsonParser())
        {
        }

        internal SkAdNetworkUrlParser(SkAdNetworkXmlParser xmlParser, SkAdNetworkJsonParser jsonParser)
        {
            m_XmlParser = xmlParser ?? new SkAdNetworkXmlParser();
            m_JsonParser = jsonParser ?? new SkAdNetworkJsonParser();
        }

        public string GetExtension()
        {
            return SkAdNetworkFileExtension.NONE;
        }

        public HashSet<string> ParseSource(string sourceContent)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(sourceContent))
            {
                return ids;
            }

            string[] lines = sourceContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                if (!Uri.IsWellFormedUriString(line, UriKind.Absolute) ||
                    !Uri.TryCreate(line, UriKind.Absolute, out Uri uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    continue;
                }

                try
                {
                    var remoteSource = new SkAdNetworkRemoteSource(uri);
                    string ext = remoteSource.GetExtension();
                    ISkAdNetworkParser parser;
                    if (string.Equals(ext, SkAdNetworkFileExtension.XML, StringComparison.OrdinalIgnoreCase))
                    {
                        parser = m_XmlParser;
                    }
                    else if (string.Equals(ext, SkAdNetworkFileExtension.JSON, StringComparison.OrdinalIgnoreCase))
                    {
                        parser = m_JsonParser;
                    }
                    else
                    {
                        Debug.LogWarning($"[com.unbound.ads.ios-support] Unsupported SKAdNetworks URL extension '{ext}' for '{line}'.");
                        continue;
                    }

                    string content = remoteSource.ReadContent();
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        HashSet<string> remoteIds = parser.ParseSource(content);
                        foreach (string id in remoteIds)
                        {
                            ids.Add(id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to process remote SKAdNetworks URL '{line}': {ex.Message}");
                }
            }

            return ids;
        }
    }
}
