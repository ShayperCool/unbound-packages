using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal abstract class RectSelector<T> : ISelector<T>
    {
        public Rect guiRect { get; set; }
        public abstract bool Select(T element);
    }
}
