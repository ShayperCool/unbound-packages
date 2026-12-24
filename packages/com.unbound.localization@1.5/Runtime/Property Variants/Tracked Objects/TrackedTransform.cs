// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.PropertyVariants.TrackedProperties;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UnityEngine.Localization.PropertyVariants.TrackedObjects
{
    [Serializable]
    public partial class TrackedTransform : TrackedObject
    {
        [NonSerialized]
        private Dictionary<string, Action<float>> m_Handlers;

        public TrackedTransform() { }

        protected virtual void AddPropertyHandlers(Dictionary<string, Action<float>> handlers)
        {
            if (handlers == null)
                return;
            handlers["m_LocalPosition.x"] = v => { if (Target is Transform t) { var p = t.localPosition; p.x = v; t.localPosition = p; } };
            handlers["m_LocalPosition.y"] = v => { if (Target is Transform t) { var p = t.localPosition; p.y = v; t.localPosition = p; } };
            handlers["m_LocalPosition.z"] = v => { if (Target is Transform t) { var p = t.localPosition; p.z = v; t.localPosition = p; } };
            handlers["m_LocalScale.x"] = v => { if (Target is Transform t) { var s = t.localScale; s.x = v; t.localScale = s; } };
            handlers["m_LocalScale.y"] = v => { if (Target is Transform t) { var s = t.localScale; s.y = v; t.localScale = s; } };
            handlers["m_LocalScale.z"] = v => { if (Target is Transform t) { var s = t.localScale; s.z = v; t.localScale = s; } };
            handlers["m_LocalRotation.x"] = v => { if (Target is Transform t) { var r = t.localRotation; r.x = v; t.localRotation = r; } };
            handlers["m_LocalRotation.y"] = v => { if (Target is Transform t) { var r = t.localRotation; r.y = v; t.localRotation = r; } };
            handlers["m_LocalRotation.z"] = v => { if (Target is Transform t) { var r = t.localRotation; r.z = v; t.localRotation = r; } };
            handlers["m_LocalRotation.w"] = v => { if (Target is Transform t) { var r = t.localRotation; r.w = v; t.localRotation = r; } };
        }

        private Dictionary<string, Action<float>> EnsureHandlers()
        {
            if (m_Handlers == null)
            {
                m_Handlers = new Dictionary<string, Action<float>>(StringComparer.Ordinal);
                AddPropertyHandlers(m_Handlers);
            }
            return m_Handlers;
        }

        public override bool CanTrackProperty(string propertyPath)
        {
            return !string.IsNullOrEmpty(propertyPath) && EnsureHandlers().ContainsKey(propertyPath);
        }

        public override AsyncOperationHandle ApplyLocale(Locale variantLocale, Locale defaultLocale)
        {
            if (Target == null || variantLocale == null)
                return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);

            var handlers = EnsureHandlers();
            var locId = variantLocale.Identifier;
            var fbId = defaultLocale != null ? defaultLocale.Identifier : default;
            var props = TrackedProperties;
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i] is ITrackedPropertyValue<float> fp &&
                    handlers.TryGetValue(fp.PropertyPath, out var handler) &&
                    fp.GetValue(locId, fbId, out float val))
                {
                    handler(val);
                }
            }
            PostApplyTrackedProperties();
            return Addressables.ResourceManager.CreateCompletedOperation<object>(null, null);
        }
    }
}
