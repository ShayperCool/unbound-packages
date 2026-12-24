using System;
using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    public sealed class PostProcessManager
    {
        static PostProcessManager s_Instance;
        public static PostProcessManager instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = new PostProcessManager();
                return s_Instance;
            }
        }

        const int k_MaxLayerCount = 32;

        readonly Dictionary<int, List<PostProcessVolume>> m_SortedVolumes;
        readonly List<PostProcessVolume> m_Volumes;
        readonly Dictionary<int, bool> m_SortNeeded;
        readonly List<PostProcessEffectSettings> m_BaseSettings;
        readonly List<Collider> m_TempColliders;
        readonly List<PostProcessVolume> m_TempActiveVolumes;

        public readonly Dictionary<Type, PostProcessAttribute> settingsTypes;

        PostProcessManager()
        {
            m_SortedVolumes = new Dictionary<int, List<PostProcessVolume>>();
            m_Volumes = new List<PostProcessVolume>();
            m_SortNeeded = new Dictionary<int, bool>();
            m_BaseSettings = new List<PostProcessEffectSettings>();
            m_TempColliders = new List<Collider>(5);
            m_TempActiveVolumes = new List<PostProcessVolume>(16);
            settingsTypes = new Dictionary<Type, PostProcessAttribute>();
            ReloadBaseTypes();
        }

        void ReloadBaseTypes()
        {
            CleanBaseTypes();
            foreach (var type in RuntimeUtilities.GetAllTypesDerivedFrom<PostProcessEffectSettings>())
            {
                if (type.IsAbstract)
                    continue;

                var attr = type.GetAttribute<PostProcessAttribute>();
                if (attr == null)
                    continue;

                settingsTypes[type] = attr;
            }
        }

        void CleanBaseTypes()
        {
            settingsTypes.Clear();
            for (int i = 0; i < m_BaseSettings.Count; i++)
                RuntimeUtilities.Destroy(m_BaseSettings[i]);
            m_BaseSettings.Clear();
        }

        internal void SetLayerDirty(int layer)
        {
            if (m_SortNeeded.ContainsKey(layer))
                m_SortNeeded[layer] = true;
        }

        internal void UpdateVolumeLayer(PostProcessVolume volume, int prevLayer, int newLayer)
        {
            Unregister(volume, prevLayer);
            Register(volume, newLayer);
        }

        internal void Register(PostProcessVolume volume, int layer)
        {
            if (volume == null)
                return;

            if (!m_Volumes.Contains(volume))
                m_Volumes.Add(volume);

            if (!m_SortedVolumes.TryGetValue(layer, out var list))
            {
                list = new List<PostProcessVolume>();
                m_SortedVolumes[layer] = list;
            }

            if (!list.Contains(volume))
                list.Add(volume);

            m_SortNeeded[layer] = true;
        }

        internal void Unregister(PostProcessVolume volume, int layer)
        {
            if (volume == null)
                return;

            m_Volumes.Remove(volume);

            if (m_SortedVolumes.TryGetValue(layer, out var list))
                list.Remove(volume);
        }

        internal void Unregister(PostProcessVolume volume)
        {
            if (volume == null)
                return;
            Unregister(volume, volume.gameObject.layer);
        }

        List<PostProcessVolume> GrabVolumes(LayerMask mask)
        {
            int maskVal = mask.value;
            m_TempActiveVolumes.Clear();

            for (int layer = 0; layer < k_MaxLayerCount; layer++)
            {
                if ((maskVal & (1 << layer)) == 0)
                    continue;

                if (!m_SortedVolumes.TryGetValue(layer, out var list) || list.Count == 0)
                    continue;

                if (m_SortNeeded.TryGetValue(layer, out bool dirty) && dirty)
                {
                    SortByPriority(list);
                    m_SortNeeded[layer] = false;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    var vol = list[i];
                    if (vol != null)
                        m_TempActiveVolumes.Add(vol);
                }
            }

            if (m_TempActiveVolumes.Count > 1)
                SortByPriority(m_TempActiveVolumes);

            return m_TempActiveVolumes;
        }

        static void SortByPriority(List<PostProcessVolume> volumes)
        {
            // In-place insertion sort: 0 B allocation, optimal for small/nearly-sorted volume lists
            for (int i = 1; i < volumes.Count; i++)
            {
                var cur = volumes[i];
                float curPrio = cur != null ? cur.priority : float.NegativeInfinity;
                int j = i - 1;
                while (j >= 0)
                {
                    var prev = volumes[j];
                    float prevPrio = prev != null ? prev.priority : float.NegativeInfinity;
                    if (prevPrio <= curPrio)
                        break;
                    volumes[j + 1] = prev;
                    j--;
                }
                volumes[j + 1] = cur;
            }
        }

        static void SortSliceByPriority(List<PostProcessVolume> volumes, int startIndex)
        {
            for (int i = startIndex + 1; i < volumes.Count; i++)
            {
                var cur = volumes[i];
                float curPrio = cur != null ? cur.priority : float.NegativeInfinity;
                int j = i - 1;
                while (j >= startIndex)
                {
                    var prev = volumes[j];
                    float prevPrio = prev != null ? prev.priority : float.NegativeInfinity;
                    if (prevPrio <= curPrio)
                        break;
                    volumes[j + 1] = prev;
                    j--;
                }
                volumes[j + 1] = cur;
            }
        }

        public void GetActiveVolumes(PostProcessLayer layer, List<PostProcessVolume> results, bool skipDisabled = true, bool skipZeroWeight = true)
        {
            if (layer == null || results == null)
                return;

            int mask = layer.volumeLayer.value;
            if (mask == 0)
                return;

            var trigger = layer.volumeTrigger;
            bool onlyGlobal = trigger == null;
            Vector3 triggerPos = onlyGlobal ? Vector3.zero : trigger.position;
            int startIndex = results.Count;

            for (int l = 0; l < k_MaxLayerCount; l++)
            {
                if ((mask & (1 << l)) == 0)
                    continue;

                if (!m_SortedVolumes.TryGetValue(l, out var list) || list.Count == 0)
                    continue;

                if (m_SortNeeded.TryGetValue(l, out bool dirty) && dirty)
                {
                    SortByPriority(list);
                    m_SortNeeded[l] = false;
                }

                for (int i = 0; i < list.Count; i++)
                {
                    var volume = list[i];
                    if (volume == null)
                        continue;

                    if (skipDisabled && (!volume.enabled || !volume.gameObject.activeInHierarchy))
                        continue;

                    if (volume.profileRef == null)
                        continue;

                    if (skipZeroWeight && volume.weight <= 0f)
                        continue;

                    if (volume.isGlobal)
                    {
                        results.Add(volume);
                        continue;
                    }

                    if (onlyGlobal)
                        continue;

                    m_TempColliders.Clear();
                    volume.GetComponents(m_TempColliders);
                    if (m_TempColliders.Count == 0)
                        continue;

                    float closestDistanceSqr = float.PositiveInfinity;
                    for (int c = 0; c < m_TempColliders.Count; c++)
                    {
                        var col = m_TempColliders[c];
                        if (!col.enabled)
                            continue;
                        var closest = col.ClosestPoint(triggerPos);
                        var d = ((closest - triggerPos) / 2f).sqrMagnitude;
                        if (d < closestDistanceSqr)
                            closestDistanceSqr = d;
                    }
                    m_TempColliders.Clear();

                    float blendDist = Mathf.Max(0f, volume.blendDistance);
                    float blendDistSqr = blendDist * blendDist;
                    if (closestDistanceSqr <= blendDistSqr)
                        results.Add(volume);
                }
            }

            if (results.Count - startIndex > 1)
                SortSliceByPriority(results, startIndex);
        }

        public PostProcessVolume GetHighestPriorityVolume(PostProcessLayer layer)
        {
            if (layer == null)
                throw new ArgumentNullException(nameof(layer));

            return GetHighestPriorityVolume(layer.volumeLayer);
        }

        public PostProcessVolume GetHighestPriorityVolume(LayerMask mask)
        {
            float highestPriority = float.NegativeInfinity;
            PostProcessVolume output = null;
            int maskVal = mask.value;

            for (int l = 0; l < k_MaxLayerCount; l++)
            {
                if ((maskVal & (1 << l)) == 0)
                    continue;
                if (!m_SortedVolumes.TryGetValue(l, out var list))
                    continue;

                for (int i = 0; i < list.Count; i++)
                {
                    var vol = list[i];
                    if (vol != null && vol.priority > highestPriority)
                    {
                        highestPriority = vol.priority;
                        output = vol;
                    }
                }
            }

            return output;
        }

        public PostProcessVolume QuickVolume(int layer, float priority, params PostProcessEffectSettings[] settings)
        {
            var gameObject = new GameObject
            {
                name = "Quick Volume",
                layer = layer,
                hideFlags = HideFlags.DontSave
            };

            var volume = gameObject.AddComponent<PostProcessVolume>();
            volume.priority = priority;
            volume.isGlobal = true;
            var profile = volume.profile;

            if (settings != null)
            {
                for (int i = 0; i < settings.Length; i++)
                {
                    var s = settings[i];
                    if (s != null)
                        profile.settings.Add(s);
                }
            }

            return volume;
        }

        internal void UpdateSettings(PostProcessLayer postProcessLayer, Camera camera)
        {
            // Reset layer bundles to default settings without allocations
            postProcessLayer.OverrideSettingsToDefaults();

            int mask = postProcessLayer.volumeLayer.value;
            if (mask == 0)
                return;

            var trigger = postProcessLayer.volumeTrigger;
            bool onlyGlobal = trigger == null;
            Vector3 triggerPos = onlyGlobal ? Vector3.zero : trigger.position;

            var volumes = GrabVolumes(postProcessLayer.volumeLayer);

            for (int i = 0; i < volumes.Count; i++)
            {
                var volume = volumes[i];
                if (volume == null || !volume.enabled || !volume.gameObject.activeInHierarchy)
                    continue;

                var profile = volume.profileRef;
                if (profile == null)
                    continue;

                float weight = Mathf.Clamp01(volume.weight);
                if (weight <= 0f)
                    continue;

                float interpFactor;
                if (volume.isGlobal)
                {
                    interpFactor = weight;
                }
                else
                {
                    if (onlyGlobal)
                        continue;

                    m_TempColliders.Clear();
                    volume.GetComponents(m_TempColliders);
                    if (m_TempColliders.Count == 0)
                        continue;

                    float closestDistanceSqr = float.PositiveInfinity;
                    for (int c = 0; c < m_TempColliders.Count; c++)
                    {
                        var col = m_TempColliders[c];
                        if (!col.enabled)
                            continue;
                        var closest = col.ClosestPoint(triggerPos);
                        var d = ((closest - triggerPos) / 2f).sqrMagnitude;
                        if (d < closestDistanceSqr)
                            closestDistanceSqr = d;
                    }
                    m_TempColliders.Clear();

                    float blendDist = Mathf.Max(0f, volume.blendDistance);
                    float blendDistSqr = blendDist * blendDist;
                    if (closestDistanceSqr > blendDistSqr)
                        continue;

                    if (blendDistSqr > 0f)
                        interpFactor = (1f - (closestDistanceSqr / blendDistSqr)) * weight;
                    else
                        interpFactor = closestDistanceSqr <= 0f ? weight : 0f;
                }

                if (interpFactor <= 0f)
                    continue;

                postProcessLayer.OverrideSettings(profile.settings, interpFactor);
            }
        }
    }
}
