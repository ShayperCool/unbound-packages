// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEngine;

namespace Cinemachine
{
    public interface ISignalSource6D
    {
        float SignalDuration { get; }
        void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot);
    }

    [DocumentationSorting(DocumentationSortingAttribute.Level.API)]
    public abstract class SignalSourceAsset : ScriptableObject, ISignalSource6D
    {
        public abstract float SignalDuration { get; }
        public abstract void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot);
    }
}
