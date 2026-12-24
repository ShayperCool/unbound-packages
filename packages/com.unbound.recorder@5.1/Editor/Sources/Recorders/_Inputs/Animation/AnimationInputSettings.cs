// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    [DisplayName("Animation")]
    [Serializable]
    public class AnimationInputSettings : RecorderInputSettings
    {
        public enum CurveSimplificationOptions
        {
            Lossy = 0,
            Lossless = 1,
            Disabled = 2
        }

        [SerializeField]
        private string m_BindingId;

        [SerializeField]
        private bool recursive = true;

        [SerializeField]
        private bool clampedTangents = true;

        [SerializeField]
        private CurveSimplificationOptions simplifyCurves = CurveSimplificationOptions.Lossy;

        [SerializeField]
        internal List<string> bindingTypeNames = new List<string>();

        public AnimationInputSettings()
        {
        }

        protected internal override Type InputType => typeof(AnimationInput);

        public GameObject gameObject
        {
            get
            {
                if (string.IsNullOrEmpty(m_BindingId))
                    return null;
                return BindingManager.Get(m_BindingId) as GameObject;
            }
            set
            {
                if (value == null)
                {
                    if (!string.IsNullOrEmpty(m_BindingId))
                        BindingManager.Set(m_BindingId, null);
                    return;
                }

                if (string.IsNullOrEmpty(m_BindingId))
                    m_BindingId = Guid.NewGuid().ToString("N");

                BindingManager.Set(m_BindingId, value);
            }
        }

        public bool Recursive
        {
            get => recursive;
            set => recursive = value;
        }

        public bool ClampedTangents
        {
            get => clampedTangents;
            set => clampedTangents = value;
        }

        public CurveSimplificationOptions SimplyCurves
        {
            get => simplifyCurves;
            set => simplifyCurves = value;
        }

        public void AddComponentToRecord(Type componentType)
        {
            if (componentType == null || !typeof(UnityEngine.Component).IsAssignableFrom(componentType))
                return;

            if (bindingTypeNames == null)
                bindingTypeNames = new List<string>();

            string aqn = componentType.AssemblyQualifiedName;
            if (!string.IsNullOrEmpty(aqn) && !bindingTypeNames.Contains(aqn))
                bindingTypeNames.Add(aqn);
        }

        public void DuplicateExposedReference()
        {
            if (string.IsNullOrEmpty(m_BindingId))
                return;

            string oldId = m_BindingId;
            m_BindingId = Guid.NewGuid().ToString("N");
            BindingManager.Duplicate(oldId, m_BindingId);
        }

        public void ClearExposedReference()
        {
            // Intentionally preserves existing bound reference per Unity 5.1.7 contract;
            // callers assign gameObject = null to clear the bound target.
        }

        internal List<Type> ResolveBindingTypes()
        {
            var result = new List<Type>();
            if (bindingTypeNames == null)
                return result;

            for (int i = 0; i < bindingTypeNames.Count; i++)
            {
                string name = bindingTypeNames[i];
                if (string.IsNullOrEmpty(name))
                    continue;
                var type = Type.GetType(name, throwOnError: false);
                if (type != null && typeof(UnityEngine.Component).IsAssignableFrom(type))
                    result.Add(type);
            }
            return result;
        }

        protected internal override void CheckForErrors(List<string> errors)
        {
            base.CheckForErrors(errors);
            if (errors == null)
                return;

            if (gameObject == null)
                errors.Add("AnimationInputSettings requires a valid target GameObject.");

            if (bindingTypeNames == null || bindingTypeNames.Count == 0)
                errors.Add("AnimationInputSettings requires at least one component type to record.");
        }
    }
}
