namespace UnityEngine.VFX.Utility
{
    internal class VFXVisibilityEventBinder : VFXEventBinderBase
    {
        public enum Activation
        {
            OnBecameVisible,
            OnBecameInvisible
        }

        public Activation activation = Activation.OnBecameVisible;

        protected override void SetEventAttribute(object[] parameters)
        {
        }

        private void OnBecameVisible()
        {
            if (activation == Activation.OnBecameVisible)
                SendEventToVisualEffectNoArgs();
        }

        private void OnBecameInvisible()
        {
            if (activation == Activation.OnBecameInvisible)
                SendEventToVisualEffectNoArgs();
        }
    }
}
