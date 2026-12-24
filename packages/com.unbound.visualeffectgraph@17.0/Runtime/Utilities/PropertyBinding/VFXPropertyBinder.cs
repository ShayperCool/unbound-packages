using System;
using System.Collections.Generic;

namespace UnityEngine.VFX.Utility
{
    [RequireComponent(typeof(VisualEffect))]
    [DefaultExecutionOrder(1)]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public class VFXPropertyBinder : MonoBehaviour
    {
        [SerializeField]
        protected bool m_ExecuteInEditor = true;

        public List<VFXBinderBase> m_Bindings = new List<VFXBinderBase>();

        [SerializeField]
        protected VisualEffect m_VisualEffect;

        private void OnEnable()
        {
            Reload();
        }

        private void OnValidate()
        {
            Reload();
        }

        internal void Reload()
        {
            m_VisualEffect = GetComponent<VisualEffect>();
            if (m_Bindings == null)
                m_Bindings = new List<VFXBinderBase>();
            else
                m_Bindings.Clear();
            GetComponents(m_Bindings);
        }

        private void Reset()
        {
            Reload();
            ClearPropertyBinders();
        }

        private void LateUpdate()
        {
            if (!m_ExecuteInEditor && Application.isEditor && !Application.isPlaying)
                return;

            if (m_VisualEffect == null)
                return;

            if (m_Bindings == null)
                return;

            for (int i = 0; i < m_Bindings.Count; i++)
            {
                var binding = m_Bindings[i];
                if (binding == null)
                {
                    Debug.LogWarning($"Property binder at index {i} of GameObject {gameObject.name} is null or missing");
                    continue;
                }

                if (!binding.enabled)
                    continue;

                if (binding.IsValid(m_VisualEffect))
                    binding.UpdateBinding(m_VisualEffect);
            }
        }

        public T AddPropertyBinder<T>() where T : VFXBinderBase
        {
            var added = gameObject.AddComponent<T>();
            if (added != null && m_Bindings != null && !m_Bindings.Contains(added))
                m_Bindings.Add(added);
            return added;
        }

        [Obsolete("Use AddPropertyBinder<T>() instead")]
        public T AddParameterBinder<T>() where T : VFXBinderBase
        {
            return AddPropertyBinder<T>();
        }

        public void ClearPropertyBinders()
        {
            var all = GetComponents<VFXBinderBase>();
            if (m_Bindings != null)
                m_Bindings.Clear();
            for (int i = 0; i < all.Length; i++)
                DestroyBinder(all[i]);
        }

        [Obsolete("Please use ClearPropertyBinders() instead")]
        public void ClearParameterBinders()
        {
            ClearPropertyBinders();
        }

        public void RemovePropertyBinder(VFXBinderBase binder)
        {
            if (binder == null || binder.gameObject != gameObject)
                return;
            if (m_Bindings != null)
                m_Bindings.Remove(binder);
            DestroyBinder(binder);
        }

        [Obsolete("Please use RemovePropertyBinder() instead")]
        public void RemoveParameterBinder(VFXBinderBase binder)
        {
            RemovePropertyBinder(binder);
        }

        public void RemovePropertyBinders<T>() where T : VFXBinderBase
        {
            var all = GetComponents<VFXBinderBase>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is T)
                {
                    if (m_Bindings != null)
                        m_Bindings.Remove(all[i]);
                    DestroyBinder(all[i]);
                }
            }
        }

        [Obsolete("Please use RemovePropertyBinders<T>() instead")]
        public void RemoveParameterBinders<T>() where T : VFXBinderBase
        {
            RemovePropertyBinders<T>();
        }

        public IEnumerable<T> GetPropertyBinders<T>() where T : VFXBinderBase
        {
            if (m_Bindings == null)
                yield break;

            for (int i = 0; i < m_Bindings.Count; i++)
            {
                if (m_Bindings[i] is T typed && typed != null)
                    yield return typed;
            }
        }

        [Obsolete("Please use GetPropertyBinders<T>() instead")]
        public IEnumerable<T> GetParameterBinders<T>() where T : VFXBinderBase
        {
            return GetPropertyBinders<T>();
        }

        private static void DestroyBinder(VFXBinderBase binder)
        {
            if (binder == null)
                return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.Undo.DestroyObjectImmediate(binder);
            else
                Destroy(binder);
#else
            Destroy(binder);
#endif
        }
    }
}
