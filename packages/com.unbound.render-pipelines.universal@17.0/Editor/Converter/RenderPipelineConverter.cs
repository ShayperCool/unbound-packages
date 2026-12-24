using System;

namespace UnityEditor.Rendering.Universal
{
    public abstract class RenderPipelineConverter
    {
        public abstract string name { get; }
        public abstract string info { get; }
        public virtual int priority => 0;
        public virtual Type container => typeof(BuiltInToURPConverterContainer);
        public virtual bool needsIndexing => false;
        public virtual bool isEnabled => true;
        public virtual string isDisabledMessage => string.Empty;

        public virtual void OnInitialize(InitializeConverterContext context, Action callback)
        {
            callback?.Invoke();
        }

        public virtual void OnPreRun() { }
        public virtual void OnRun(ref RunItemContext context) { }
        public virtual void OnPostRun() { }
        public virtual void OnClicked(int index) { }
        public virtual void OnEnable() { }
        public virtual void OnDisable() { }
    }
}
