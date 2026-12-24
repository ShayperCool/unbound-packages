// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace Unity.Advertisement.IosSupport.Editor
{
    internal interface ISkAdNetworkSource
    {
        string GetExtension();
        string ReadContent();
    }
}
