// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

namespace Unity.AI.Navigation
{
    public enum CollectObjects
    {
        All = 0,
        Volume = 1,
        Children = 2,
        MarkedWithModifier = 3,
    }

    [AddComponentMenu("Navigation/NavMesh Surface", 30)]
    [DefaultExecutionOrder(-102)]
    [ExecuteAlways]
    [HelpURL(HelpUrls.NavMeshSurface)]
    public class NavMeshSurface : MonoBehaviour
    {
        const int k_NotWalkableArea = 1;

        [SerializeField, HideInInspector]
        byte m_SerializedVersion = 0;

        [SerializeField]
        int m_AgentTypeID;

        [SerializeField]
        CollectObjects m_CollectObjects = CollectObjects.All;

        [SerializeField]
        Vector3 m_Size = new Vector3(10.0f, 10.0f, 10.0f);

        [SerializeField]
        Vector3 m_Center = new Vector3(0.0f, 2.0f, 0.0f);

        [SerializeField]
        LayerMask m_LayerMask = ~0;

        [SerializeField]
        NavMeshCollectGeometry m_UseGeometry = NavMeshCollectGeometry.RenderMeshes;

        [SerializeField]
        int m_DefaultArea;

        [SerializeField]
        bool m_GenerateLinks;

        [SerializeField]
        bool m_IgnoreNavMeshAgent = true;

        [SerializeField]
        bool m_IgnoreNavMeshObstacle = true;

        [SerializeField]
        bool m_OverrideTileSize;

        [SerializeField]
        int m_TileSize = 256;

        [SerializeField]
        bool m_OverrideVoxelSize;

        [SerializeField]
        float m_VoxelSize = 0.5f / 3.0f;

        [SerializeField]
        float m_MinRegionArea = 2.0f;

        [FormerlySerializedAs("m_BakedNavMeshData")]
        [SerializeField]
        NavMeshData m_NavMeshData;

        [SerializeField]
        bool m_BuildHeightMesh;

        NavMeshDataInstance m_NavMeshDataInstance;
        Vector3 m_LastPosition = Vector3.zero;
        Quaternion m_LastRotation = Quaternion.identity;

        static readonly List<NavMeshSurface> s_NavMeshSurfaces = new List<NavMeshSurface>();

        // Reusable scratch buffers for baking/updating (cleared in finally to prevent retaining references).
        static bool s_ScratchInUse;
        static readonly List<NavMeshBuildSource> s_SourcesScratch = new List<NavMeshBuildSource>(64);
        static readonly List<NavMeshBuildMarkup> s_MarkupsScratch = new List<NavMeshBuildMarkup>(16);
        static readonly List<NavMeshModifier> s_ModifiersScratch = new List<NavMeshModifier>(16);
        static readonly List<NavMeshModifierVolume> s_VolumesScratch = new List<NavMeshModifierVolume>(16);
        static readonly List<NavMeshModifierVolume> s_MatchingVolumesScratch = new List<NavMeshModifierVolume>(16);

        sealed class ModifierVolumePrecedenceComparer : IComparer<NavMeshModifierVolume>
        {
            public static readonly ModifierVolumePrecedenceComparer Instance = new ModifierVolumePrecedenceComparer();

            public int Compare(NavMeshModifierVolume a, NavMeshModifierVolume b)
            {
                int keyA = a.area == k_NotWalkableArea ? int.MaxValue : a.area;
                int keyB = b.area == k_NotWalkableArea ? int.MaxValue : b.area;
                return keyA.CompareTo(keyB);
            }
        }

        public static List<NavMeshSurface> activeSurfaces => s_NavMeshSurfaces;

        public int agentTypeID
        {
            get => m_AgentTypeID;
            set => m_AgentTypeID = value;
        }

        public CollectObjects collectObjects
        {
            get => m_CollectObjects;
            set => m_CollectObjects = value;
        }

        public Vector3 size
        {
            get => m_Size;
            set => m_Size = value;
        }

        public Vector3 center
        {
            get => m_Center;
            set => m_Center = value;
        }

        public LayerMask layerMask
        {
            get => m_LayerMask;
            set => m_LayerMask = value;
        }

        public NavMeshCollectGeometry useGeometry
        {
            get => m_UseGeometry;
            set => m_UseGeometry = value;
        }

        public int defaultArea
        {
            get => m_DefaultArea;
            set => m_DefaultArea = value;
        }

        public bool ignoreNavMeshAgent
        {
            get => m_IgnoreNavMeshAgent;
            set => m_IgnoreNavMeshAgent = value;
        }

        public bool ignoreNavMeshObstacle
        {
            get => m_IgnoreNavMeshObstacle;
            set => m_IgnoreNavMeshObstacle = value;
        }

        public bool overrideTileSize
        {
            get => m_OverrideTileSize;
            set => m_OverrideTileSize = value;
        }

        public int tileSize
        {
            get => m_TileSize;
            set => m_TileSize = value;
        }

        public bool overrideVoxelSize
        {
            get => m_OverrideVoxelSize;
            set => m_OverrideVoxelSize = value;
        }

        public float voxelSize
        {
            get => m_VoxelSize;
            set => m_VoxelSize = value;
        }

        public float minRegionArea
        {
            get => m_MinRegionArea;
            set => m_MinRegionArea = value;
        }

        public bool buildHeightMesh
        {
            get => m_BuildHeightMesh;
            set => m_BuildHeightMesh = value;
        }

        public NavMeshData navMeshData
        {
            get => m_NavMeshData;
            set => m_NavMeshData = value;
        }

        internal bool generateLinks
        {
            get => m_GenerateLinks;
            set => m_GenerateLinks = value;
        }

        void OnEnable()
        {
            Register(this);
            AddData();
        }

        void OnDisable()
        {
            RemoveData();
            Unregister(this);
        }

        public void AddData()
        {
            if (m_NavMeshDataInstance.valid)
                return;

            if (m_NavMeshData != null)
            {
                m_NavMeshDataInstance = NavMesh.AddNavMeshData(m_NavMeshData, transform.position, transform.rotation);
                m_NavMeshDataInstance.owner = this;
            }

            m_LastPosition = transform.position;
            m_LastRotation = transform.rotation;
        }

        public void RemoveData()
        {
            m_NavMeshDataInstance.Remove();
            m_NavMeshDataInstance = default;
        }

        public NavMeshBuildSettings GetBuildSettings()
        {
            var buildSettings = NavMesh.GetSettingsByID(m_AgentTypeID);
            buildSettings.agentTypeID = m_AgentTypeID;
            buildSettings.overrideTileSize = m_OverrideTileSize;
            buildSettings.tileSize = m_TileSize;
            buildSettings.overrideVoxelSize = m_OverrideVoxelSize;
            buildSettings.voxelSize = m_VoxelSize;
            buildSettings.minRegionArea = m_MinRegionArea;
            buildSettings.buildHeightMesh = m_BuildHeightMesh;
            return buildSettings;
        }

        public void BuildNavMesh()
        {
            bool acquiredScratch = !s_ScratchInUse;
            List<NavMeshBuildSource> sources;
            List<NavMeshBuildMarkup> markups;
            List<NavMeshModifier> modifiers;
            List<NavMeshModifierVolume> volumes;
            List<NavMeshModifierVolume> matchingVolumes;

            if (acquiredScratch)
            {
                s_ScratchInUse = true;
                sources = s_SourcesScratch;
                markups = s_MarkupsScratch;
                modifiers = s_ModifiersScratch;
                volumes = s_VolumesScratch;
                matchingVolumes = s_MatchingVolumesScratch;
            }
            else
            {
                sources = new List<NavMeshBuildSource>();
                markups = new List<NavMeshBuildMarkup>();
                modifiers = new List<NavMeshModifier>();
                volumes = new List<NavMeshModifierVolume>();
                matchingVolumes = new List<NavMeshModifierVolume>();
            }

            try
            {
                var buildSettings = GetBuildSettings();
                CollectSourcesInternal(in buildSettings, sources, markups, modifiers, volumes, matchingVolumes);
                var localBounds = ComputeLocalBuildBounds(sources);
                var data = NavMeshBuilder.BuildNavMeshData(buildSettings, sources, localBounds, transform.position, transform.rotation);
                if (data != null)
                {
                    data.name = gameObject.name;
                    RemoveData();
                    m_NavMeshData = data;
                    if (isActiveAndEnabled)
                        AddData();
                }
            }
            finally
            {
                sources.Clear();
                markups.Clear();
                modifiers.Clear();
                volumes.Clear();
                matchingVolumes.Clear();
                if (acquiredScratch)
                    s_ScratchInUse = false;
            }
        }

        public AsyncOperation UpdateNavMesh(NavMeshData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            bool acquiredScratch = !s_ScratchInUse;
            List<NavMeshBuildSource> sources;
            List<NavMeshBuildMarkup> markups;
            List<NavMeshModifier> modifiers;
            List<NavMeshModifierVolume> volumes;
            List<NavMeshModifierVolume> matchingVolumes;

            if (acquiredScratch)
            {
                s_ScratchInUse = true;
                sources = s_SourcesScratch;
                markups = s_MarkupsScratch;
                modifiers = s_ModifiersScratch;
                volumes = s_VolumesScratch;
                matchingVolumes = s_MatchingVolumesScratch;
            }
            else
            {
                sources = new List<NavMeshBuildSource>();
                markups = new List<NavMeshBuildMarkup>();
                modifiers = new List<NavMeshModifier>();
                volumes = new List<NavMeshModifierVolume>();
                matchingVolumes = new List<NavMeshModifierVolume>();
            }

            try
            {
                var buildSettings = GetBuildSettings();
                CollectSourcesInternal(in buildSettings, sources, markups, modifiers, volumes, matchingVolumes);
                var localBounds = ComputeLocalBuildBounds(sources);
                return NavMeshBuilder.UpdateNavMeshDataAsync(data, buildSettings, sources, localBounds);
            }
            finally
            {
                sources.Clear();
                markups.Clear();
                modifiers.Clear();
                volumes.Clear();
                matchingVolumes.Clear();
                if (acquiredScratch)
                    s_ScratchInUse = false;
            }
        }

        void CollectSourcesInternal(
            in NavMeshBuildSettings buildSettings,
            List<NavMeshBuildSource> sources,
            List<NavMeshBuildMarkup> markups,
            List<NavMeshModifier> modifiersBuffer,
            List<NavMeshModifierVolume> volumesBuffer,
            List<NavMeshModifierVolume> matchingVolumes)
        {
            sources.Clear();
            markups.Clear();
            modifiersBuffer.Clear();
            volumesBuffer.Clear();
            matchingVolumes.Clear();

            bool restrictToScene = false;
#if UNITY_EDITOR
            var stageHandle = UnityEditor.SceneManagement.StageUtility.GetStageHandle(gameObject);
            if (stageHandle != UnityEditor.SceneManagement.StageUtility.GetMainStageHandle())
                restrictToScene = true;
#endif
            var ownScene = gameObject.scene;

            // 1. Build markups from active NavMeshModifier components.
            List<NavMeshModifier> modifierSource;
            if (m_CollectObjects == CollectObjects.Children)
            {
                GetComponentsInChildren(false, modifiersBuffer);
                modifierSource = modifiersBuffer;
            }
            else
            {
                modifierSource = NavMeshModifier.activeModifiers;
            }

            int modCount = modifierSource.Count;
            for (int i = 0; i < modCount; i++)
            {
                var mod = modifierSource[i];
                if (mod == null || !mod.isActiveAndEnabled)
                    continue;
                if (restrictToScene && mod.gameObject.scene != ownScene)
                    continue;
                if (!mod.AffectsAgentType(m_AgentTypeID))
                    continue;

                var markup = new NavMeshBuildMarkup
                {
                    root = mod.transform,
                    overrideArea = mod.overrideArea,
                    area = mod.area,
                    overrideIgnore = true,
                    ignoreFromBuild = mod.ignoreFromBuild,
                    overrideGenerateLinks = mod.overrideGenerateLinks,
                    generateLinks = mod.generateLinks,
                    applyToChildren = mod.applyToChildren,
                };
                markups.Add(markup);
            }

            // 2. Collect scene geometry sources via engine NavMeshBuilder.
            Bounds volumeWorldBounds = default;
            bool hasVolumeWorldBounds = false;
            if (m_CollectObjects == CollectObjects.Volume)
            {
                var localToWorld = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
                float effectiveVoxelSize = buildSettings.overrideVoxelSize
                    ? buildSettings.voxelSize
                    : buildSettings.agentRadius / 3.0f;
                float borderMargin = effectiveVoxelSize > 1e-4f
                    ? (Mathf.Ceil(buildSettings.agentRadius / effectiveVoxelSize) + 3.0f) * effectiveVoxelSize
                    : Mathf.Max(0.0f, buildSettings.agentRadius);
                Vector3 expandedSize = Abs(m_Size) + new Vector3(borderMargin * 2.0f, borderMargin * 2.0f, borderMargin * 2.0f);
                volumeWorldBounds = TransformBounds(localToWorld, new Bounds(m_Center, expandedSize));
                hasVolumeWorldBounds = true;
            }

#if UNITY_EDITOR
            if (restrictToScene)
            {
                if (m_CollectObjects == CollectObjects.Volume)
                {
                    UnityEditor.AI.NavMeshEditorHelpers.CollectSourcesInStage(
                        volumeWorldBounds, m_LayerMask, m_UseGeometry, m_DefaultArea,
                        m_GenerateLinks, markups, false, ownScene, sources);
                }
                else
                {
                    Transform root = m_CollectObjects == CollectObjects.Children ? transform : null;
                    bool onlyMarked = m_CollectObjects == CollectObjects.MarkedWithModifier;
                    UnityEditor.AI.NavMeshEditorHelpers.CollectSourcesInStage(
                        root, m_LayerMask, m_UseGeometry, m_DefaultArea,
                        m_GenerateLinks, markups, onlyMarked, ownScene, sources);
                }
            }
            else
#endif
            {
                if (m_CollectObjects == CollectObjects.Volume)
                {
                    NavMeshBuilder.CollectSources(
                        volumeWorldBounds, m_LayerMask, m_UseGeometry, m_DefaultArea,
                        m_GenerateLinks, markups, false, sources);
                }
                else
                {
                    Transform root = m_CollectObjects == CollectObjects.Children ? transform : null;
                    bool onlyMarked = m_CollectObjects == CollectObjects.MarkedWithModifier;
                    NavMeshBuilder.CollectSources(
                        root, m_LayerMask, m_UseGeometry, m_DefaultArea,
                        m_GenerateLinks, markups, onlyMarked, sources);
                }
            }

            // 3. Exclude GameObjects carrying NavMeshAgent / NavMeshObstacle when requested.
            if (m_IgnoreNavMeshAgent || m_IgnoreNavMeshObstacle)
            {
                int writeIdx = 0;
                int srcCount = sources.Count;
                for (int i = 0; i < srcCount; i++)
                {
                    var src = sources[i];
                    var comp = src.component;
                    if (comp != null)
                    {
                        var go = comp.gameObject;
                        if (m_IgnoreNavMeshAgent && go.GetComponent<NavMeshAgent>() != null)
                            continue;
                        if (m_IgnoreNavMeshObstacle && go.GetComponent<NavMeshObstacle>() != null)
                            continue;
                    }
                    sources[writeIdx++] = src;
                }
                if (writeIdx < srcCount)
                    sources.RemoveRange(writeIdx, srcCount - writeIdx);
            }

            // 4. Append active NavMeshModifierVolume sources sorted by area precedence.
            AppendModifierVolumes(sources, volumesBuffer, matchingVolumes, restrictToScene, ownScene, hasVolumeWorldBounds, volumeWorldBounds);
        }

        void AppendModifierVolumes(
            List<NavMeshBuildSource> sources,
            List<NavMeshModifierVolume> volumesBuffer,
            List<NavMeshModifierVolume> matchingVolumes,
            bool restrictToScene,
            UnityEngine.SceneManagement.Scene ownScene,
            bool hasVolumeWorldBounds,
            Bounds volumeWorldBounds)
        {
            List<NavMeshModifierVolume> volumeSource;
            if (m_CollectObjects == CollectObjects.Children)
            {
                GetComponentsInChildren(false, volumesBuffer);
                volumeSource = volumesBuffer;
            }
            else
            {
                volumeSource = NavMeshModifierVolume.activeModifiers;
            }

            int volCount = volumeSource.Count;
            for (int i = 0; i < volCount; i++)
            {
                var vol = volumeSource[i];
                if (vol == null || !vol.isActiveAndEnabled)
                    continue;
                if (restrictToScene && vol.gameObject.scene != ownScene)
                    continue;
                if ((m_LayerMask.value & (1 << vol.gameObject.layer)) == 0)
                    continue;
                if (!vol.AffectsAgentType(m_AgentTypeID))
                    continue;

                if (hasVolumeWorldBounds)
                {
                    var volTransform = vol.transform;
                    var worldCenter = volTransform.TransformPoint(vol.center);
                    var worldScale = Abs(volTransform.lossyScale);
                    var worldSize = Vector3.Scale(Abs(vol.size), worldScale);
                    var volMatrix = Matrix4x4.TRS(worldCenter, volTransform.rotation, Vector3.one);
                    var volWorldBounds = TransformBounds(volMatrix, new Bounds(Vector3.zero, worldSize));
                    if (!volumeWorldBounds.Intersects(volWorldBounds))
                        continue;
                }

                matchingVolumes.Add(vol);
            }

            if (matchingVolumes.Count > 1)
                matchingVolumes.Sort(ModifierVolumePrecedenceComparer.Instance);

            int matchCount = matchingVolumes.Count;
            for (int i = 0; i < matchCount; i++)
            {
                var vol = matchingVolumes[i];
                var volTransform = vol.transform;
                var worldCenter = volTransform.TransformPoint(vol.center);
                var worldScale = Abs(volTransform.lossyScale);
                var worldSize = Vector3.Scale(Abs(vol.size), worldScale);

                var src = new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = Matrix4x4.TRS(worldCenter, volTransform.rotation, Vector3.one),
                    size = worldSize,
                    area = vol.area,
                    component = vol,
                };
                sources.Add(src);
            }
        }

        Bounds ComputeLocalBuildBounds(List<NavMeshBuildSource> sources)
        {
            if (m_CollectObjects == CollectObjects.Volume)
                return new Bounds(m_Center, Abs(m_Size));

            Matrix4x4 worldToLocal = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
            Bounds result = default;
            bool hasBounds = false;

            int count = sources.Count;
            for (int i = 0; i < count; i++)
            {
                var src = sources[i];
                if (src.shape == NavMeshBuildSourceShape.ModifierBox)
                    continue;

                Bounds srcLocalBounds;
                switch (src.shape)
                {
                    case NavMeshBuildSourceShape.Mesh:
                    {
                        var mesh = src.sourceObject as Mesh;
                        if (mesh == null)
                            continue;
                        srcLocalBounds = TransformBounds(worldToLocal * src.transform, mesh.bounds);
                        break;
                    }
                    case NavMeshBuildSourceShape.Terrain:
                    {
#if NMC_CAN_ACCESS_TERRAIN
                        var td = src.sourceObject as TerrainData;
                        Vector3 tSize = td != null ? td.size : src.size;
#else
                        Vector3 tSize = src.size;
#endif
                        srcLocalBounds = TransformBounds(worldToLocal * src.transform, new Bounds(0.5f * tSize, tSize));
                        break;
                    }
                    case NavMeshBuildSourceShape.Box:
                    case NavMeshBuildSourceShape.Sphere:
                    case NavMeshBuildSourceShape.Capsule:
                    {
                        srcLocalBounds = TransformBounds(worldToLocal * src.transform, new Bounds(Vector3.zero, Abs(src.size)));
                        break;
                    }
                    default:
                        continue;
                }

                if (!hasBounds)
                {
                    result = srcLocalBounds;
                    hasBounds = true;
                }
                else
                {
                    result.Encapsulate(srcLocalBounds);
                }
            }

            if (!hasBounds)
                return new Bounds();

            return result;
        }

        internal static Vector3 Abs(Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        internal static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
        {
            Vector3 center = matrix.MultiplyPoint3x4(localBounds.center);
            Vector3 ext = localBounds.extents;

            Vector3 axisX = new Vector3(Mathf.Abs(matrix.m00), Mathf.Abs(matrix.m10), Mathf.Abs(matrix.m20));
            Vector3 axisY = new Vector3(Mathf.Abs(matrix.m01), Mathf.Abs(matrix.m11), Mathf.Abs(matrix.m21));
            Vector3 axisZ = new Vector3(Mathf.Abs(matrix.m02), Mathf.Abs(matrix.m12), Mathf.Abs(matrix.m22));

            Vector3 worldExt = axisX * ext.x + axisY * ext.y + axisZ * ext.z;
            return new Bounds(center, worldExt * 2.0f);
        }

        bool HasTransformChanged()
        {
            return m_LastPosition != transform.position || m_LastRotation != transform.rotation;
        }

        void UpdateDataIfTransformChanged()
        {
            if (HasTransformChanged())
            {
                RemoveData();
                AddData();
            }
        }

        static void Register(NavMeshSurface surface)
        {
            if (s_NavMeshSurfaces.Count == 0)
                NavMesh.onPreUpdate += UpdateActive;

            if (!s_NavMeshSurfaces.Contains(surface))
                s_NavMeshSurfaces.Add(surface);
        }

        static void Unregister(NavMeshSurface surface)
        {
            if (s_NavMeshSurfaces.Remove(surface) && s_NavMeshSurfaces.Count == 0)
                NavMesh.onPreUpdate -= UpdateActive;
        }

        static void UpdateActive()
        {
            for (int i = s_NavMeshSurfaces.Count - 1; i >= 0; i--)
            {
                var surface = s_NavMeshSurfaces[i];
                if (surface == null)
                {
                    s_NavMeshSurfaces.RemoveAt(i);
                    continue;
                }

                surface.UpdateDataIfTransformChanged();
            }

            if (s_NavMeshSurfaces.Count == 0)
                NavMesh.onPreUpdate -= UpdateActive;
        }
    }
}
