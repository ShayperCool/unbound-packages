using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.U2D;

namespace UnityEngine.Rendering.Universal
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed partial class Light2D : Light2DBase, ISerializationCallbackReceiver
    {
        internal static readonly List<Light2D> s_ActiveLights = new List<Light2D>(16);

        [SerializeField] private ComponentVersions m_ComponentVersion = ComponentVersions.Version_2;
        [SerializeField] private LightType m_LightType = LightType.Point;
        [SerializeField, FormerlySerializedAs("m_LightOperationIndex")] private int m_BlendStyleIndex = 0;
        [SerializeField] private float m_FalloffIntensity = 0.5f;
        [SerializeField] private Color m_Color = Color.white;
        [SerializeField] private float m_Intensity = 1.0f;
        [SerializeField, FormerlySerializedAs("m_LightVolumeOpacity")] private float m_LightVolumeIntensity = 1.0f;
        [SerializeField, FormerlySerializedAs("m_LightVolumeIntensityEnabled")] private bool m_LightVolumeEnabled = false;
        [SerializeField] private int[] m_ApplyToSortingLayers = new[] { 0 };
        [SerializeField] private Sprite m_LightCookieSprite = null;
        [SerializeField, FormerlySerializedAs("m_LightCookieSprite")] private Sprite m_DeprecatedPointLightCookieSprite = null;
        [SerializeField] private int m_LightOrder = 0;
        [SerializeField] private bool m_AlphaBlendOnOverlap = false;
        [SerializeField] private OverlapOperation m_OverlapOperation = OverlapOperation.Additive;
        [SerializeField, FormerlySerializedAs("m_PointLightDistance")] private float m_NormalMapDistance = 3.0f;
        [SerializeField, FormerlySerializedAs("m_PointLightQuality")] private NormalMapQuality m_NormalMapQuality = NormalMapQuality.Disabled;
        [SerializeField] private bool m_UseNormalMap = false;
        [SerializeField, FormerlySerializedAs("m_ShadowIntensityEnabled")] private bool m_ShadowsEnabled = false;
        [SerializeField] private float m_ShadowIntensity = 0.75f;
        [SerializeField] private float m_ShadowSoftness = 0.3f;
        [SerializeField] private float m_ShadowSoftnessFalloffIntensity = 0.5f;
        [SerializeField] private bool m_ShadowVolumeIntensityEnabled = false;
        [SerializeField] private float m_ShadowVolumeIntensity = 0.75f;
        [SerializeField] private Bounds m_LocalBounds;
        [SerializeField] private float m_PointLightInnerAngle = 360.0f;
        [SerializeField] private float m_PointLightOuterAngle = 360.0f;
        [SerializeField] private float m_PointLightInnerRadius = 0.0f;
        [SerializeField] private float m_PointLightOuterRadius = 1.0f;
        [SerializeField] private int m_ShapeLightParametricSides = 5;
        [SerializeField] private float m_ShapeLightParametricAngleOffset = 0.0f;
        [SerializeField] private float m_ShapeLightParametricRadius = 1.0f;
        [SerializeField] private float m_ShapeLightFalloffSize = 0.5f;
        [SerializeField] private Vector2 m_ShapeLightFalloffOffset = Vector2.zero;
        [SerializeField] private Vector3[] m_ShapePath = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f),
        };

        public LightType lightType { get => m_LightType; set => m_LightType = value; }
        public int blendStyleIndex { get => m_BlendStyleIndex; set => m_BlendStyleIndex = Mathf.Clamp(value, 0, 3); }
        public float falloffIntensity { get => m_FalloffIntensity; set => m_FalloffIntensity = Mathf.Clamp01(value); }
        public Color color { get => m_Color; set => m_Color = value; }
        public float intensity { get => m_Intensity; set => m_Intensity = value; }
        public float volumeIntensity { get => m_LightVolumeIntensity; set => m_LightVolumeIntensity = Mathf.Clamp01(value); }
        public bool volumeIntensityEnabled { get => m_LightVolumeEnabled; set => m_LightVolumeEnabled = value; }
        public float volumeOpacity => m_LightVolumeIntensity;
        public bool volumetricEnabled { get => m_LightVolumeEnabled; set => m_LightVolumeEnabled = value; }
        public bool volumetricShadowsEnabled { get => m_ShadowVolumeIntensityEnabled; set => m_ShadowVolumeIntensityEnabled = value; }
        public bool renderVolumetricShadows => m_ShadowVolumeIntensityEnabled && m_ShadowVolumeIntensity > 0f;
        public Sprite lightCookieSprite
        {
            get => m_LightCookieSprite != null ? m_LightCookieSprite : m_DeprecatedPointLightCookieSprite;
            set => m_LightCookieSprite = value;
        }
        public int lightOrder { get => m_LightOrder; set => m_LightOrder = value; }
        public bool alphaBlendOnOverlap => m_OverlapOperation == OverlapOperation.AlphaBlend;
        public OverlapOperation overlapOperation { get => m_OverlapOperation; set => m_OverlapOperation = value; }
        public float normalMapDistance => m_NormalMapDistance;
        public NormalMapQuality normalMapQuality => m_NormalMapQuality;
        public float pointLightDistance => m_NormalMapDistance;
        public NormalMapQuality pointLightQuality => m_NormalMapQuality;
        public bool shadowsEnabled { get => m_ShadowsEnabled; set => m_ShadowsEnabled = value; }
        public float shadowIntensity { get => m_ShadowIntensity; set => m_ShadowIntensity = Mathf.Clamp01(value); }
        public float shadowSoftness { get => m_ShadowSoftness; set => m_ShadowSoftness = Mathf.Clamp01(value); }
        public float shadowSoftnessFalloffIntensity { get => m_ShadowSoftnessFalloffIntensity; set => m_ShadowSoftnessFalloffIntensity = Mathf.Clamp01(value); }
        public float shadowVolumeIntensity { get => m_ShadowVolumeIntensity; set => m_ShadowVolumeIntensity = Mathf.Clamp01(value); }
        public float pointLightInnerAngle { get => m_PointLightInnerAngle; set => m_PointLightInnerAngle = value; }
        public float pointLightOuterAngle { get => m_PointLightOuterAngle; set => m_PointLightOuterAngle = value; }
        public float pointLightInnerRadius { get => m_PointLightInnerRadius; set => m_PointLightInnerRadius = value; }
        public float pointLightOuterRadius { get => m_PointLightOuterRadius; set => m_PointLightOuterRadius = value; }
        public int shapeLightParametricSides => m_ShapeLightParametricSides;
        public float shapeLightParametricAngleOffset => m_ShapeLightParametricAngleOffset;
        public float shapeLightParametricRadius => m_ShapeLightParametricRadius;
        public float shapeLightFalloffSize { get => m_ShapeLightFalloffSize; set => m_ShapeLightFalloffSize = Mathf.Max(0f, value); }
        internal Vector2 shapeLightFalloffOffset => m_ShapeLightFalloffOffset;
        public Vector3[] shapePath => m_ShapePath;
        public int[] targetSortingLayers { get => m_ApplyToSortingLayers; set => m_ApplyToSortingLayers = value; }

        public Light2D() { }

        public void SetShapePath(Vector3[] path)
        {
            m_ShapePath = path;
        }

        public bool AddTargetSortingLayer(int layerID)
        {
            if (m_ApplyToSortingLayers == null)
            {
                m_ApplyToSortingLayers = new[] { layerID };
                return true;
            }
            for (int i = 0; i < m_ApplyToSortingLayers.Length; i++)
                if (m_ApplyToSortingLayers[i] == layerID) return false;
            var next = new int[m_ApplyToSortingLayers.Length + 1];
            Array.Copy(m_ApplyToSortingLayers, next, m_ApplyToSortingLayers.Length);
            next[m_ApplyToSortingLayers.Length] = layerID;
            m_ApplyToSortingLayers = next;
            return true;
        }

        public bool AddTargetSortingLayer(string layerName) => AddTargetSortingLayer(SortingLayer.NameToID(layerName));

        public bool RemoveTargetSortingLayer(int layerID)
        {
            if (m_ApplyToSortingLayers == null) return false;
            int idx = Array.IndexOf(m_ApplyToSortingLayers, layerID);
            if (idx < 0) return false;
            var next = new int[m_ApplyToSortingLayers.Length - 1];
            if (idx > 0) Array.Copy(m_ApplyToSortingLayers, 0, next, 0, idx);
            if (idx < next.Length) Array.Copy(m_ApplyToSortingLayers, idx + 1, next, idx, next.Length - idx);
            m_ApplyToSortingLayers = next;
            return true;
        }

        public bool RemoveTargetSortingLayer(string layerName) => RemoveTargetSortingLayer(SortingLayer.NameToID(layerName));

        private void OnEnable()
        {
            if (!s_ActiveLights.Contains(this))
                s_ActiveLights.Add(this);
        }

        private void OnDisable()
        {
            s_ActiveLights.Remove(this);
        }

        private void OnDestroy()
        {
            s_ActiveLights.Remove(this);
        }

        internal int GetTopMostLitLayer()
        {
            int topValue = int.MinValue;
            if (m_ApplyToSortingLayers != null)
            {
                for (int i = 0; i < m_ApplyToSortingLayers.Length; i++)
                {
                    int id = m_ApplyToSortingLayers[i];
                    if (SortingLayer.IsValid(id))
                    {
                        int v = SortingLayer.GetLayerValueFromID(id);
                        if (v > topValue)
                            topValue = v;
                    }
                }
            }
            return topValue != int.MinValue ? topValue : 0;
        }

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize()
        {
            m_BlendStyleIndex = Mathf.Clamp(m_BlendStyleIndex, 0, 3);
            if (m_ComponentVersion == ComponentVersions.Version_Unserialized)
            {
                if (m_AlphaBlendOnOverlap)
                    m_OverlapOperation = OverlapOperation.AlphaBlend;
                if (!m_UseNormalMap)
                    m_NormalMapQuality = NormalMapQuality.Disabled;
                if (m_ShadowIntensity > 0f)
                    m_ShadowsEnabled = true;
                if (m_LightVolumeIntensity > 0f)
                    m_LightVolumeEnabled = true;
                if (m_ShadowVolumeIntensity > 0f)
                    m_ShadowVolumeIntensityEnabled = true;
                if (m_LightCookieSprite == null && m_DeprecatedPointLightCookieSprite != null)
                    m_LightCookieSprite = m_DeprecatedPointLightCookieSprite;
                m_ComponentVersion = ComponentVersions.Version_2;
            }
        }

        internal enum ComponentVersions { Version_Unserialized = 0, Version_1 = 1, Version_2 = 2 }
        public enum DeprecatedLightType { Parametric = 0 }
        public enum LightType { Parametric = 0, Freeform = 1, Sprite = 2, Point = 3, Global = 4 }
        public enum NormalMapQuality { Disabled = 2, Fast = 0, Accurate = 1 }
        public enum OverlapOperation { Additive = 0, AlphaBlend = 1 }
    }
}
