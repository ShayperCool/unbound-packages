// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkParser
    {
        private readonly Dictionary<string, ISkAdNetworkParser> m_Parsers;

        public SkAdNetworkParser()
        {
            var xmlParser = new SkAdNetworkXmlParser();
            var jsonParser = new SkAdNetworkJsonParser();
            var urlParser = new SkAdNetworkUrlParser(xmlParser, jsonParser);

            m_Parsers = new Dictionary<string, ISkAdNetworkParser>(StringComparer.OrdinalIgnoreCase)
            {
                [xmlParser.GetExtension()] = xmlParser,
                [jsonParser.GetExtension()] = jsonParser,
                [urlParser.GetExtension()] = urlParser
            };
        }

        public HashSet<string> Parse(ISkAdNetworkSource source)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (source == null)
            {
                return ids;
            }

            string ext = source.GetExtension() ?? SkAdNetworkFileExtension.NONE;
            if (!m_Parsers.TryGetValue(ext, out ISkAdNetworkParser parser))
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Unsupported SKAdNetworks source extension '{ext}'.");
                return ids;
            }

            try
            {
                string content = source.ReadContent();
                if (!string.IsNullOrWhiteSpace(content))
                {
                    return parser.ParseSource(content);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to parse SKAdNetworks source: {ex.Message}");
            }

            return ids;
        }
    }
}
