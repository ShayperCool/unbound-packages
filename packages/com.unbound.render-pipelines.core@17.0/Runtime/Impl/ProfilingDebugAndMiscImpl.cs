// Clean-room ProfilingSampler, ProfilingScope, DebugManager, DebugUI, LightAnchor,
// LensFlareDataElementSRP, and ProbeReferenceVolume implementations.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Profiling;

namespace UnityEngine.Rendering
{
    public partial class ProfilingSampler
    {
        private static class EnumSamplerCache<TEnum> where TEnum : Enum
        {
            private static readonly Dictionary<TEnum, ProfilingSampler> s_Map = Build();

            private static Dictionary<TEnum, ProfilingSampler> Build()
            {
                var values = (TEnum[])Enum.GetValues(typeof(TEnum));
                var map = new Dictionary<TEnum, ProfilingSampler>(values.Length);
                string prefix = typeof(TEnum).Name + ".";
                for (int i = 0; i < values.Length; i++)
                {
                    var v = values[i];
                    if (!map.ContainsKey(v))
                        map[v] = new ProfilingSampler(prefix + v.ToString());
                }
                return map;
            }

            public static ProfilingSampler Get(TEnum marker)
            {
                if (s_Map.TryGetValue(marker, out var sampler))
                    return sampler;
                sampler = new ProfilingSampler(marker.ToString());
                s_Map[marker] = sampler;
                return sampler;
            }
        }

        private readonly string m_Name;
        private readonly CustomSampler m_Sampler;

        public string name => m_Name;

        public ProfilingSampler(string name)
        {
            m_Name = name ?? string.Empty;
            m_Sampler = CustomSampler.Create(m_Name);
        }

        public static ProfilingSampler Get<TEnum>(TEnum marker) where TEnum : Enum
            => EnumSamplerCache<TEnum>.Get(marker);

        public void Begin(CommandBuffer cmd)
        {
            if (cmd != null && m_Sampler != null)
                cmd.BeginSample(m_Sampler);
        }

        public void End(CommandBuffer cmd)
        {
            if (cmd != null && m_Sampler != null)
                cmd.EndSample(m_Sampler);
        }
    }

    public partial struct ProfilingScope : IDisposable
    {
        private readonly CommandBuffer m_Cmd;
        private readonly ProfilingSampler m_Sampler;

        public ProfilingScope(ProfilingSampler sampler)
        {
            m_Cmd = null;
            m_Sampler = sampler;
        }

        public ProfilingScope(CommandBuffer cmd, ProfilingSampler sampler)
        {
            m_Cmd = cmd;
            m_Sampler = sampler;
            m_Sampler?.Begin(m_Cmd);
        }

        public ProfilingScope(BaseCommandBuffer cmd, ProfilingSampler sampler)
            : this(cmd?.m_WrappedCommandBuffer, sampler)
        {
        }

        public void Dispose()
        {
            m_Sampler?.End(m_Cmd);
        }
    }

    public sealed partial class DebugManager
    {
        private static readonly Lazy<DebugManager> s_Instance = new Lazy<DebugManager>(() => new DebugManager());
        public static DebugManager instance => s_Instance.Value;

        private readonly List<DebugUI.Panel> m_Panels = new List<DebugUI.Panel>();
        private readonly ReadOnlyCollection<DebugUI.Panel> m_ReadOnlyPanels;

        private DebugManager()
        {
            m_ReadOnlyPanels = new ReadOnlyCollection<DebugUI.Panel>(m_Panels);
        }

        public ReadOnlyCollection<DebugUI.Panel> panels => m_ReadOnlyPanels;

        public int FindPanelIndex(string displayName)
        {
            for (int i = 0; i < m_Panels.Count; i++)
            {
                if (string.Equals(m_Panels[i].displayName, displayName, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public int PanelIndex(string displayName) => FindPanelIndex(displayName);

        public string PanelDiplayName(int panelIndex)
            => (uint)panelIndex < (uint)m_Panels.Count ? m_Panels[panelIndex].displayName : string.Empty;

        public DebugUI.Panel GetPanel(string displayName, bool createIfNull = false, int groupIndex = 0, bool overrideIfExist = false)
        {
            int idx = FindPanelIndex(displayName);
            if (idx >= 0)
            {
                if (!overrideIfExist)
                    return m_Panels[idx];
                m_Panels.RemoveAt(idx);
            }
            if (!createIfNull && idx < 0)
                return null;
            var panel = new DebugUI.Panel { displayName = displayName, groupIndex = groupIndex };
            m_Panels.Add(panel);
            return panel;
        }

        public void RemovePanel(string displayName)
        {
            int idx = FindPanelIndex(displayName);
            if (idx >= 0)
                m_Panels.RemoveAt(idx);
        }

        public void RemovePanel(DebugUI.Panel panel)
        {
            if (panel != null)
                m_Panels.Remove(panel);
        }

        public void Reset()
        {
            m_Panels.Clear();
        }
    }

    public partial class DebugUI
    {
        public partial class Panel
        {
            private ObservableList<Widget> m_Children = new ObservableList<Widget>();
            public ObservableList<Widget> children
            {
                get => m_Children;
                private set => m_Children = value ?? new ObservableList<Widget>();
            }
            public Panel()
            {
                m_Children = new ObservableList<Widget>();
            }
        }

        public partial class Container
        {
            private ObservableList<Widget> m_Children = new ObservableList<Widget>();
            public ObservableList<Widget> children
            {
                get => m_Children;
                private set => m_Children = value ?? new ObservableList<Widget>();
            }
            public Container()
            {
                m_Children = new ObservableList<Widget>();
            }
            public Container(string id) : this()
            {
                displayName = id;
            }
            public Container(string displayName, ObservableList<Widget> children)
            {
                this.displayName = displayName;
                m_Children = children ?? new ObservableList<Widget>();
            }
        }
    }

    public partial class LensFlareDataElementSRP
    {
        public float localIntensity
        {
            get => m_LocalIntensity;
            set => m_LocalIntensity = Mathf.Max(value, 0f);
        }
        public int count
        {
            get => m_Count;
            set => m_Count = Math.Max(value, 1);
        }
        public float intensityVariation
        {
            get => m_IntensityVariation;
            set => m_IntensityVariation = Mathf.Max(value, 0f);
        }
        public float fallOff
        {
            get => m_FallOff;
            set => m_FallOff = Mathf.Clamp01(value);
        }
        public float edgeOffset
        {
            get => m_EdgeOffset;
            set => m_EdgeOffset = Mathf.Clamp01(value);
        }
        public int sideCount
        {
            get => m_SideCount;
            set => m_SideCount = Math.Max(value, 3);
        }
        public float sdfRoundness
        {
            get => m_SdfRoundness;
            set => m_SdfRoundness = Mathf.Clamp01(value);
        }
    }
}

namespace UnityEngine
{
    public partial class LightAnchor
    {
        public float yaw
        {
            get => m_Yaw;
            set => m_Yaw = value;
        }
        public float pitch
        {
            get => m_Pitch;
            set => m_Pitch = value;
        }
        public float roll
        {
            get => m_Roll;
            set => m_Roll = value;
        }
        public float distance
        {
            get => m_Distance;
            set => m_Distance = Mathf.Max(value, 0f);
        }
        public UpDirection frameSpace
        {
            get => m_FrameSpace;
            set => m_FrameSpace = value;
        }
        public Transform anchorPositionOverride
        {
            get => m_AnchorPositionOverride;
            set => m_AnchorPositionOverride = value;
        }
        public Vector3 anchorPositionOffset
        {
            get => m_AnchorPositionOffset;
            set => m_AnchorPositionOffset = value;
        }
    }
}
