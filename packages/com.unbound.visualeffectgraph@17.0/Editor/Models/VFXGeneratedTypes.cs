// Clean-room generated Editor serialization model types & enums

namespace UnityEditor.VFX.Block
{
    internal enum AttributeCompositionMode { Overwrite = 0, Add = 1, Multiply = 2, Blend = 3 }
}

namespace UnityEditor.VFX.Block
{
    internal enum CameraMode { Main = 0, Custom = 1 }
}

namespace UnityEditor.VFX.Block
{
    internal partial class CollisionShapeBase
    {
        public enum Type { Plane = 0, Sphere = 1, AABox = 2, Cylinder = 3 }
    }
}

namespace UnityEditor.VFX.Block
{
    internal enum ForceMode { Absolute = 0, Relative = 1 }
}

namespace UnityEditor.VFX.Block
{
    internal partial class PositionShapeBase
    {
        public enum Type { Sphere = 0, Box = 1, Cone = 2, Torus = 3, Cylinder = 4, Line = 5, Circle = 6 }
    }
}

namespace UnityEditor.VFX.Block
{
    internal enum RandomMode { Off = 0, PerComponent = 1, Uniform = 2 }
}

namespace UnityEditor.VFX.Block
{
    internal enum TextureDataEncoding { Default = 0 }
}

namespace UnityEditor.VFX
{
    internal enum BoundsSettingMode { Recorded = 0, Manual = 1, Automatic = 2 }
}

namespace UnityEditor.VFX.SDF
{
    internal enum ModelSource { Default = 0 }
}

namespace UnityEditor.VFX.SDF
{
    internal enum PreviewChoice { Default = 0 }
}

namespace UnityEditor.VFX.UI
{
    internal enum MultipleValuesChoice { Default = 0 }
}

namespace UnityEditor.VFX
{
    internal enum VFXAttributeLocation { Current = 0, Source = 1 }
}

namespace UnityEditor.VFX
{
    internal enum VFXPrimitiveType { Triangle = 0, Quad = 1, Octagon = 2 }
}

namespace UnityEditor.VFX
{
    internal enum VFXSeedMode { PerVFXComponent = 0, PerParticle = 1, PerParticleStrip = 2 }
}

namespace UnityEditor.VFX
{
    internal enum VFXValueFilter { Default = 0, Range = 1, Enum = 2 }
}

namespace UnityEditor.VFX
{
    internal enum VariadicChannelOptions { X = 0, Y = 1, Z = 2, XY = 3, XZ = 4, YZ = 5, XYZ = 6 }
}

namespace UnityEditor.VFXToolbox
{
    internal partial class VectorFieldImporter
    {
        public enum VectorFieldOutputFormat { Default = 0, Volume = 1 }
        public override void OnImportAsset(global::UnityEditor.AssetImporters.AssetImportContext ctx) { }
    }
}

internal partial class SdfBakerSettingsEditor : global::UnityEditor.Editor
{
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class ArcCone
    {
        public global::UnityEngine.Vector3 center;
        public float radius0;
        public float radius1;
        public float height;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class ArcSphere
    {
        public global::UnityEditor.VFX.Sphere sphere;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class ArcTorus
    {
        public global::UnityEngine.Vector3 center;
        public float majorRadius;
        public float minorRadius;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class CameraBuffer
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class CameraType
    {
        public global::UnityEditor.VFX.Transform transform;
        public bool orthographic;
        public float fieldOfView;
        public float nearPlane;
        public float farPlane;
        public float orthographicSize;
        public float aspectRatio;
        public global::UnityEngine.Vector2 pixelDimensions;
        public global::UnityEngine.Vector2 scaledPixelDimensions;
        public global::UnityEngine.Vector2 lensShift;
        public global::UnityEditor.VFX.CameraBuffer depthBuffer;
        public global::UnityEditor.VFX.CameraBuffer colorBuffer;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Circle
    {
        public global::UnityEngine.Vector3 center;
        public float radius;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Cone
    {
        public global::UnityEngine.Vector3 center;
        public float radius0;
        public float radius1;
        public float height;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Cylinder
    {
        public global::UnityEngine.Vector3 center;
        public float radius;
        public float height;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class DirectionType
    {
        public global::UnityEngine.Vector3 direction;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class FlipBook
    {
        public int x;
        public int y;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Line
    {
        public global::UnityEngine.Vector3 start;
        public global::UnityEngine.Vector3 end;
    }
}

namespace UnityEditor.VFX.Operator
{
    internal partial class VFXOperatorDynamicBranch : global::UnityEditor.VFX.VFXOperatorDynamicType
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class OrientedBox
    {
        public global::UnityEngine.Vector3 center;
        public global::UnityEngine.Vector3 angles;
        public global::UnityEngine.Vector3 size;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal abstract partial class ParticleShading : global::UnityEditor.VFX.ParticleTrait
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal abstract partial class ParticleTopology : global::UnityEditor.VFX.ParticleTrait
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class ParticleTopologyPlanarPrimitive : global::UnityEditor.VFX.ParticleTopology
    {
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.VFXPrimitiveType primitiveType;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class ParticleTopologyQuadStrip : global::UnityEditor.VFX.ParticleTopologyPlanarPrimitive
    {
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXAbstractParticleOutput.StripTilingMode tilingMode = (global::UnityEditor.VFX.VFXAbstractParticleOutput.StripTilingMode)0;
        [global::UnityEngine.SerializeField] private bool swapUV = false;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal abstract partial class ParticleTrait
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Plane
    {
        public global::UnityEngine.Vector3 position;
        public global::UnityEngine.Vector3 normal;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Position
    {
        public global::UnityEngine.Vector3 position;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Sphere
    {
        public global::UnityEngine.Vector3 center;
        public float radius;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TArcCircle
    {
        public global::UnityEditor.VFX.TCircle circle;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TArcCone
    {
        public global::UnityEditor.VFX.TCone cone;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TArcSphere
    {
        public global::UnityEditor.VFX.TSphere sphere;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TArcTorus
    {
        public global::UnityEditor.VFX.TTorus torus;
        public float arc;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TCircle
    {
        public global::UnityEditor.VFX.Transform transform;
        public float radius;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TCone
    {
        public global::UnityEditor.VFX.Transform transform;
        public float baseRadius;
        public float topRadius;
        public float height;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TSphere
    {
        public global::UnityEditor.VFX.Transform transform;
        public float radius;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TTorus
    {
        public global::UnityEditor.VFX.Transform transform;
        public float majorRadius;
        public float minorRadius;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class TerrainType
    {
        public global::UnityEditor.VFX.AABox Bounds;
        public global::UnityEngine.Texture2D HeightMap;
        public float Height;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Torus
    {
        public global::UnityEngine.Vector3 center;
        public float majorRadius;
        public float minorRadius;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Transform
    {
        public global::UnityEngine.Vector3 position;
        public global::UnityEngine.Vector3 angles;
        public global::UnityEngine.Vector3 scale;
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class DropDownButtonBase
    {
        public partial class NotifyEditorWindow : global::UnityEditor.EditorWindow
        {
        }
    }
}

namespace UnityEditor.VFX.UI
{
    [global::System.Serializable]
    internal partial class MultipleValuesChoice<T>
    {
        [global::UnityEngine.SerializeField] private int selectedIndex;
    }
}

namespace UnityEditor.VFX.UI
{
    [global::System.Serializable]
    internal partial class OpenedTextProvider
    {
        [global::UnityEngine.SerializeField] public int index;
        [global::UnityEngine.SerializeField] public global::UnityEditor.VFX.VFXModel model;
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class Attribute
        {
            public string name;
            public global::UnityEngine.VFX.VFXValueType type;
            public string description;
            public bool canDuplicate;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class Context
        {
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Node node;
            public int dataIndex;
            public string label;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Node[] blocks;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.SubOutput[] subOutputs;
            public string systemName;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class Data
        {
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Property[] settings;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class DataAnchor
        {
            public uint targetIndex;
            public int[] slotPath;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class DataEdge
        {
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.DataAnchor input;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.DataAnchor output;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class FlowAnchor
        {
            public uint contextIndex;
            public int flowIndex;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class FlowEdge
        {
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.FlowAnchor input;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.FlowAnchor output;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class GroupNode
        {
            public global::UnityEditor.VFX.VFXUI.UIInfo infos;
            public uint[] contents;
            public int stickNodeCount;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class Node
        {
            public enum Flags { Default = 0 }
            public global::UnityEngine.Vector2 position;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Node.Flags flags;
            public global::UnityEditor.VFX.SerializableType type;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Property[] settings;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Property[] inputSlots;
            public string[] expandedInputs;
            public string[] expandedOutputs;
            public int indexInClipboard;
            public bool activationSlotValue;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class Parameter
        {
            public int originalInstanceID;
            public string name;
            public string category;
            public global::UnityEditor.VFX.VFXSerializableObject value;
            public bool exposed;
            public global::UnityEditor.VFX.VFXValueFilter valueFilter;
            public global::UnityEditor.VFX.VFXSerializableObject min;
            public global::UnityEditor.VFX.VFXSerializableObject max;
            public string[] enumValue;
            public string tooltip;
            public bool collapsed;
            public bool isOutput;
            public global::UnityEngine.VFX.VFXSpace space;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.ParameterNode[] nodes;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class ParameterNode
        {
            public global::UnityEngine.Vector2 position;
            public bool collapsed;
            public string[] expandedOutput;
            public int indexInClipboard;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class Property
        {
            public string name;
            public global::UnityEngine.VFX.VFXSpace space;
            public global::UnityEditor.VFX.VFXSerializableObject value;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class SerializableGraph
        {
            public global::UnityEngine.Rect bounds;
            public bool blocksOnly;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Context[] contexts;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Node[] operators;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Data[] datas;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Parameter[] parameters;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Parameter[] parameterNodes;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Attribute[] attributes;
            public string[] categories;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.DataEdge[] dataEdges;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.FlowEdge[] flowEdges;
            public global::UnityEditor.VFX.VFXUI.StickyNoteInfo[] stickyNotes;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.GroupNode[] groupNodes;
            public int controllerCount;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXCopyPasteCommon
    {
        [global::System.Serializable]
        public partial class SubOutput
        {
            public global::UnityEditor.VFX.SerializableType type;
            public global::UnityEditor.VFX.UI.VFXCopyPasteCommon.Property[] settings;
        }
    }
}

namespace UnityEditor.VFX.UI
{
    internal partial class VFXFilterWindow
    {
        [global::System.Serializable]
        public partial class Settings
        {
            [global::UnityEngine.SerializeField] private System.Collections.Generic.List<string> categories;
            [global::UnityEngine.SerializeField] private System.Collections.Generic.List<global::UnityEngine.Color> colors;
            [global::UnityEngine.SerializeField] private System.Collections.Generic.List<string> favorites;
            public bool showSubVariantsInSearchResults;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXAbstractParticleOutputEditor : global::VFXContextEditor
    {
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXAnalytics
    {
        [global::System.Serializable]
        public partial class GraphInfo
        {
            public int graph_id;
            public int node_count;
            public System.Collections.Generic.List<string> experimentatl_node_names;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXAnalytics
    {
        [global::System.Serializable]
        public partial class UsageEventData
        {
            public string event_kind;
            public string build_target;
            public int nb_vfx_assets;
            public int nb_vfx_opened;
            public double mean_nb_node_per_assets;
            public double stdv_nb_node_per_assets;
            public int max_nb_node_per_assets;
            public int min_nb_node_per_assets;
            public System.Collections.Generic.List<string> experimental_node_names;
            public System.Collections.Generic.List<float> experimental_node_count_per_asset;
            public System.Collections.Generic.List<string> compilation_error_names;
            public System.Collections.Generic.List<int> compilation_error_count;
            public System.Collections.Generic.List<string> specific_setting_names;
            public System.Collections.Generic.List<int> specific_setting_Count;
            public int has_samples_installed;
            public int has_helpers_installed;
            public System.Collections.Generic.List<string> system_template_used;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXAnalytics
    {
        [global::System.Serializable]
        public partial class VFXAnalyticsData
        {
            public System.Collections.Generic.List<global::UnityEditor.VFX.VFXAnalytics.GraphInfo> openedGraphInfo;
            public System.Collections.Generic.List<string> usedSpecificSettingNames;
            public System.Collections.Generic.List<int> usedSpecificSettingsCount;
            public System.Collections.Generic.List<string> compilationErrorsMessages;
            public System.Collections.Generic.List<int> compilationErrorsCount;
            public System.Collections.Generic.List<string> systemTemplatesUsed;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXAssetManager : global::UnityEditor.EditorWindow
    {
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXBasicSpawnerEditor : global::UnityEditor.Editor
    {
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXBasicUpdateEditor : global::VFXContextEditor
    {
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXComposedParticleOutputEditor : global::UnityEditor.VFX.VFXAbstractParticleOutputEditor
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class VFXContextLink
    {
        public global::UnityEditor.VFX.VFXContext context;
        public int slotIndex;
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class VFXContextSlot
    {
        public System.Collections.Generic.List<global::UnityEditor.VFX.VFXContextLink> link;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXEventTesterWindow
    {
        [global::System.Serializable]
        public partial class EventAttribute
        {
            public string name;
            public global::UnityEditor.VFX.VFXEventTesterWindow.EventAttributeType type;
            [global::System.NonSerialized] public object value;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXGraphCompiledData
    {
        public partial class VFXImplicitContextOfExposedExpression : global::UnityEditor.VFX.VFXContext
        {
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXLibrary
    {
        [global::System.Serializable]
        public partial class LibrarySentinel
        {
        }
    }
}

namespace UnityEditor.VFX
{
    internal abstract partial class VFXModel<ParentType, ChildrenType> : global::UnityEditor.VFX.VFXModel
    {
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class VFXNodeID
    {
        public global::UnityEditor.VFX.VFXModel model;
        public int id;
        public bool isStickyNote;
    }
}

namespace UnityEditor.VFX
{
    internal abstract partial class VFXObject : global::UnityEngine.ScriptableObject
    {
        [global::System.NonSerialized] public global::System.Action<global::UnityEditor.VFX.VFXObject, bool> onModified;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXOperatorDynamicType : global::UnityEditor.VFX.VFXOperatorDynamicOperand
    {
        [global::UnityEngine.SerializeField] protected global::UnityEditor.VFX.SerializableType m_Type;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXOperatorNumeric : global::UnityEditor.VFX.VFXOperatorDynamicOperand
    {
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXOperatorNumericCascadedUnified : global::UnityEditor.VFX.VFXOperatorNumeric
    {
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.VFXOperatorNumericCascadedUnified.Operand[] m_Operands;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXOperatorNumericCascadedUnified
    {
        [global::System.Serializable]
        public partial class Operand
        {
            public string name;
            public global::UnityEditor.VFX.SerializableType type;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXOperatorNumericUnified : global::UnityEditor.VFX.VFXOperatorNumeric
    {
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.SerializableType[] m_Type;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXOperatorNumericUniform : global::UnityEditor.VFX.VFXOperatorNumeric
    {
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.SerializableType m_Type;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXParameter
    {
        [global::System.Serializable]
        public partial class Node
        {
            [global::UnityEngine.SerializeField] private int m_Id;
            public System.Collections.Generic.List<global::UnityEditor.VFX.VFXParameter.NodeLinkedSlot> linkedSlots;
            public global::UnityEngine.Vector2 position;
            public System.Collections.Generic.List<global::UnityEditor.VFX.VFXSlot> expandedSlots;
            public bool expanded;
            public bool supecollapsed;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXParameter
    {
        [global::System.Serializable]
        public partial class NodeLinkedSlot
        {
            public global::UnityEditor.VFX.VFXSlot outputSlot;
            public global::UnityEditor.VFX.VFXSlot inputSlot;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        [global::System.Serializable]
        public partial class AnimCurveWrapper
        {
            public global::UnityEditor.VFX.VFXSerializer.AnimCurveWrapper.Keyframe[] frames;
            public global::UnityEngine.WrapMode preWrapMode;
            public global::UnityEngine.WrapMode postWrapMode;
            public int version;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        public partial class AnimCurveWrapper
        {
            [global::System.Serializable]
            public partial class Keyframe
            {
                public float time;
                public float value;
                public float inTangent;
                public float outTangent;
                public int tangentMode;
                public global::UnityEditor.AnimationUtility.TangentMode leftTangentMode;
                public global::UnityEditor.AnimationUtility.TangentMode rightTangentMode;
                public bool broken;
            }
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        [global::System.Serializable]
        public partial class GradientWrapper
        {
            public global::UnityEditor.VFX.VFXSerializer.GradientWrapper.ColorKey[] colorKeys;
            public global::UnityEditor.VFX.VFXSerializer.GradientWrapper.AlphaKey[] alphaKeys;
            public global::UnityEngine.GradientMode gradientMode;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        public partial class GradientWrapper
        {
            [global::System.Serializable]
            public partial class AlphaKey
            {
                public float alpha;
                public float time;
            }
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        public partial class GradientWrapper
        {
            [global::System.Serializable]
            public partial class ColorKey
            {
                public global::UnityEngine.Color color;
                public float time;
            }
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        [global::System.Serializable]
        public partial class ObjectWrapper
        {
            public global::UnityEngine.Object obj;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSerializer
    {
        [global::System.Serializable]
        public partial class TypedSerializedData
        {
            public string data;
            public string type;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXSlot
    {
        [global::System.Serializable]
        public partial class MasterData
        {
            public global::UnityEditor.VFX.VFXModel m_Owner;
            public global::UnityEditor.VFX.VFXSerializableObject m_Value;
            public global::UnityEngine.VFX.VFXSpace m_Space;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXUI
    {
        [global::System.Serializable]
        public partial class CategoryInfo
        {
            public string name;
            public bool collapsed;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXUI
    {
        [global::System.Serializable]
        public partial class GroupInfo : global::UnityEditor.VFX.VFXUI.UIInfo
        {
            [global::UnityEngine.Serialization.FormerlySerializedAs("content")] public global::UnityEditor.VFX.VFXNodeID[] contents;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXUI
    {
        [global::System.Serializable]
        public partial class StickyNoteInfo : global::UnityEditor.VFX.VFXUI.UIInfo
        {
            public string contents;
            public string theme;
            public string textSize;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXUI
    {
        [global::System.Serializable]
        public partial class SystemInfo : global::UnityEditor.VFX.VFXUI.UIInfo
        {
            public global::UnityEditor.VFX.VFXContext[] contexts;
        }
    }
}

namespace UnityEditor.VFX
{
    internal partial class VFXUI
    {
        [global::System.Serializable]
        public partial class UIInfo
        {
            public string title;
            public global::UnityEngine.Rect position;
        }
    }
}

namespace UnityEditor.VFX
{
    [global::System.Serializable]
    internal partial class Vector
    {
        public global::UnityEngine.Vector3 vector;
    }
}

namespace UnityEditor.VFX
{
    internal partial class VisualEffectControlTrackInspector : global::UnityEditor.Editor
    {
    }
}

namespace UnityEditor
{
    internal partial class VisualEffectAssetEditorUtility
    {
        [global::System.Serializable]
        public partial class DoCreateHLSLFile : global::UnityEditor.ProjectWindowCallback.EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile) { }
        }

        [global::System.Serializable]
        public partial class DoCreateNewSubgraphBlock : global::UnityEditor.ProjectWindowCallback.EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile) { }
        }

        [global::System.Serializable]
        public partial class DoCreateNewSubgraphOperator : global::UnityEditor.ProjectWindowCallback.EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile) { }
        }

        [global::System.Serializable]
        public partial class DoCreateNewVFX : global::UnityEditor.ProjectWindowCallback.EndNameEditAction
        {
            public override void Action(int instanceId, string pathName, string resourceFile) { }
        }
    }
}
