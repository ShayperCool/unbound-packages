// Clean-room Unbound UGUI MaskUtilities (MIT License)
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.UI
{
    public partial class MaskUtilities
    {
        public static void Notify2DMaskStateChanged(Component mask)
        {
            var components = UguiListPool<Component>.Get();
            mask.GetComponentsInChildren(components);
            for (var i = 0; i < components.Count; i++)
            {
                if (components[i] == null || components[i].gameObject == mask.gameObject)
                    continue;
                if (components[i] is IClippable toNotify)
                    toNotify.RecalculateClipping();
            }
            UguiListPool<Component>.Release(components);
        }

        public static void NotifyStencilStateChanged(Component mask)
        {
            var components = UguiListPool<Component>.Get();
            mask.GetComponentsInChildren(components);
            for (var i = 0; i < components.Count; i++)
            {
                if (components[i] == null || components[i].gameObject == mask.gameObject)
                    continue;
                if (components[i] is IMaskable toNotify)
                    toNotify.RecalculateMasking();
            }
            UguiListPool<Component>.Release(components);
        }

        public static Transform FindRootSortOverrideCanvas(Transform start)
        {
            var canvasList = UguiListPool<Canvas>.Get();
            start.GetComponentsInParent(false, canvasList);
            Canvas canvas = null;
            for (int i = 0; i < canvasList.Count; ++i)
            {
                canvas = canvasList[i];
                if (canvas.overrideSorting)
                    break;
            }
            UguiListPool<Canvas>.Release(canvasList);
            return canvas != null ? canvas.transform : null;
        }

        public static int GetStencilDepth(Transform transform, Transform stopAfter)
        {
            int depth = 0;
            if (transform == stopAfter)
                return depth;

            var t = transform.parent;
            var components = UguiListPool<Mask>.Get();
            while (t != null)
            {
                t.GetComponents(components);
                for (var i = 0; i < components.Count; ++i)
                {
                    if (components[i] != null && components[i].MaskEnabled() && components[i].graphic != null && components[i].graphic.IsActive())
                    {
                        ++depth;
                        break;
                    }
                }
                if (t == stopAfter)
                    break;
                t = t.parent;
            }
            UguiListPool<Mask>.Release(components);
            return depth;
        }

        public static bool IsDescendantOrSelf(Transform father, Transform child)
        {
            if (father == null || child == null)
                return false;
            if (father == child)
                return true;
            while (child.parent != null)
            {
                if (child.parent == father)
                    return true;
                child = child.parent;
            }
            return false;
        }

        public static RectMask2D GetRectMaskForClippable(IClippable clippable)
        {
            var rectMaskComponents = UguiListPool<RectMask2D>.Get();
            var canvasComponents = UguiListPool<Canvas>.Get();
            RectMask2D componentToReturn = null;

            clippable.gameObject.GetComponentsInParent(false, rectMaskComponents);

            if (rectMaskComponents.Count > 0)
            {
                for (int rmi = 0; rmi < rectMaskComponents.Count; rmi++)
                {
                    componentToReturn = rectMaskComponents[rmi];
                    if (componentToReturn.gameObject == clippable.gameObject)
                    {
                        componentToReturn = null;
                        continue;
                    }
                    if (!componentToReturn.isActiveAndEnabled)
                    {
                        componentToReturn = null;
                        continue;
                    }
                    clippable.gameObject.GetComponentsInParent(false, canvasComponents);
                    for (int i = canvasComponents.Count - 1; i >= 0; i--)
                    {
                        if (!IsDescendantOrSelf(canvasComponents[i].transform, componentToReturn.transform) && canvasComponents[i].overrideSorting)
                        {
                            componentToReturn = null;
                            break;
                        }
                    }
                    if (componentToReturn != null)
                        break;
                }
            }

            UguiListPool<RectMask2D>.Release(rectMaskComponents);
            UguiListPool<Canvas>.Release(canvasComponents);
            return componentToReturn;
        }

        public static void GetRectMasksForClip(RectMask2D clipper, List<RectMask2D> masks)
        {
            masks.Clear();
            var canvasComponents = UguiListPool<Canvas>.Get();
            var rectMaskComponents = UguiListPool<RectMask2D>.Get();
            clipper.transform.GetComponentsInParent(false, rectMaskComponents);

            if (rectMaskComponents.Count > 0)
            {
                clipper.transform.GetComponentsInParent(false, canvasComponents);
                for (int i = rectMaskComponents.Count - 1; i >= 0; i--)
                {
                    if (!rectMaskComponents[i].IsActive())
                        continue;
                    bool shouldAdd = true;
                    for (int j = canvasComponents.Count - 1; j >= 0; j--)
                    {
                        if (!IsDescendantOrSelf(canvasComponents[j].transform, rectMaskComponents[i].transform) && canvasComponents[j].overrideSorting)
                        {
                            shouldAdd = false;
                            break;
                        }
                    }
                    if (shouldAdd)
                        masks.Add(rectMaskComponents[i]);
                }
            }

            UguiListPool<RectMask2D>.Release(rectMaskComponents);
            UguiListPool<Canvas>.Release(canvasComponents);
        }
    }
}
