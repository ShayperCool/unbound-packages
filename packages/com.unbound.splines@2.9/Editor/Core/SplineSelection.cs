using System;
using System.Collections.Generic;
using UnityEngine.Splines;

namespace UnityEditor.Splines
{
    public static class SplineSelection
    {
        private static readonly List<ISelectableElement> s_Elements = new List<ISelectableElement>();
        private static ISelectableElement s_ActiveElement;

        public static event Action changed;

        public static int Count => s_Elements.Count;

        public static bool Contains<T>(T element) where T : ISelectableElement
        {
            for (int i = 0; i < s_Elements.Count; i++)
            {
                if (s_Elements[i].Equals(element))
                    return true;
            }
            return false;
        }

        public static bool IsActive<T>(T element) where T : ISelectableElement
        {
            return s_ActiveElement != null && s_ActiveElement.Equals(element);
        }

        public static void SetActive<T>(T element) where T : ISelectableElement
        {
            if (!Contains(element))
                s_Elements.Add(element);
            s_ActiveElement = element;
            changed?.Invoke();
        }

        public static ISelectableElement GetActiveElement(IReadOnlyList<SplineInfo> targets)
        {
            if (s_ActiveElement == null || targets == null)
                return null;
            for (int i = 0; i < targets.Count; i++)
            {
                if (s_ActiveElement.SplineInfo.Equals(targets[i]))
                    return s_ActiveElement;
            }
            return null;
        }

        public static void Set<T>(T element) where T : ISelectableElement
        {
            s_Elements.Clear();
            s_Elements.Add(element);
            s_ActiveElement = element;
            changed?.Invoke();
        }

        public static bool Add<T>(T element) where T : ISelectableElement
        {
            if (Contains(element))
                return false;
            s_Elements.Add(element);
            s_ActiveElement = element;
            changed?.Invoke();
            return true;
        }

        public static void AddRange<T>(IEnumerable<T> elements) where T : ISelectableElement
        {
            if (elements == null)
                return;
            bool modified = false;
            foreach (var elem in elements)
            {
                if (!Contains(elem))
                {
                    s_Elements.Add(elem);
                    s_ActiveElement = elem;
                    modified = true;
                }
            }
            if (modified)
                changed?.Invoke();
        }

        public static bool Remove<T>(T element) where T : ISelectableElement
        {
            for (int i = 0; i < s_Elements.Count; i++)
            {
                if (s_Elements[i].Equals(element))
                {
                    s_Elements.RemoveAt(i);
                    if (s_ActiveElement != null && s_ActiveElement.Equals(element))
                        s_ActiveElement = s_Elements.Count > 0 ? s_Elements[s_Elements.Count - 1] : null;
                    changed?.Invoke();
                    return true;
                }
            }
            return false;
        }

        public static bool RemoveRange<T>(IReadOnlyList<T> elements) where T : ISelectableElement
        {
            if (elements == null || elements.Count == 0)
                return false;
            bool modified = false;
            for (int i = 0; i < elements.Count; i++)
            {
                for (int j = s_Elements.Count - 1; j >= 0; j--)
                {
                    if (s_Elements[j].Equals(elements[i]))
                    {
                        s_Elements.RemoveAt(j);
                        modified = true;
                    }
                }
            }
            if (modified)
            {
                if (s_ActiveElement != null && !Contains(s_ActiveElement))
                    s_ActiveElement = s_Elements.Count > 0 ? s_Elements[s_Elements.Count - 1] : null;
                changed?.Invoke();
            }
            return modified;
        }

        public static void Clear()
        {
            if (s_Elements.Count == 0 && s_ActiveElement == null)
                return;
            s_Elements.Clear();
            s_ActiveElement = null;
            changed?.Invoke();
        }

        public static void GetElements<T>(SplineInfo target, ICollection<T> results)
            where T : ISelectableElement
        {
            if (results == null)
                return;
            for (int i = 0; i < s_Elements.Count; i++)
            {
                if (s_Elements[i] is T typed && typed.SplineInfo.Equals(target))
                    results.Add(typed);
            }
        }

        public static void GetElements<T>(IReadOnlyList<SplineInfo> targets, ICollection<T> results)
            where T : ISelectableElement
        {
            if (targets == null || results == null)
                return;
            for (int t = 0; t < targets.Count; t++)
                GetElements(targets[t], results);
        }

        public static bool HasAny<T>(IReadOnlyList<SplineInfo> targets)
            where T : struct, ISelectableElement
        {
            if (targets == null)
                return false;
            for (int i = 0; i < s_Elements.Count; i++)
            {
                if (s_Elements[i] is T typed)
                {
                    for (int t = 0; t < targets.Count; t++)
                    {
                        if (typed.SplineInfo.Equals(targets[t]))
                            return true;
                    }
                }
            }
            return false;
        }
    }
}
