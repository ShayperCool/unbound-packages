// Clean-room Unbound Shader Graph contract types.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace UnityEditor.ShaderGraph.Legacy
{
    [global::System.Serializable]
    public partial class AbstractMaterialNode0
    {
        public string m_GuidSerialized;
        public global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializableSlots;
        public string m_PropertyGuidSerialized;
        public string m_KeywordGuidSerialized;
        public string m_GroupGuidSerialized;
    }

    [global::System.Serializable]
    public partial class Edge0
    {
        public global::UnityEditor.ShaderGraph.Legacy.SlotReference0 m_OutputSlot;
        public global::UnityEditor.ShaderGraph.Legacy.SlotReference0 m_InputSlot;
    }

    [global::System.Serializable]
    public partial class GraphData0
    {
        public global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializableNodes;
        public global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializableEdges;
        public string m_ActiveOutputNodeGuidSerialized;
        public global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializedProperties;
        public global::System.Collections.Generic.List<global::UnityEditor.Graphing.SerializationHelper.JSONSerializedElement> m_SerializedKeywords;
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Legacy.StickyNoteData0> m_StickyNotes;
        public global::System.Collections.Generic.List<global::UnityEditor.ShaderGraph.Legacy.GroupData0> m_Groups;
        public int m_Version;
    }

    [global::System.Serializable]
    public partial class GroupData0
    {
        public string m_GuidSerialized;
        public string m_Title;
        public global::UnityEngine.Vector2 m_Position;
    }

    public partial interface ILegacyTarget
    {
        bool TryUpgradeFromMasterNode(global::UnityEditor.ShaderGraph.Legacy.IMasterNode1 masterNode, out global::System.Collections.Generic.Dictionary<global::UnityEditor.ShaderGraph.BlockFieldDescriptor, int> blockMap);
    }

    public partial interface IMasterNode1
    {
    }

    [global::UnityEditor.ShaderGraph.FormerName("UnityEditor.ShaderGraph.PBRMasterNode")]
    public partial class PBRMasterNode1 : global::UnityEditor.ShaderGraph.AbstractMaterialNode, global::UnityEditor.ShaderGraph.Legacy.IMasterNode1
    {
        public enum AlphaMode
        {
            Alpha = 0,
            Premultiply = 1,
            Additive = 2,
            Multiply = 3,
        }
        public enum Model
        {
            Specular = 0,
            Metallic = 1,
        }
        public enum SurfaceType
        {
            Opaque = 0,
            Transparent = 1,
        }
        public global::UnityEditor.ShaderGraph.Legacy.PBRMasterNode1.AlphaMode m_AlphaMode;
        public global::UnityEditor.ShaderGraph.Legacy.PBRMasterNode1.Model m_Model;
        public global::UnityEditor.ShaderGraph.NormalDropOffSpace m_NormalDropOffSpace;
        public bool m_OverrideEnabled;
        public string m_ShaderGUIOverride;
        public global::UnityEditor.ShaderGraph.Legacy.PBRMasterNode1.SurfaceType m_SurfaceType;
        public bool m_TwoSided;
        public PBRMasterNode1() { }
    }

    [global::System.Serializable]
    public partial class SerializableGuid
    {
        public string m_GuidSerialized;
    }

    [global::System.Serializable]
    public partial class ShaderInput0
    {
        public global::UnityEditor.ShaderGraph.Legacy.SerializableGuid m_Guid;
    }

    [global::System.Serializable]
    public partial class SlotReference0
    {
        public int m_SlotId;
        public string m_NodeGUIDSerialized;
    }

    [global::UnityEditor.ShaderGraph.FormerName("UnityEditor.Experimental.Rendering.Universal.SpriteLitMasterNode")]
    public partial class SpriteLitMasterNode1 : global::UnityEditor.ShaderGraph.AbstractMaterialNode, global::UnityEditor.ShaderGraph.Legacy.IMasterNode1
    {
        public bool m_OverrideEnabled;
        public string m_ShaderGUIOverride;
        public SpriteLitMasterNode1() { }
    }

    [global::UnityEditor.ShaderGraph.FormerName("UnityEditor.Experimental.Rendering.Universal.SpriteUnlitMasterNode")]
    public partial class SpriteUnlitMasterNode1 : global::UnityEditor.ShaderGraph.AbstractMaterialNode, global::UnityEditor.ShaderGraph.Legacy.IMasterNode1
    {
        public bool m_OverrideEnabled;
        public string m_ShaderGUIOverride;
        public SpriteUnlitMasterNode1() { }
    }

    [global::System.Serializable]
    public partial class StickyNoteData0
    {
        public string m_GuidSerialized;
        public string m_Title;
        public string m_Content;
        public int m_TextSize;
        public int m_Theme;
        public global::UnityEngine.Rect m_Position;
        public string m_GroupGuidSerialized;
    }

    [global::UnityEditor.ShaderGraph.FormerName("UnityEditor.ShaderGraph.UnlitMasterNode")]
    public partial class UnlitMasterNode1 : global::UnityEditor.ShaderGraph.AbstractMaterialNode, global::UnityEditor.ShaderGraph.Legacy.IMasterNode1
    {
        public enum AlphaMode
        {
            Alpha = 0,
            Premultiply = 1,
            Additive = 2,
            Multiply = 3,
        }
        public enum SurfaceType
        {
            Opaque = 0,
            Transparent = 1,
        }
        public global::UnityEditor.ShaderGraph.Legacy.UnlitMasterNode1.AlphaMode m_AlphaMode;
        public bool m_OverrideEnabled;
        public string m_ShaderGUIOverride;
        public global::UnityEditor.ShaderGraph.Legacy.UnlitMasterNode1.SurfaceType m_SurfaceType;
        public bool m_TwoSided;
        public UnlitMasterNode1() { }
    }

}
