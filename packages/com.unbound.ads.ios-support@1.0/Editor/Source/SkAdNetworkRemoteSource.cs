// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.IO;
using System.Net.Http;
using UnityEngine;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal class SkAdNetworkRemoteSource : ISkAdNetworkSource
    {
        private static readonly HttpClient s_HttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        private readonly Uri m_Uri;
        private readonly string m_Extension;

        public SkAdNetworkRemoteSource(Uri uri)
        {
            m_Uri = uri;
            string rawExt = uri != null ? Path.GetExtension(uri.AbsolutePath) : string.Empty;
            m_Extension = string.IsNullOrEmpty(rawExt)
                ? SkAdNetworkFileExtension.NONE
                : rawExt.TrimStart('.').ToLowerInvariant();
        }

        public string GetExtension()
        {
            return m_Extension;
        }

        public string ReadContent()
        {
            if (m_Uri == null)
            {
                return null;
            }

            try
            {
                using (HttpResponseMessage response = s_HttpClient.GetAsync(m_Uri).GetAwaiter().GetResult())
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        Debug.LogWarning(
                            $"[com.unbound.ads.ios-support] Remote SKAdNetworks request to '{m_Uri}' returned HTTP {(int)response.StatusCode}.");
                        return null;
                    }

                    return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[com.unbound.ads.ios-support] Failed to fetch remote SKAdNetworks list '{m_Uri}': {ex.Message}");
                return null;
            }
        }
    }
}
