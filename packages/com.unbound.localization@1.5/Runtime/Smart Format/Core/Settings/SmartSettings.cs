// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;

namespace UnityEngine.Localization.SmartFormat.Core.Settings
{
    [Serializable]
    public partial class SmartSettings
    {
        [SerializeField]
        private ErrorAction m_FormatErrorAction = ErrorAction.ThrowError;

        [SerializeField]
        private ErrorAction m_ParseErrorAction = ErrorAction.ThrowError;

        [SerializeField]
        private CaseSensitivityType m_CaseSensitivity = CaseSensitivityType.CaseSensitive;

        [SerializeField]
        private bool m_ConvertCharacterStringLiterals = true;

        public ErrorAction FormatErrorAction
        {
            get => m_FormatErrorAction;
            set => m_FormatErrorAction = value;
        }

        public ErrorAction ParseErrorAction
        {
            get => m_ParseErrorAction;
            set => m_ParseErrorAction = value;
        }

        public CaseSensitivityType CaseSensitivity
        {
            get => m_CaseSensitivity;
            set => m_CaseSensitivity = value;
        }

        public bool ConvertCharacterStringLiterals
        {
            get => m_ConvertCharacterStringLiterals;
            set => m_ConvertCharacterStringLiterals = value;
        }

        internal StringComparison GetCaseSensitivityComparison() =>
            m_CaseSensitivity == CaseSensitivityType.CaseInsensitive
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

        internal IEqualityComparer<string> GetCaseSensitivityComparer() =>
            m_CaseSensitivity == CaseSensitivityType.CaseInsensitive
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
    }
}
