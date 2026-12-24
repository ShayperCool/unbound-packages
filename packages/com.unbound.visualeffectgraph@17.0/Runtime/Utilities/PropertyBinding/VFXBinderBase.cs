namespace UnityEngine.VFX.Utility
{
    [ExecuteAlways]
    [RequireComponent(typeof(VFXPropertyBinder))]
    public abstract class VFXBinderBase : MonoBehaviour
    {
        protected VFXPropertyBinder binder;

        protected virtual void Awake()
        {
            binder = GetComponent<VFXPropertyBinder>();
        }

        protected virtual void OnEnable()
        {
            hideFlags = HideFlags.HideInInspector;
            if (binder == null)
                binder = GetComponent<VFXPropertyBinder>();
            if (binder != null)
                binder.Reload();
        }

        protected virtual void OnDisable()
        {
            if (binder != null)
                binder.Reload();
        }

        protected virtual void OnDestroy()
        {
            if (binder != null)
                binder.Reload();
        }

        public virtual void Reset()
        {
        }

        public abstract bool IsValid(VisualEffect component);

        public abstract void UpdateBinding(VisualEffect component);

        public override string ToString()
        {
            return GetType().Name;
        }
    }
}
