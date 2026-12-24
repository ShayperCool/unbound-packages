// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;

namespace Unity.AI.Navigation.Editor.Converter
{
    internal abstract class SystemConverter
    {
        public abstract string name { get; }
        public abstract string info { get; }
        public virtual int priority => 0;
        public virtual Type container => typeof(SystemConverterContainer);
        public virtual bool isEnabled => true;

        public virtual void OnInitialize(InitializeConverterContext context, Action callback)
        {
            callback?.Invoke();
        }

        public virtual void OnPreRun() { }
        public abstract void OnRun(ref RunItemContext context);
        public virtual void OnPostRun() { }
        public virtual void OnClicked(int index) { }
    }
}
