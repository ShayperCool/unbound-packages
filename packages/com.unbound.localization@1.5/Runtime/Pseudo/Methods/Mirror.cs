// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class Mirror : IPseudoLocalizationMethod
    {
        public Mirror() { }

        public void Transform(Message message)
        {
            if (message == null || message.Fragments == null)
                return;

            for (int f = 0; f < message.Fragments.Count; f++)
            {
                if (message.Fragments[f] is not WritableMessageFragment wf)
                    continue;
                int lo = 0;
                int hi = wf.Length - 1;
                while (lo < hi)
                {
                    char tmp = wf[lo];
                    wf[lo] = wf[hi];
                    wf[hi] = tmp;
                    lo++;
                    hi--;
                }
            }
        }
    }
}
