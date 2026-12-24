// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Runtime.CompilerServices;
using UnityEngine.Localization.SmartFormat.Core.Extensions;

namespace UnityEngine.Localization.SmartFormat.Extensions
{
    [Serializable]
    public partial class ValueTupleSource : ISource
    {
        public ValueTupleSource(SmartFormatter formatter) { }

        public bool TryEvaluateSelector(ISelectorInfo selectorInfo)
        {
            if (selectorInfo.CurrentValue is ITuple tuple &&
                int.TryParse(selectorInfo.SelectorText, out int idx) &&
                idx >= 0 && idx < tuple.Length)
            {
                selectorInfo.Result = tuple[idx];
                return true;
            }
            return false;
        }
    }
}
