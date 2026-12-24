// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class DefaultSource : ISource
    {
        public DefaultSource(SmartFormatter formatter) { }

        public bool TryEvaluateSelector(ISelectorInfo selectorInfo)
        {
            string selector = selectorInfo.SelectorText;
            var args = selectorInfo.FormatDetails?.OriginalArgs;

            if (selectorInfo.SelectorIndex == 0 && args != null && int.TryParse(selector, out int argIndex))
            {
                if (argIndex >= 0 && argIndex < args.Count)
                {
                    selectorInfo.Result = args[argIndex];
                    return true;
                }
            }
            return false;
        }
    }
}
