using System;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.U2D.Common.Path;
using UnityEngine;
using UnityEngine.U2D;

namespace UnityEditor.U2D.SpriteShapeInternal
{
    [Serializable]
    internal struct SpriteShapeData
    {
        public float height;
        public int spriteIndex;
        public int corner;
        public int cornerMode;

        public static SpriteShapeData Default => new SpriteShapeData
        {
            height = 1f,
            spriteIndex = 0,
            corner = 1,
            cornerMode = 1
        };
    }

    internal class ScriptableSpriteShapeData : ScriptableData<SpriteShapeData>
    {
    }

    internal class CustomPath : GenericScriptablePath<SpriteShapeData>
    {
        protected override SpriteShapeData Create()
        {
            return SpriteShapeData.Default;
        }
    }

    [CustomEditor(typeof(CustomPath))]
    [CanEditMultipleObjects]
    internal class CustomPathInspector : GenericScriptablePathInspector<ScriptableSpriteShapeData, SpriteShapeData>
    {
    }

    [CustomEditor(typeof(ScriptableSpriteShapeData))]
    [CanEditMultipleObjects]
    internal class SpriteShapeDataInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
        }
    }

    [EditorTool("Edit SpriteShape", typeof(SpriteShapeController))]
    internal class SpriteShapeEditorTool : PathEditorTool<CustomPath>
    {
        protected override IShape GetShape(UnityEngine.Object target)
        {
            var sc = target as SpriteShapeController;
            if (sc == null || sc.spline == null)
                return Common.Path.Spline.empty;

            var spline = sc.spline;
            int count = spline.GetPointCount();
            if (count == 0)
                return Common.Path.Spline.empty;

            bool open = spline.isOpenEnded;
            int outLen = open ? (count * 3 - 2) : (count * 3);
            var pts = new Vector3[Mathf.Max(0, outLen)];
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = spline.GetPosition(i);
                int baseIdx = i * 3;
                if (baseIdx < pts.Length)
                    pts[baseIdx] = pos;
                if (baseIdx + 1 < pts.Length)
                    pts[baseIdx + 1] = pos + spline.GetRightTangent(i);
                int leftIdx = baseIdx - 1;
                if (leftIdx >= 0 && leftIdx < pts.Length)
                    pts[leftIdx] = pos + spline.GetLeftTangent(i);
                else if (!open && pts.Length >= 3)
                    pts[pts.Length - 1] = pos + spline.GetLeftTangent(i);
            }

            return new Common.Path.Spline
            {
                isOpenEnded = open,
                points = pts
            };
        }

        protected override void Initialize(CustomPath path, SerializedObject serializedObject)
        {
            if (path == null || serializedObject == null)
                return;

            var sc = serializedObject.targetObject as SpriteShapeController;
            if (sc == null || sc.spline == null)
                return;

            var spline = sc.spline;
            int count = Mathf.Min(path.pointCount, spline.GetPointCount());
            for (int i = 0; i < count; i++)
            {
                Corner cm = spline.GetCornerMode(i);
                path.SetData(i, new SpriteShapeData
                {
                    height = spline.GetHeight(i),
                    spriteIndex = spline.GetSpriteIndex(i),
                    corner = cm != Corner.Disable ? 1 : 0,
                    cornerMode = (int)cm
                });
            }
        }

        protected override void SetShape(CustomPath path, SerializedObject serializedObject)
        {
            if (path == null || serializedObject == null)
                return;

            SerializedProperty splineProp = serializedObject.FindProperty("m_Spline");
            if (splineProp == null)
                return;

            SerializedProperty isOpenProp = splineProp.FindPropertyRelative("m_IsOpenEnded");
            SerializedProperty pointsProp = splineProp.FindPropertyRelative("m_ControlPoints");
            if (isOpenProp != null)
                isOpenProp.boolValue = path.isOpenEnded;

            if (pointsProp != null)
            {
                int count = path.pointCount;
                pointsProp.arraySize = count;
                for (int i = 0; i < count; i++)
                {
                    ControlPoint cp = path.GetPoint(i);
                    SpriteShapeData customData = i < path.data.Length ? path.GetData(i) : SpriteShapeData.Default;
                    int mode = cp.tangentMode == TangentMode.Linear
                        ? (int)ShapeTangentMode.Linear
                        : (cp.tangentMode == TangentMode.Continuous
                            ? (int)ShapeTangentMode.Continuous
                            : (int)ShapeTangentMode.Broken);

                    SerializedProperty elem = pointsProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("position").vector3Value = cp.position;
                    elem.FindPropertyRelative("leftTangent").vector3Value = mode == 0 ? Vector3.zero : cp.localLeftTangent;
                    elem.FindPropertyRelative("rightTangent").vector3Value = mode == 0 ? Vector3.zero : cp.localRightTangent;
                    elem.FindPropertyRelative("mode").intValue = mode;
                    elem.FindPropertyRelative("height").floatValue = customData.height;
                    elem.FindPropertyRelative("spriteIndex").intValue = customData.spriteIndex;
                    elem.FindPropertyRelative("corner").boolValue = customData.corner != 0;
                    elem.FindPropertyRelative("m_CornerMode").intValue = customData.cornerMode;
                }
            }

            if (serializedObject.targetObject is SpriteShapeController sc)
                sc.RefreshSpriteShape();
        }
    }
}
