using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    [Serializable]
    internal struct SelectableSplineElement : IEquatable<SelectableSplineElement>
    {
        public UnityEngine.Object target;
        public int targetIndex;
        public int knotIndex;
        public int tangentIndex;

        public SelectableSplineElement(ISelectableElement element)
        {
            target = element.SplineInfo.Object;
            targetIndex = element.SplineInfo.Index;
            knotIndex = element.KnotIndex;
            tangentIndex = element is SelectableTangent st ? st.TangentIndex : -1;
        }

        public ISelectableElement ToSelectableElement()
        {
            if (target is ISplineContainer container)
            {
                var info = new SplineInfo(container, targetIndex);
                if (tangentIndex >= 0)
                    return new SelectableTangent(info, knotIndex, tangentIndex);
                return new SelectableKnot(info, knotIndex);
            }
            return null;
        }

        public bool Equals(SelectableSplineElement other)
        {
            return target == other.target
                && targetIndex == other.targetIndex
                && knotIndex == other.knotIndex
                && tangentIndex == other.tangentIndex;
        }

        public override bool Equals(object obj) => obj is SelectableSplineElement other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = target != null ? target.GetHashCode() : 0;
                hash = (hash * 397) ^ targetIndex;
                hash = (hash * 397) ^ knotIndex;
                hash = (hash * 397) ^ tangentIndex;
                return hash;
            }
        }
    }

    internal sealed class SelectionContext : ScriptableSingleton<SelectionContext>
    {
        public List<SelectableSplineElement> selection = new List<SelectableSplineElement>();
        public int version;
    }
}
