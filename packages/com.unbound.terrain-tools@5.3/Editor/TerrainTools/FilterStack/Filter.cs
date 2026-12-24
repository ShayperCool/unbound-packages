using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [Serializable]
    public class Filter : ScriptableObject
    {
        [SerializeField]
        public bool enabled = true;

        public virtual string GetDisplayName() => "EMPTY_FILTER_NAME";
        public virtual string GetToolTip() => "EMPTY_TOOLTIP";
        public virtual float GetElementHeight() => EditorGUIUtility.singleLineHeight * 2f;
        public virtual List<UnityEngine.Object> GetObjectsToSerialize() => null;

        public virtual bool ValidateFilter(FilterContext filterContext, out string message)
        {
            message = string.Empty;
            return true;
        }

        public virtual void OnEnable() { }
        public virtual void OnDisable() { }

        public void Eval(FilterContext filterContext, RenderTexture source, RenderTexture dest)
        {
            OnEval(filterContext, source, dest);
        }

        public void DrawGUI(Rect rect, FilterContext filterContext)
        {
            OnDrawGUI(rect, filterContext);
        }

        public void SceneGUI(SceneView sceneView, FilterContext filterContext)
        {
            OnSceneGUI(sceneView, filterContext);
        }

        protected virtual void OnEval(FilterContext filterContext, RenderTexture source, RenderTexture dest)
        {
            if (source != null && dest != null)
                Graphics.Blit(source, dest);
        }

        protected virtual void OnDrawGUI(Rect rect, FilterContext filterContext) { }
        protected virtual void OnSceneGUI(SceneView sceneView, FilterContext filterContext) { }
    }
}
