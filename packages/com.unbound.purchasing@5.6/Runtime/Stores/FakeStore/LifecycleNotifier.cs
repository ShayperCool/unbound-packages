// Clean-room Unbound implementation of LifecycleNotifier (MIT License)

using System;
using UnityEngine;

namespace UnityEngine.Purchasing
{
    internal class LifecycleNotifier : MonoBehaviour
    {
        [NonSerialized]
        public Action OnDestroyCallback;

        private void OnDestroy()
        {
            OnDestroyCallback?.Invoke();
        }
    }
}
