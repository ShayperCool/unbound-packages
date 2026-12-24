// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.Pseudo
{
    [Serializable]
    public partial class PseudoLocale : Locale
    {
        [SerializeField]
        [SerializeReference]
        private List<IPseudoLocalizationMethod> m_Methods = new List<IPseudoLocalizationMethod>();

        public List<IPseudoLocalizationMethod> Methods
        {
            get
            {
                if (m_Methods == null)
                    m_Methods = new List<IPseudoLocalizationMethod>();
                return m_Methods;
            }
        }

        public static PseudoLocale CreatePseudoLocale()
        {
            var locale = CreateInstance<PseudoLocale>();
            locale.Identifier = new LocaleIdentifier("en-Pseudo");
            locale.LocaleName = "Pseudo-Locale (en-Pseudo)";
            locale.name = locale.LocaleName;
            locale.m_Methods = new List<IPseudoLocalizationMethod>
            {
                new PreserveTags(),
                new Accenter(),
                new Encapsulator()
            };
            return locale;
        }

        public virtual string GetPseudoString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input ?? string.Empty;

            if (m_Methods == null || m_Methods.Count == 0)
                return input;

            var msg = new Message();
            msg.Initialize(input);
            for (int i = 0; i < m_Methods.Count; i++)
            {
                m_Methods[i]?.Transform(msg);
            }
            return msg.ToString();
        }

        public override string ToString() => LocaleName;
    }
}
