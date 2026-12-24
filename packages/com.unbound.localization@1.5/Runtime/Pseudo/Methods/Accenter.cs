// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class Accenter : CharacterSubstitutor
    {
        public Accenter()
        {
            Method = SubstitutionMethod.Map;
        }

        public void AddDefaults()
        {
            Method = SubstitutionMethod.Map;
            var map = ReplacementMap;
            const string src = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string dst = "àɓçďéƒĝĥîĵķĺɱñøþqŕšţûṽŵẋýžÀƁÇĎÉƑĜĤÎĴĶĹṀÑØÞQŔŠŢÛṼŴẊÝŽ";
            for (int i = 0; i < src.Length; i++)
                map[src[i]] = dst[i];
        }
    }
}
