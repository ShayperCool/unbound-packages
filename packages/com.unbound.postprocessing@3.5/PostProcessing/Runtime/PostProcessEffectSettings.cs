using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    public class PostProcessEffectSettings : ScriptableObject
    {
        public bool active = true;
        public BoolParameter enabled = new BoolParameter { overrideState = true, value = false };

        internal ReadOnlyCollection<ParameterOverride> parameters;

        void OnEnable()
        {
            var type = GetType();
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var list = new List<ParameterOverride>();
            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                if (field.FieldType.IsSubclassOf(typeof(ParameterOverride)))
                {
                    var param = (ParameterOverride)field.GetValue(this);
                    if (param != null)
                        list.Add(param);
                }
            }
            parameters = list.AsReadOnly();
            for (int i = 0; i < list.Count; i++)
                list[i].OnEnable();
        }

        void OnDisable()
        {
            if (parameters == null)
                return;
            for (int i = 0; i < parameters.Count; i++)
                parameters[i].OnDisable();
        }

        public void SetAllOverridesTo(bool state, bool excludeEnabled = true)
        {
            if (parameters == null)
                OnEnable();

            for (int i = 0; i < parameters.Count; i++)
            {
                var prop = parameters[i];
                if (excludeEnabled && ReferenceEquals(prop, enabled))
                    continue;
                prop.overrideState = state;
            }
        }

        public virtual bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value;
        }

        public int GetHash()
        {
            if (parameters == null)
                OnEnable();

            unchecked
            {
                int hash = 17;
                for (int i = 0; i < parameters.Count; i++)
                    hash = hash * 23 + parameters[i].GetHash();
                return hash;
            }
        }
    }
}
