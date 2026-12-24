// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEditor.UIElements;
using UnityEngine.Localization.Tables;

namespace UnityEditor.Localization.UI
{
    internal partial class TableEntryReferenceConverter : UxmlAttributeConverter<TableEntryReference>
    {
        public override TableEntryReference FromString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return default;

            if (value.Length > 4 &&
                value.StartsWith("Id(", StringComparison.OrdinalIgnoreCase) &&
                value.EndsWith(")", StringComparison.Ordinal))
            {
                string inner = value.Substring(3, value.Length - 4).Trim();
                if (long.TryParse(inner, out long id))
                    return id;
            }

            return value;
        }

        public override string ToString(TableEntryReference value)
        {
            switch (value.ReferenceType)
            {
                case TableEntryReference.Type.Id:
                    return $"Id({value.KeyId})";
                case TableEntryReference.Type.Name:
                    return value.Key ?? string.Empty;
                default:
                    return string.Empty;
            }
        }
    }
}
