// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;

namespace Unity.Advertisement.IosSupport.Editor
{
    internal interface ISkAdNetworkParser
    {
        string GetExtension();
        HashSet<string> ParseSource(string sourceContent);
    }
}
