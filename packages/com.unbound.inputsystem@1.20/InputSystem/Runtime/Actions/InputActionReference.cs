// Clean-room Unbound Input System implementation.
using System;

namespace UnityEngine.InputSystem
{
    public unsafe partial class InputActionReference : ScriptableObject
    {
        [SerializeField] internal InputActionAsset m_Asset;
        [SerializeField] internal string m_ActionId;

        [NonSerialized] private InputAction m_Action;

        public InputActionAsset asset => m_Asset;

        public InputAction action
        {
            get
            {
                if (m_Action == null)
                {
                    if (m_Asset == null)
                        return null;
                    if (!string.IsNullOrEmpty(m_ActionId))
                        m_Action = m_Asset.FindAction(m_ActionId);
                    if (m_Action == null && !string.IsNullOrEmpty(name))
                        m_Action = m_Asset.FindAction(name);
                }
                return m_Action;
            }
        }

        public InputActionReference() { }

        public void Set(InputAction action)
        {
            if (action == null)
            {
                m_Asset = null;
                m_ActionId = null;
                m_Action = null;
                return;
            }
            var map = action.actionMap;
            if (map == null || map.asset == null)
                throw new InvalidOperationException($"Action '{action}' must belong to an InputActionAsset to create an InputActionReference.");
            m_Asset = map.asset;
            m_ActionId = action.id.ToString();
            m_Action = action;
            name = $"{map.name}/{action.name}";
        }

        public void Set(InputActionAsset asset, string mapName, string actionName)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            var act = asset.FindAction($"{mapName}/{actionName}", throwIfNotFound: true);
            Set(act);
        }

        public static InputActionReference Create(InputAction action)
        {
            if (action == null) return null;
            var reference = CreateInstance<InputActionReference>();
            reference.Set(action);
            return reference;
        }

        public InputAction ToInputAction() => action;

        public static implicit operator InputAction(InputActionReference reference) => reference?.action;

        public override string ToString()
        {
            var act = action;
            return act != null ? $"{m_Asset?.name}:{act.actionMap?.name}/{act.name}" : name;
        }
    }
}
