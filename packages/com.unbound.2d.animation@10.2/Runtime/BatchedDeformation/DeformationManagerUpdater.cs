using System;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    [ExecuteInEditMode]
    [DefaultExecutionOrder(UpdateOrder.deformationManagerUpdateOrder)]
    internal class DeformationManagerUpdater : MonoBehaviour
    {
        public Action<GameObject> onDestroyingComponent;

        private void LateUpdate()
        {
            if (DeformationManager.hasInstance)
                DeformationManager.instance.Update();
        }

        private void OnDestroy()
        {
            onDestroyingComponent?.Invoke(gameObject);
        }
    }
}
