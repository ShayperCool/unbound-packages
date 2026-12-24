// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.PropertyVariants.TrackedProperties;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public abstract partial class JsonSerializerTrackedObject : TrackedObject
    {
        public enum ApplyChangesMethod
        {
            Partial = 0,
            Full = 1,
        }

        [SerializeField]
        private ApplyChangesMethod m_UpdateType = ApplyChangesMethod.Partial;

        public ApplyChangesMethod UpdateType
        {
            get => m_UpdateType;
            set => m_UpdateType = value;
        }

        public override void AddTrackedProperty(ITrackedProperty trackedProperty)
        {
            base.AddTrackedProperty(trackedProperty);
        }

        public override AsyncOperationHandle ApplyLocale(Locale variantLocale, Locale defaultLocale)
        {
            if (Target == null || variantLocale == null)
                return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);

            var locId = variantLocale.Identifier;
            var fbId = defaultLocale != null ? defaultLocale.Identifier : default;
            var props = TrackedProperties;
            var targetType = Target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            List<AsyncOperationHandle> pending = null;

            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null || string.IsNullOrEmpty(p.PropertyPath))
                    continue;

                if (p is LocalizedStringProperty lsp && lsp.LocalizedString != null && !lsp.LocalizedString.IsEmpty)
                {
                    var ls = lsp.LocalizedString;
                    var db = LocalizationSettings.StringDatabase;
                    IVariableGroup locals = ls.Count > 0 ? ls : null;
                    Locale effectiveLocale = ls.LocaleOverride ?? variantLocale;
                    string val = db.GetLocalizedStringInternal(
                        ls.TableReference, ls.TableEntryReference, ls.Arguments, effectiveLocale, ls.FallbackState, locals);
                    if (string.IsNullOrEmpty(val) && ls.LocaleOverride == null && defaultLocale != null && !ReferenceEquals(defaultLocale, variantLocale))
                    {
                        val = db.GetLocalizedStringInternal(
                            ls.TableReference, ls.TableEntryReference, ls.Arguments, defaultLocale, ls.FallbackState, locals);
                    }
                    SetMemberValue(Target, targetType, p.PropertyPath, val, flags);
                }
                else if (p is LocalizedAssetProperty lap && lap.LocalizedObject != null && !lap.LocalizedObject.IsEmpty)
                {
                    var locAsset = lap.LocalizedObject;
                    Locale effectiveLocale = locAsset.LocaleOverride ?? variantLocale;
                    var op = LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<Object>(
                        locAsset.TableReference, locAsset.TableEntryReference, effectiveLocale, locAsset.FallbackState);
                    if (op.IsDone)
                    {
                        if (op.Status == AsyncOperationStatus.Succeeded)
                            SetMemberValue(Target, targetType, p.PropertyPath, op.Result, flags);
                    }
                    else
                    {
                        string path = p.PropertyPath;
                        var capturedTarget = Target;
                        op.Completed += h =>
                        {
                            if (capturedTarget != null && h.Status == AsyncOperationStatus.Succeeded)
                            {
                                SetMemberValue(capturedTarget, targetType, path, h.Result, flags);
                                PostApplyTrackedProperties();
                            }
                        };
                        if (pending == null)
                            pending = new List<AsyncOperationHandle>();
                        pending.Add(op);
                    }
                }
                else if (p is UnityObjectProperty uop && uop.GetValue(locId, fbId, out var objVal))
                {
                    SetMemberValue(Target, targetType, p.PropertyPath, objVal, flags);
                }
                else if (p is IStringProperty sp)
                {
                    string strVal = sp.GetValueAsString(locId, fbId);
                    if (strVal != null)
                        SetMemberValueFromString(Target, targetType, p.PropertyPath, strVal, flags);
                }
            }

            PostApplyTrackedProperties();
            if (pending != null && pending.Count > 0)
            {
                if (pending.Count == 1)
                    return pending[0];
                return Addressables.ResourceManager.CreateGenericGroupOperation(pending);
            }
            return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
        }

        private static FieldInfo FindField(Type targetType, string path, BindingFlags flags)
        {
            for (var t = targetType; t != null; t = t.BaseType)
            {
                var field = t.GetField(path, flags);
                if (field != null)
                    return field;
            }
            return null;
        }

        private static PropertyInfo FindProperty(Type targetType, string path, BindingFlags flags)
        {
            for (var t = targetType; t != null; t = t.BaseType)
            {
                var prop = t.GetProperty(path, flags);
                if (prop != null)
                    return prop;
            }
            return null;
        }

        private static void SetMemberValue(object target, Type targetType, string path, object value, BindingFlags flags)
        {
            var field = FindField(targetType, path, flags);
            if (field != null && (value == null || field.FieldType.IsInstanceOfType(value)))
            {
                field.SetValue(target, value);
                return;
            }
            var prop = FindProperty(targetType, path, flags);
            if (prop != null && prop.CanWrite && (value == null || prop.PropertyType.IsInstanceOfType(value)))
            {
                prop.SetValue(target, value);
            }
        }

        private static void SetMemberValueFromString(object target, Type targetType, string path, string value, BindingFlags flags)
        {
            var field = FindField(targetType, path, flags);
            if (field != null)
            {
                if (TryConvert(value, field.FieldType, out var converted))
                    field.SetValue(target, converted);
                return;
            }
            var prop = FindProperty(targetType, path, flags);
            if (prop != null && prop.CanWrite && TryConvert(value, prop.PropertyType, out var convertedProp))
            {
                prop.SetValue(target, convertedProp);
            }
        }

        private static bool TryConvert(string value, Type targetType, out object result)
        {
            if (targetType == typeof(string))
            {
                result = value;
                return true;
            }
            if (targetType.IsEnum)
            {
                try
                {
                    result = Enum.Parse(targetType, value);
                    return true;
                }
                catch
                {
                    result = null;
                    return false;
                }
            }
            try
            {
                result = Convert.ChangeType(value, targetType, System.Globalization.CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                result = null;
                return false;
            }
        }
    }
}
