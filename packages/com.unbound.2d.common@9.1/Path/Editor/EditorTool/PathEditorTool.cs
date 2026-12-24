using System.Collections.Generic;
using UnityEditor.EditorTools;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal interface IDuringSceneGuiTool
    {
        void DuringSceneGui(SceneView sceneView);
    }

    internal static class PathEditorToolContents
    {
        private static GUIContent s_Icon;

        public static GUIContent icon
        {
            get
            {
                if (s_Icon == null)
                {
                    string relPath = EditorGUIUtility.isProSkin
                        ? "Path/Editor/Handles/ShapeToolPro.png"
                        : "Path/Editor/Handles/ShapeTool.png";
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unbound.2d.common/" + relPath)
                                    ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.2d.common/" + relPath);
                    s_Icon = new GUIContent(tex, "Edit Path");
                }
                return s_Icon;
            }
        }
    }

    internal abstract class PathEditorTool<T> : EditorTool, IDuringSceneGuiTool where T : ScriptablePath
    {
        private readonly Dictionary<UnityEngine.Object, T> m_Paths = new Dictionary<UnityEngine.Object, T>();
        private readonly Drawer m_DefaultDrawer = new Drawer();

        public override GUIContent toolbarIcon => PathEditorToolContents.icon;

        public override bool gridSnapEnabled => true;

        public override bool IsAvailable()
        {
            return target != null;
        }

        public T GetPath(UnityEngine.Object targetObject)
        {
            if (targetObject == null)
                return null;

            if (!m_Paths.TryGetValue(targetObject, out T path) || path == null)
            {
                path = ScriptableObject.CreateInstance<T>();
                path.hideFlags = HideFlags.HideAndDontSave;
                var shape = GetShape(targetObject);
                if (shape != null)
                {
                    path.shapeType = shape.type;
                    path.isOpenEnded = shape.isOpenEnded;
                    var cps = shape.ToControlPoints();
                    if (cps != null)
                    {
                        for (int i = 0; i < cps.Length; i++)
                            path.AddPoint(cps[i]);
                    }
                }
                var so = new SerializedObject(targetObject);
                Initialize(path, so);
                m_Paths[targetObject] = path;
            }

            return path;
        }

        public void SetPath(UnityEngine.Object target)
        {
            if (target == null)
                return;

            if (m_Paths.TryGetValue(target, out T path) && path != null)
            {
                var so = new SerializedObject(target);
                SetShape(path, so);
                so.ApplyModifiedProperties();
            }
        }

        protected abstract IShape GetShape(UnityEngine.Object target);

        protected abstract void SetShape(T path, SerializedObject serializedObject);

        protected virtual void Initialize(T path, SerializedObject serializedObject)
        {
        }

        protected virtual IDrawer GetCustomDrawer(UnityEngine.Object target)
        {
            return m_DefaultDrawer;
        }

        protected virtual bool GetLinearTangentIsZero(UnityEngine.Object target)
        {
            return false;
        }

        protected virtual void OnActivate()
        {
        }

        protected virtual void OnDeactivate()
        {
        }

        protected virtual void OnCustomGUI(T path)
        {
        }

        void IDuringSceneGuiTool.DuringSceneGui(SceneView sceneView)
        {
            if (target == null)
                return;

            T path = GetPath(target);
            if (path == null)
                return;

            OnCustomGUI(path);
        }

        private void OnDisable()
        {
            foreach (var kv in m_Paths)
            {
                if (kv.Value != null)
                    DestroyImmediate(kv.Value);
            }
            m_Paths.Clear();
        }
    }
}
