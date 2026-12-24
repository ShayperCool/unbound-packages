using UnityEngine;
using UnityEngine.U2D;

namespace UnityEngine.U2D.Animation
{
    internal class DeformationManager : ScriptableObject
    {
        private static DeformationManager s_Instance;

        [SerializeField]
        private GameObject m_Helper;

        private CpuDeformationSystem m_CpuSystem;
        private GpuDeformationSystem m_GpuSystem;
        private bool m_CanUseGpu;

        public static bool hasInstance => s_Instance != null;

        public static DeformationManager instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<DeformationManager>();
                    s_Instance.hideFlags = HideFlags.HideAndDontSave;
                    s_Instance.Initialize();
                }
                return s_Instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (s_Instance != null)
            {
                s_Instance.Cleanup();
                DestroyImmediate(s_Instance);
                s_Instance = null;
            }
        }

        private void Initialize()
        {
            m_CanUseGpu = SpriteRendererBridge.IsGPUSkinningEnabled();
            m_CpuSystem = new CpuDeformationSystem();
            m_CpuSystem.Initialize();
            m_GpuSystem = new GpuDeformationSystem();
            m_GpuSystem.Initialize();
            EnsureHelper();
        }

        private void EnsureHelper()
        {
            if (m_Helper != null)
                return;

            m_Helper = new GameObject("DeformationManagerUpdater")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            if (Application.isPlaying)
                DontDestroyOnLoad(m_Helper);
            var updater = m_Helper.AddComponent<DeformationManagerUpdater>();
            updater.onDestroyingComponent = OnHelperDestroyed;
        }

        private void OnHelperDestroyed(GameObject destroyed)
        {
            if (ReferenceEquals(m_Helper, destroyed))
                m_Helper = null;
        }

        private void OnDisable()
        {
            Cleanup();
        }

        private void Cleanup()
        {
            m_CpuSystem?.Cleanup();
            m_GpuSystem?.Cleanup();
            if (m_Helper != null)
            {
                if (Application.isPlaying)
                    Destroy(m_Helper);
                else
                    DestroyImmediate(m_Helper);
                m_Helper = null;
            }
        }

        private BaseDeformationSystem SelectSystem(SpriteSkin spriteSkin)
        {
            if (m_CanUseGpu && !spriteSkin.forceCpuDeformation)
            {
                var sr = spriteSkin.spriteRenderer;
                if (sr != null && GpuDeformationSystem.DoesShaderSupportGpuDeformation(sr.sharedMaterial))
                    return m_GpuSystem;
            }
            return m_CpuSystem;
        }

        public void AddSpriteSkin(SpriteSkin spriteSkin)
        {
            if (spriteSkin == null)
                return;

            EnsureHelper();
            BaseDeformationSystem sys = SelectSystem(spriteSkin);
            sys.AddSpriteSkin(spriteSkin);
        }

        public void RemoveSpriteSkin(SpriteSkin spriteSkin)
        {
            if (ReferenceEquals(spriteSkin, null))
                return;

            if (spriteSkin.activeDeformationMethod == DeformationMethods.Gpu)
                m_GpuSystem?.RemoveSpriteSkin(spriteSkin);
            else if (spriteSkin.activeDeformationMethod == DeformationMethods.Cpu)
                m_CpuSystem?.RemoveSpriteSkin(spriteSkin);
        }

        public void RefreshSpriteSkinMethod(SpriteSkin spriteSkin)
        {
            if (spriteSkin == null)
                return;

            BaseDeformationSystem desired = SelectSystem(spriteSkin);
            if (desired.deformationMethod == spriteSkin.activeDeformationMethod)
                return;

            RemoveSpriteSkin(spriteSkin);
            desired.AddSpriteSkin(spriteSkin);
        }

        public void Update()
        {
            m_CpuSystem?.Update();
            m_GpuSystem?.Update();
        }
    }
}
