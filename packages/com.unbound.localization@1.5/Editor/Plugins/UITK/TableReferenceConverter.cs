// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEditor.UIElements;
using UnityEngine.Localization.Tables;

namespace UnityEditor.Localization.UI
{
    internal partial class TableReferenceConverter : UxmlAttributeConverter<TableReference>
    {
        public override TableReference FromString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return default;
            return value;
        }

        public override string ToString(TableReference value)
        {
            switch (value.ReferenceType)
            {
                case TableReference.Type.Guid:
                    return "GUID:" + value.TableCollectionNameGuid.ToString("N");
                case TableReference.Type.Name:
                    return value.TableCollectionName ?? string.Empty;
                default:
                    return string.Empty;
            }
        }
    }
}
