using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    [ExecuteAlways]
    [AddComponentMenu("Rendering/Post-process Volume", 1001)]
    public sealed class PostProcessVolume : MonoBehaviour
    {
        public PostProcessProfile sharedProfile;

        [Tooltip("Check this box to mark this volume as global. This volume's Profile will be applied to the whole Scene.")]
        public bool isGlobal = false;

        [Min(0f)]
        [Tooltip("The distance (from the attached Collider) to start blending from. A value of 0 means there will be no blending and the Volume overrides will be applied immediatly upon entry to the attached Collider.")]
        public float blendDistance = 0f;

        [Range(0f, 1f)]
        [Tooltip("The total weight of this Volume in the Scene. A value of 0 signifies that it will have no effect, 1 signifies full effect.")]
        public float weight = 1f;

        [Tooltip("The volume priority in the stack. A higher value means higher priority. Negative values are supported.")]
        public float priority = 0f;

        int m_PreviousLayer;
        float m_PreviousPriority;
        PostProcessProfile m_InternalProfile;

        public PostProcessProfile profile
        {
            get
            {
                if (m_InternalProfile == null)
                {
                    m_InternalProfile = ScriptableObject.CreateInstance<PostProcessProfile>();
                    if (sharedProfile != null)
                    {
                        for (int i = 0; i < sharedProfile.settings.Count; i++)
                        {
                            var src = sharedProfile.settings[i];
                            if (src != null)
                            {
                                var clone = Instantiate(src);
                                m_InternalProfile.settings.Add(clone);
                            }
                        }
                    }
                }
                return m_InternalProfile;
            }
            set
            {
                m_InternalProfile = value;
            }
        }

        internal PostProcessProfile profileRef => m_InternalProfile == null ? sharedProfile : m_InternalProfile;

        public bool HasInstantiatedProfile()
        {
            return m_InternalProfile != null;
        }

        void OnEnable()
        {
            m_PreviousLayer = gameObject.layer;
            m_PreviousPriority = priority;
            PostProcessManager.instance.Register(this, m_PreviousLayer);
        }

        void OnDisable()
        {
            PostProcessManager.instance.Unregister(this, m_PreviousLayer);
        }

        void Update()
        {
            int layer = gameObject.layer;
            if (layer != m_PreviousLayer)
            {
                PostProcessManager.instance.UpdateVolumeLayer(this, m_PreviousLayer, layer);
                m_PreviousLayer = layer;
            }

            if (priority != m_PreviousPriority)
            {
                PostProcessManager.instance.SetLayerDirty(layer);
                m_PreviousPriority = priority;
            }
        }
    }
}
