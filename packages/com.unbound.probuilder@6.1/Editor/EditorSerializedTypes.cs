using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.Shapes;

namespace UnityEditor.ProBuilder
{
    internal class ConfigurableWindow : EditorWindow { }

    internal class BezierShapeEditor : Editor
    {
        [Serializable]
        internal struct BezierHandle
        {
            public int index;
            public bool isTangent;
            public BezierTangentDirection tangent;
        }

        [SerializeField] private BezierHandle m_currentHandle;
        [SerializeField] private BezierTangentMode m_TangentMode;
    }

    internal class DrawShapeTool : EditorTool { }
    internal class EditShapeTool : EditorTool { }
    internal class CreateArchTool : DrawShapeTool { }
    internal class CreateConeTool : DrawShapeTool { }
    internal class CreateCubeTool : DrawShapeTool { }
    internal class CreateCylinderTool : DrawShapeTool { }
    internal class CreateDoorTool : DrawShapeTool { }
    internal class CreatePipeTool : DrawShapeTool { }
    internal class CreatePlaneTool : DrawShapeTool { }
    internal class CreatePrismTool : DrawShapeTool { }
    internal class CreateSphereTool : DrawShapeTool { }
    internal class CreateSpriteTool : DrawShapeTool { }
    internal class CreateStairsTool : DrawShapeTool { }
    internal class CreateTorusTool : DrawShapeTool { }

    internal class CutTool : EditorTool
    {
        [Flags]
        internal enum VertexTypes
        {
            None = 0,
            Vertex = 1,
            Edge = 2,
            Face = 4
        }

        [Serializable]
        internal struct CutVertexData
        {
            [SerializeField] private Vector3 m_Position;
            [SerializeField] private Vector3 m_Normal;
            [SerializeField] private VertexTypes m_Types;
        }

        [SerializeField]
        private List<CutVertexData> m_CutPath = new List<CutVertexData>();
    }

    internal class DimensionsEditor : EditorWindow
    {
        [SerializeField] private bool m_Visible;
    }

    internal class EntityEditor : Editor { }
    internal class LicenseEditor : EditorWindow { }
    internal class LightmapUVEditor : EditorWindow { }
    internal class LogEditor : EditorWindow { }
    internal class MaterialEditor : ConfigurableWindow { }

    internal class MaterialPalette : ScriptableObject
    {
        public Material[] array = new Material[10];
    }

    internal class MenuOption : EditorWindow { }
    internal class MeshDebugTool : EditorWindow { }
    internal class PolyShapeEditor : Editor { }

    internal class PositionTool : EditorTool { }
    internal class PositionToolContext : EditorToolContext { }
    internal class PositionToolEditor : Editor { }
    internal class PreferenceDictionaryEditor : Editor { }

    internal static class ProBuilderAnalytics
    {
        [Serializable]
        internal struct ProBuilderActionData
        {
            public string actionName;
            public string actionType;
            public string subLevel;
            public int subLevelId;
            public string triggeredFrom;
        }
    }

    [CustomEditor(typeof(ProBuilderMesh))]
    internal class ProBuilderMeshEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var pb = target as ProBuilderMesh;
            if (pb == null) return;
            EditorGUILayout.LabelField("Vertices", pb.vertexCount.ToString());
            EditorGUILayout.LabelField("Faces", pb.faceCount.ToString());
            EditorGUILayout.LabelField("Triangles", pb.triangleCount.ToString());
        }
    }

    [CustomEditor(typeof(ProBuilderShape))]
    internal class ProBuilderShapeEditor : Editor
    {
        [NonSerialized]
        public GUIContent m_ShapePropertyLabel;
    }

    internal class ProbuilderMoveTool : EditorTool { }
    internal class ProbuilderRotateTool : EditorTool { }
    internal class ProbuilderScaleTool : EditorTool { }

    [Serializable]
    internal class ShapeState
    {
        [SerializeReference]
        internal ShapeState m_nextState;
    }

    internal class SmoothGroupEditor : ConfigurableWindow { }
    internal class TextureTool : EditorTool { }
    internal class TextureToolContext : EditorToolContext { }
    internal class TextureMoveTool : TextureTool { }
    internal class TextureRotateTool : TextureTool { }
    internal class TextureScaleTool : TextureTool { }

    internal class TooltipEditor : EditorWindow
    {
        public TooltipContent content;
    }

    internal class UVEditor : ConfigurableWindow { }

    internal class UVRenderOptions : EditorWindow
    {
        public delegate void ScreenshotFunc();

        [NonSerialized]
        public ScreenshotFunc screenFunc;
    }

    internal class UnwrapParametersEditor : EditorWindow { }

    internal class VertexColorPalette : ConfigurableWindow
    {
        [SerializeField] private ColorPalette m_ColorPalette;
    }

    internal class VertexManipulationTool : EditorTool { }

    internal class VertexPositionEditor : EditorWindow
    {
        [SerializeField] private bool m_WorldSpace;
    }
}
