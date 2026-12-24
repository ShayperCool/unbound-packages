#if VFX_HAS_PHYSICS
namespace UnityEngine.VFX.Utility
{
    internal class VFXMouseEventBinder : VFXEventBinderBase
    {
        public enum Activation
        {
            OnMouseDown,
            OnMouseUp,
            OnMouseEnter,
            OnMouseExit,
            OnMouseOver,
            OnMouseDrag,
            OnMouseUpAsButton
        }

        public Activation activation = Activation.OnMouseDown;
        public bool RaycastMousePosition = false;

        private static readonly int s_PositionId = Shader.PropertyToID("position");

        protected override void SetEventAttribute(object[] parameters)
        {
            if (eventAttribute != null && parameters != null && parameters.Length > 0 && parameters[0] is Vector3 pos)
                eventAttribute.SetVector3(s_PositionId, pos);
        }

        private void TrySend(Activation current)
        {
            if (activation != current)
                return;
            if (RaycastMousePosition && Camera.main != null)
            {
                bool hasMouse = false;
                Vector2 screenPos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM && VFX_HAS_INPUT_SYSTEM_PACKAGE
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null)
                {
                    screenPos = mouse.position.ReadValue();
                    hasMouse = true;
                }
#elif ENABLE_LEGACY_INPUT_MANAGER
                screenPos = Input.mousePosition;
                hasMouse = true;
#endif
                if (hasMouse && Physics.Raycast(Camera.main.ScreenPointToRay(screenPos), out var hit))
                {
                    if (EnsureEventAttribute())
                    {
                        eventAttribute.SetVector3(s_PositionId, hit.point);
                        DispatchCachedEvent();
                    }
                    return;
                }
            }
            SendEventToVisualEffectNoArgs();
        }

        private void OnMouseDown() => TrySend(Activation.OnMouseDown);
        private void OnMouseUp() => TrySend(Activation.OnMouseUp);
        private void OnMouseEnter() => TrySend(Activation.OnMouseEnter);
        private void OnMouseExit() => TrySend(Activation.OnMouseExit);
        private void OnMouseOver() => TrySend(Activation.OnMouseOver);
        private void OnMouseDrag() => TrySend(Activation.OnMouseDrag);
        private void OnMouseUpAsButton() => TrySend(Activation.OnMouseUpAsButton);
    }
}
#endif
