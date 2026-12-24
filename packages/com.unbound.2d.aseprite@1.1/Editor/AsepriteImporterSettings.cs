#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    [Serializable]
    internal struct AsepriteImporterSettings : IEquatable<AsepriteImporterSettings>
    {
        [SerializeField] private FileImportModes m_FileImportMode;
        [SerializeField] private bool m_ImportHiddenLayers;
        [SerializeField] private LayerImportModes m_LayerImportMode;
        [SerializeField] private PivotSpaces m_DefaultPivotSpace;
        [SerializeField] private SpriteAlignment m_DefaultPivotAlignment;
        [SerializeField] private Vector2 m_CustomPivotPosition;
        [SerializeField] private uint m_MosaicPadding;
        [SerializeField] private uint m_SpritePadding;
        [SerializeField] private bool m_GenerateModelPrefab;
        [SerializeField] private bool m_GenerateAnimationClips;
        [SerializeField] private bool m_AddSortingGroup;
        [SerializeField] private bool m_AddShadowCasters;

        public FileImportModes fileImportMode { get => m_FileImportMode; set => m_FileImportMode = value; }
        public bool importHiddenLayers { get => m_ImportHiddenLayers; set => m_ImportHiddenLayers = value; }
        public LayerImportModes layerImportMode { get => m_LayerImportMode; set => m_LayerImportMode = value; }
        public PivotSpaces defaultPivotSpace { get => m_DefaultPivotSpace; set => m_DefaultPivotSpace = value; }
        public SpriteAlignment defaultPivotAlignment { get => m_DefaultPivotAlignment; set => m_DefaultPivotAlignment = value; }
        public Vector2 customPivotPosition { get => m_CustomPivotPosition; set => m_CustomPivotPosition = value; }
        public uint mosaicPadding { get => m_MosaicPadding; set => m_MosaicPadding = value; }
        public uint spritePadding { get => m_SpritePadding; set => m_SpritePadding = value; }
        public bool generateModelPrefab { get => m_GenerateModelPrefab; set => m_GenerateModelPrefab = value; }
        public bool generateAnimationClips { get => m_GenerateAnimationClips; set => m_GenerateAnimationClips = value; }
        public bool addSortingGroup { get => m_AddSortingGroup; set => m_AddSortingGroup = value; }
        public bool addShadowCasters { get => m_AddShadowCasters; set => m_AddShadowCasters = value; }

        public static AsepriteImporterSettings Default => new AsepriteImporterSettings
        {
            m_FileImportMode = FileImportModes.AnimatedSprite,
            m_ImportHiddenLayers = false,
            m_LayerImportMode = LayerImportModes.MergeFrame,
            m_DefaultPivotSpace = PivotSpaces.Canvas,
            m_DefaultPivotAlignment = SpriteAlignment.BottomCenter,
            m_CustomPivotPosition = new Vector2(0.5f, 0.5f),
            m_MosaicPadding = 4u,
            m_SpritePadding = 0u,
            m_GenerateModelPrefab = true,
            m_GenerateAnimationClips = true,
            m_AddSortingGroup = true,
            m_AddShadowCasters = false
        };

        public bool Equals(AsepriteImporterSettings other)
        {
            return m_FileImportMode == other.m_FileImportMode &&
                   m_ImportHiddenLayers == other.m_ImportHiddenLayers &&
                   m_LayerImportMode == other.m_LayerImportMode &&
                   m_DefaultPivotSpace == other.m_DefaultPivotSpace &&
                   m_DefaultPivotAlignment == other.m_DefaultPivotAlignment &&
                   m_CustomPivotPosition == other.m_CustomPivotPosition &&
                   m_MosaicPadding == other.m_MosaicPadding &&
                   m_SpritePadding == other.m_SpritePadding &&
                   m_GenerateModelPrefab == other.m_GenerateModelPrefab &&
                   m_GenerateAnimationClips == other.m_GenerateAnimationClips &&
                   m_AddSortingGroup == other.m_AddSortingGroup &&
                   m_AddShadowCasters == other.m_AddShadowCasters;
        }

        public override bool Equals(object obj) => obj is AsepriteImporterSettings other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)m_FileImportMode;
                hash = (hash * 397) ^ m_ImportHiddenLayers.GetHashCode();
                hash = (hash * 397) ^ (int)m_LayerImportMode;
                hash = (hash * 397) ^ (int)m_DefaultPivotSpace;
                hash = (hash * 397) ^ (int)m_DefaultPivotAlignment;
                hash = (hash * 397) ^ m_CustomPivotPosition.GetHashCode();
                hash = (hash * 397) ^ (int)m_MosaicPadding;
                hash = (hash * 397) ^ (int)m_SpritePadding;
                hash = (hash * 397) ^ m_GenerateModelPrefab.GetHashCode();
                hash = (hash * 397) ^ m_GenerateAnimationClips.GetHashCode();
                hash = (hash * 397) ^ m_AddSortingGroup.GetHashCode();
                hash = (hash * 397) ^ m_AddShadowCasters.GetHashCode();
                return hash;
            }
        }
    }
}
#endif
