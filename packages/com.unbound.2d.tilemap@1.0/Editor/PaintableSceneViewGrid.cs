#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal class PaintableSceneViewGrid : PaintableGrid
    {
        [NonSerialized]
        public Action<GameObject> onEdited;

        internal void NotifyEdited(GameObject target)
        {
            onEdited?.Invoke(target);
        }
    }
}
#endif
