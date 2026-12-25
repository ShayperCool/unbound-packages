using System;
using System.Collections.Generic;
using UnityEngine.Scripting;

namespace UnityEngine.Rendering.PostProcessing
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [ImageEffectAllowedInSceneView]
    [AddComponentMenu("Rendering/Post-process Layer", 1000)]
    [RequireComponent(typeof(Camera))]
    public sealed class PostProcessLayer : MonoBehaviour
    {
        public enum Antialiasing
        {
            None = 0,
            FastApproximateAntialiasing = 1,
            SubpixelMorphologicalAntialiasing = 2,
            TemporalAntialiasing = 3
        }

        [Serializable]
        public sealed class SerializedBundleRef
        {
            public string assemblyQualifiedName;
            [NonSerialized]
            public PostProcessBundle bundle;
        }

        public Transform volumeTrigger;
        public LayerMask volumeLayer;
        public bool stopNaNPropagation = true;
        public bool finalBlitToCameraTarget = false;
        public Antialiasing antialiasingMode = Antialiasing.None;
        public TemporalAntialiasing temporalAntialiasing = new TemporalAntialiasing();
        public SubpixelMorphologicalAntialiasing subpixelMorphologicalAntialiasing = new SubpixelMorphologicalAntialiasing();
        public FastApproximateAntialiasing fastApproximateAntialiasing = new FastApproximateAntialiasing();
        public Fog fog = new Fog();
        Dithering dithering = new Dithering();
        public PostProcessDebugLayer debugLayer = new PostProcessDebugLayer();

        [SerializeField]
        PostProcessResources m_Resources;
        PostProcessResources m_OldResources;

        [SerializeField]
        bool m_ShowToolkit;

        [SerializeField]
        bool m_ShowCustomSorter;

        public bool breakBeforeColorGrading = false;

        [SerializeField]
        List<SerializedBundleRef> m_BeforeTransparentBundles = new List<SerializedBundleRef>();

        [SerializeField]
        List<SerializedBundleRef> m_BeforeStackBundles = new List<SerializedBundleRef>();

        [SerializeField]
        List<SerializedBundleRef> m_AfterStackBundles = new List<SerializedBundleRef>();

        public Dictionary<PostProcessEvent, List<SerializedBundleRef>> sortedBundles { get; private set; }
        public DepthTextureMode cameraDepthFlags { get; private set; }
        public bool haveBundlesBeenInited { get; private set; }

        Dictionary<Type, PostProcessBundle> m_Bundles;
        readonly List<PostProcessBundle> m_BundleList = new List<PostProcessBundle>(16);
        PropertySheetFactory m_PropertySheetFactory;
        CommandBuffer m_LegacyCmdBufferBeforeReflections;
        CommandBuffer m_LegacyCmdBufferBeforeLighting;
        CommandBuffer m_LegacyCmdBufferOpaque;
        CommandBuffer m_LegacyCmdBuffer;
        Camera m_Camera;
        PostProcessRenderContext m_CurrentContext;
        LogHistogram m_LogHistogram;
        TargetPool m_TargetPool;

        bool m_SettingsUpdateNeeded = true;
        bool m_IsRenderingInSceneView = false;
        bool m_NaNKilled = false;
        bool m_AppliedTaaJitter = false;
        bool m_LegacyBuffersAttached = false;

        readonly List<PostProcessEffectRenderer> m_ActiveEffects = new List<PostProcessEffectRenderer>(16);
        readonly List<int> m_ActiveTempTargets = new List<int>(8);

        void OnEnable()
        {
            Init(null);
            if (!haveBundlesBeenInited)
                InitBundles();

            if (m_LogHistogram == null)
                m_LogHistogram = new LogHistogram();
            if (m_PropertySheetFactory == null)
                m_PropertySheetFactory = new PropertySheetFactory();
            if (m_TargetPool == null)
                m_TargetPool = new TargetPool();
            if (m_CurrentContext == null)
                m_CurrentContext = new PostProcessRenderContext();

            RuntimeUtilities.CreateIfNull(ref debugLayer);
            debugLayer.OnEnable();
            RuntimeUtilities.CreateIfNull(ref temporalAntialiasing);
            RuntimeUtilities.CreateIfNull(ref subpixelMorphologicalAntialiasing);
            RuntimeUtilities.CreateIfNull(ref fastApproximateAntialiasing);
            RuntimeUtilities.CreateIfNull(ref fog);
            RuntimeUtilities.CreateIfNull(ref dithering);

            m_SettingsUpdateNeeded = true;
            m_IsRenderingInSceneView = false;

            if (!RuntimeUtilities.scriptableRenderPipelineActive)
                InitLegacy();
        }

        void InitLegacy()
        {
            m_Camera = GetComponent<Camera>();
            if (m_LegacyCmdBufferBeforeReflections == null)
                m_LegacyCmdBufferBeforeReflections = new CommandBuffer { name = "Deferred Ambient Occlusion" };
            if (m_LegacyCmdBufferBeforeLighting == null)
                m_LegacyCmdBufferBeforeLighting = new CommandBuffer { name = "Deferred Ambient Occlusion" };
            if (m_LegacyCmdBufferOpaque == null)
                m_LegacyCmdBufferOpaque = new CommandBuffer { name = "Opaque Only Post-processing" };
            if (m_LegacyCmdBuffer == null)
                m_LegacyCmdBuffer = new CommandBuffer { name = "Post-processing" };

            if (m_Camera != null && !m_LegacyBuffersAttached)
            {
                m_Camera.AddCommandBuffer(CameraEvent.BeforeReflections, m_LegacyCmdBufferBeforeReflections);
                m_Camera.AddCommandBuffer(CameraEvent.BeforeLighting, m_LegacyCmdBufferBeforeLighting);
                m_Camera.AddCommandBuffer(CameraEvent.BeforeImageEffectsOpaque, m_LegacyCmdBufferOpaque);
                m_Camera.AddCommandBuffer(CameraEvent.BeforeImageEffects, m_LegacyCmdBuffer);
                m_LegacyBuffersAttached = true;
            }
        }

        public void Init(PostProcessResources resources)
        {
            if (resources != null)
                m_Resources = resources;

            RuntimeUtilities.CreateIfNull(ref temporalAntialiasing);
            RuntimeUtilities.CreateIfNull(ref subpixelMorphologicalAntialiasing);
            RuntimeUtilities.CreateIfNull(ref fastApproximateAntialiasing);
            RuntimeUtilities.CreateIfNull(ref fog);
            RuntimeUtilities.CreateIfNull(ref dithering);
            RuntimeUtilities.CreateIfNull(ref debugLayer);
        }

        public void InitBundles()
        {
            if (haveBundlesBeenInited)
                return;

            RuntimeUtilities.CreateIfNull(ref m_BeforeTransparentBundles);
            RuntimeUtilities.CreateIfNull(ref m_BeforeStackBundles);
            RuntimeUtilities.CreateIfNull(ref m_AfterStackBundles);

            m_Bundles = new Dictionary<Type, PostProcessBundle>();
            m_BundleList.Clear();

            foreach (var kv in PostProcessManager.instance.settingsTypes)
            {
                var settings = (PostProcessEffectSettings)ScriptableObject.CreateInstance(kv.Key);
                settings.hideFlags = HideFlags.HideAndDontSave;
                var bundle = new PostProcessBundle(settings);
                m_Bundles.Add(kv.Key, bundle);
                m_BundleList.Add(bundle);
            }

            sortedBundles = new Dictionary<PostProcessEvent, List<SerializedBundleRef>>(3)
            {
                { PostProcessEvent.BeforeTransparent, m_BeforeTransparentBundles },
                { PostProcessEvent.BeforeStack, m_BeforeStackBundles },
                { PostProcessEvent.AfterStack, m_AfterStackBundles }
            };

            UpdateBundleSortList(m_BeforeTransparentBundles, PostProcessEvent.BeforeTransparent);
            UpdateBundleSortList(m_BeforeStackBundles, PostProcessEvent.BeforeStack);
            UpdateBundleSortList(m_AfterStackBundles, PostProcessEvent.AfterStack);

            haveBundlesBeenInited = true;
        }

        void UpdateBundleSortList(List<SerializedBundleRef> sortedList, PostProcessEvent evt)
        {
            // Remove stale or non-matching entries
            for (int i = sortedList.Count - 1; i >= 0; i--)
            {
                var sbr = sortedList[i];
                if (sbr == null || string.IsNullOrEmpty(sbr.assemblyQualifiedName))
                {
                    sortedList.RemoveAt(i);
                    continue;
                }
                var t = Type.GetType(sbr.assemblyQualifiedName);
                if (t == null || !m_Bundles.TryGetValue(t, out var b) || b.attribute.builtinEffect || b.attribute.eventType != evt)
                {
                    sortedList.RemoveAt(i);
                    continue;
                }
                sbr.bundle = b;
            }

            // Append newly discovered custom effects for this event
            for (int i = 0; i < m_BundleList.Count; i++)
            {
                var bundle = m_BundleList[i];
                if (bundle.attribute.builtinEffect || bundle.attribute.eventType != evt)
                    continue;

                bool exists = false;
                for (int j = 0; j < sortedList.Count; j++)
                {
                    if (ReferenceEquals(sortedList[j].bundle, bundle))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    sortedList.Add(new SerializedBundleRef
                    {
                        assemblyQualifiedName = bundle.settings.GetType().AssemblyQualifiedName,
                        bundle = bundle
                    });
                }
            }
        }

        void OnDisable()
        {
            if (m_Camera != null && m_LegacyBuffersAttached)
            {
                if (m_LegacyCmdBufferBeforeReflections != null)
                    m_Camera.RemoveCommandBuffer(CameraEvent.BeforeReflections, m_LegacyCmdBufferBeforeReflections);
                if (m_LegacyCmdBufferBeforeLighting != null)
                    m_Camera.RemoveCommandBuffer(CameraEvent.BeforeLighting, m_LegacyCmdBufferBeforeLighting);
                if (m_LegacyCmdBufferOpaque != null)
                    m_Camera.RemoveCommandBuffer(CameraEvent.BeforeImageEffectsOpaque, m_LegacyCmdBufferOpaque);
                if (m_LegacyCmdBuffer != null)
                    m_Camera.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, m_LegacyCmdBuffer);
                m_LegacyBuffersAttached = false;
            }

            if (m_LegacyCmdBufferBeforeReflections != null) { m_LegacyCmdBufferBeforeReflections.Release(); m_LegacyCmdBufferBeforeReflections = null; }
            if (m_LegacyCmdBufferBeforeLighting != null) { m_LegacyCmdBufferBeforeLighting.Release(); m_LegacyCmdBufferBeforeLighting = null; }
            if (m_LegacyCmdBufferOpaque != null) { m_LegacyCmdBufferOpaque.Release(); m_LegacyCmdBufferOpaque = null; }
            if (m_LegacyCmdBuffer != null) { m_LegacyCmdBuffer.Release(); m_LegacyCmdBuffer = null; }

            temporalAntialiasing?.Release();
            m_LogHistogram?.Release();
            m_PropertySheetFactory?.Release();
            debugLayer?.OnDisable();
            TextureLerper.instance.Clear();

            if (m_Bundles != null)
            {
                for (int i = 0; i < m_BundleList.Count; i++)
                    m_BundleList[i].Release();
                m_Bundles.Clear();
                m_BundleList.Clear();
            }

            haveBundlesBeenInited = false;
        }

        void Reset()
        {
            volumeTrigger = transform;
        }

        void OnPreCull()
        {
            if (RuntimeUtilities.scriptableRenderPipelineActive)
                return;

            if (m_Camera == null)
                m_Camera = GetComponent<Camera>();
            if (m_Camera == null)
                return;

            if (!haveBundlesBeenInited)
                InitBundles();
            if (!m_LegacyBuffersAttached)
                InitLegacy();

            m_SettingsUpdateNeeded = true;
            m_AppliedTaaJitter = false;

            if (m_OldResources != m_Resources)
            {
                m_OldResources = m_Resources;
                m_PropertySheetFactory?.Release();
            }

            SetupContext(m_CurrentContext);
            m_CurrentContext.command = m_LegacyCmdBuffer;
            UpdateVolumeSystem(m_Camera, m_LegacyCmdBuffer);
            UpdateSettingsAndFlags(m_CurrentContext);

            m_LegacyCmdBufferBeforeReflections.Clear();
            m_LegacyCmdBufferBeforeLighting.Clear();
            m_LegacyCmdBufferOpaque.Clear();
            m_LegacyCmdBuffer.Clear();

            if (m_Resources == null || m_Resources.shaders == null)
                return;

            // TAA projection jitter
            if (m_CurrentContext.IsTemporalAntialiasingActive())
            {
                temporalAntialiasing.ConfigureJitteredProjectionMatrix(m_CurrentContext);
                m_AppliedTaaJitter = true;
            }

            // Deferred ambient-only AO (BeforeReflections / BeforeLighting)
            var aoBundle = GetBundle<AmbientOcclusion>();
            if (aoBundle != null && aoBundle.settings.IsEnabledAndSupported(m_CurrentContext))
            {
                var aoRenderer = aoBundle.CastRenderer<AmbientOcclusionRenderer>();
                if (aoRenderer != null && aoRenderer.IsAmbientOnly(m_CurrentContext))
                {
                    var aoMethod = aoRenderer.Get();
                    m_CurrentContext.command = m_LegacyCmdBufferBeforeReflections;
                    aoMethod.RenderAmbientOnly(m_CurrentContext);
                    m_CurrentContext.command = m_LegacyCmdBufferBeforeLighting;
                    aoMethod.CompositeAmbientOnly(m_CurrentContext);
                }
            }

            // Opaque-only pass
            if (HasOpaqueOnlyEffects(m_CurrentContext))
            {
                m_CurrentContext.command = m_LegacyCmdBufferOpaque;
                m_CurrentContext.source = BuiltinRenderTextureType.CameraTarget;
                m_CurrentContext.destination = BuiltinRenderTextureType.CameraTarget;
                RenderOpaqueOnly(m_CurrentContext);
            }

            // Main post-process stack pass
            m_CurrentContext.command = m_LegacyCmdBuffer;
            m_CurrentContext.source = BuiltinRenderTextureType.CameraTarget;
            m_CurrentContext.destination = BuiltinRenderTextureType.CameraTarget;
            Render(m_CurrentContext);
        }

        void OnPreRender()
        {
            // Projection matrix jitter remains active through rendering until OnPostRender.
        }

        void OnPostRender()
        {
            if (m_AppliedTaaJitter && m_Camera != null)
            {
                m_Camera.ResetProjectionMatrix();
                m_AppliedTaaJitter = false;
            }
        }

        void SetupContext(PostProcessRenderContext context)
        {
            context.Reset();
            context.camera = m_Camera;
            context.isSceneView = m_IsRenderingInSceneView;
            context.resources = m_Resources;
            context.propertySheets = m_PropertySheetFactory;
            context.debugLayer = debugLayer;
            context.antialiasing = antialiasingMode;
            context.temporalAntialiasing = temporalAntialiasing;
            context.logHistogram = m_LogHistogram;
            context.physicalCamera = m_Camera != null && m_Camera.usePhysicalProperties;
            context.sourceFormat = (m_Camera != null && m_Camera.allowHDR)
                ? RuntimeUtilities.defaultHDRRenderTextureFormat
                : RenderTextureFormat.ARGB32;
            context.flip = false;
            debugLayer.SetFrameSize(context.width, context.height);
        }

        void UpdateSettingsAndFlags(PostProcessRenderContext context)
        {
            DepthTextureMode flags = debugLayer.GetCameraFlags();

            if (context.IsTemporalAntialiasingActive())
                flags |= DepthTextureMode.Depth | DepthTextureMode.MotionVectors;

            if (fog.IsEnabledAndSupported(context))
                flags |= DepthTextureMode.Depth;

            for (int i = 0; i < m_BundleList.Count; i++)
            {
                var bundle = m_BundleList[i];
                if (bundle.settings.IsEnabledAndSupported(context))
                    flags |= bundle.renderer.GetCameraFlags();
            }

            cameraDepthFlags = flags;
            if (m_Camera != null && flags != DepthTextureMode.None)
                m_Camera.depthTextureMode |= flags;
        }

        public void ResetHistory()
        {
            if (m_Bundles != null)
            {
                for (int i = 0; i < m_BundleList.Count; i++)
                    m_BundleList[i].ResetHistory();
            }
            temporalAntialiasing?.ResetHistory();
        }

        public bool HasOpaqueOnlyEffects(PostProcessRenderContext context)
        {
            return HasActiveEffects(PostProcessEvent.BeforeTransparent, context)
                || IsAmbientOcclusionOpaqueActive(context)
                || IsSSRActive(context)
                || fog.IsEnabledAndSupported(context);
        }

        bool IsAmbientOcclusionOpaqueActive(PostProcessRenderContext context)
        {
            var b = GetBundle<AmbientOcclusion>();
            return b != null && b.settings.IsEnabledAndSupported(context);
        }

        bool IsSSRActive(PostProcessRenderContext context)
        {
            var b = GetBundle<ScreenSpaceReflections>();
            return b != null && b.settings.IsEnabledAndSupported(context);
        }

        public bool HasActiveEffects(PostProcessEvent evt, PostProcessRenderContext context)
        {
            if (sortedBundles == null || !sortedBundles.TryGetValue(evt, out var list))
                return false;

            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i].bundle;
                if (b == null)
                    continue;
                if (context.isSceneView && !b.attribute.allowInSceneView)
                    continue;
                if (b.settings.IsEnabledAndSupported(context))
                    return true;
            }
            return false;
        }

        public void UpdateVolumeSystem(Camera cam, CommandBuffer cmd)
        {
            if (!m_SettingsUpdateNeeded)
                return;

            m_SettingsUpdateNeeded = false;
            if (!haveBundlesBeenInited)
                InitBundles();

            if (m_CurrentContext == null)
                m_CurrentContext = new PostProcessRenderContext();
            m_CurrentContext.command = cmd;
            m_CurrentContext.resources = m_Resources;
            m_CurrentContext.propertySheets = m_PropertySheetFactory;

            TextureLerper.instance.BeginFrame(m_CurrentContext);
            PostProcessManager.instance.UpdateSettings(this, cam);
            TextureLerper.instance.EndFrame();
        }

        internal void OverrideSettingsToDefaults()
        {
            for (int i = 0; i < m_BundleList.Count; i++)
            {
                var bundle = m_BundleList[i];
                var dstParams = bundle.settings.parameters;
                var srcParams = bundle.defaultSettings.parameters;
                if (dstParams == null || srcParams == null)
                    continue;
                int count = dstParams.Count;
                for (int p = 0; p < count; p++)
                    dstParams[p].SetValue(srcParams[p]);
            }
        }

        internal void OverrideSettings(List<PostProcessEffectSettings> baseSettings, float interpFactor)
        {
            if (baseSettings == null || m_Bundles == null)
                return;

            for (int i = 0; i < baseSettings.Count; i++)
            {
                var src = baseSettings[i];
                if (src == null || !src.active)
                    continue;

                if (!m_Bundles.TryGetValue(src.GetType(), out var bundle))
                    continue;

                var dstParams = bundle.settings.parameters;
                var srcParams = src.parameters;
                if (dstParams == null || srcParams == null)
                    continue;

                int count = dstParams.Count;
                for (int p = 0; p < count; p++)
                {
                    var sp = srcParams[p];
                    if (sp.overrideState)
                        dstParams[p].Interp(dstParams[p], sp, interpFactor);
                }
            }
        }

        public void RenderOpaqueOnly(PostProcessRenderContext context)
        {
            if (context == null || context.command == null || context.resources == null || context.resources.shaders == null)
                return;

            var cmd = context.command;
            var origSrc = context.source;
            var origDst = context.destination;

            // Ambient Occlusion (non-ambientOnly path; ambientOnly runs in BeforeReflections/BeforeLighting)
            var aoBundle = GetBundle<AmbientOcclusion>();
            if (aoBundle != null && aoBundle.settings.IsEnabledAndSupported(context))
            {
                var aoRenderer = aoBundle.CastRenderer<AmbientOcclusionRenderer>();
                if (aoRenderer == null || !aoRenderer.IsAmbientOnly(context))
                    aoBundle.renderer.RenderOrLog(context);
            }

            // Screen Space Reflections (guard same-RT read/write hazard and screen CameraTarget reads)
            var ssrBundle = GetBundle<ScreenSpaceReflections>();
            if (ssrBundle != null && ssrBundle.settings.IsEnabledAndSupported(context))
            {
                if (origSrc == origDst || origSrc == BuiltinRenderTextureType.CameraTarget)
                {
                    int tempId = m_TargetPool.Get();
                    context.GetScreenSpaceTemporaryRT(cmd, tempId, 0, context.sourceFormat);
                    BlitCopyStd(context, origSrc, tempId, false);
                    context.source = tempId;
                    context.destination = origDst;
                    ssrBundle.renderer.RenderOrLog(context);
                    cmd.ReleaseTemporaryRT(tempId);
                }
                else
                {
                    context.source = origSrc;
                    context.destination = origDst;
                    ssrBundle.renderer.RenderOrLog(context);
                }
            }

            // Deferred Fog
            if (fog.IsEnabledAndSupported(context))
            {
                int tempId = m_TargetPool.Get();
                context.GetScreenSpaceTemporaryRT(cmd, tempId, 0, context.sourceFormat);
                BlitCopyStd(context, origSrc, tempId, false);
                context.source = tempId;
                context.destination = origDst;
                fog.Render(context);
                cmd.ReleaseTemporaryRT(tempId);
            }

            // Custom BeforeTransparent effects
            if (HasActiveEffects(PostProcessEvent.BeforeTransparent, context))
            {
                if (origSrc == origDst || origSrc == BuiltinRenderTextureType.CameraTarget)
                {
                    int tempId = m_TargetPool.Get();
                    context.GetScreenSpaceTemporaryRT(cmd, tempId, 0, context.sourceFormat);
                    BlitCopyStd(context, origSrc, tempId, false);
                    context.source = tempId;
                    context.destination = origDst;
                    RenderList(sortedBundles[PostProcessEvent.BeforeTransparent], context, "OpaqueOnly");
                    cmd.ReleaseTemporaryRT(tempId);
                }
                else
                {
                    context.source = origSrc;
                    context.destination = origDst;
                    RenderList(sortedBundles[PostProcessEvent.BeforeTransparent], context, "OpaqueOnly");
                }
            }

            context.source = origSrc;
            context.destination = origDst;
        }

        public void Render(PostProcessRenderContext context)
        {
            if (context == null || context.command == null || context.resources == null || context.resources.shaders == null)
                return;

            var cmd = context.command;
            m_TargetPool.Reset();
            m_ActiveTempTargets.Clear();
            m_NaNKilled = false;

            var finalDestination = context.destination;
            var currentSource = context.source;
            bool sameSourceAndDest = currentSource == finalDestination;

            bool hasBeforeStack = HasActiveEffects(PostProcessEvent.BeforeStack, context);
            bool hasAfterStack = HasActiveEffects(PostProcessEvent.AfterStack, context);

            bool taaActive = context.IsTemporalAntialiasingActive();
            bool smaaActive = antialiasingMode == Antialiasing.SubpixelMorphologicalAntialiasing && subpixelMorphologicalAntialiasing.IsSupported();
            bool fxaaActive = antialiasingMode == Antialiasing.FastApproximateAntialiasing;

            var mbBundle = GetBundle<MotionBlur>();
            bool mbActive = mbBundle != null && (!context.isSceneView || mbBundle.attribute.allowInSceneView) && mbBundle.settings.IsEnabledAndSupported(context);

            var dofBundle = GetBundle<DepthOfField>();
            bool dofActive = dofBundle != null && (!context.isSceneView || dofBundle.attribute.allowInSceneView) && dofBundle.settings.IsEnabledAndSupported(context);

            var aeBundle = GetBundle<AutoExposure>();
            bool aeActive = aeBundle != null && aeBundle.settings.IsEnabledAndSupported(context);

            var bloomBundle = GetBundle<Bloom>();
            bool bloomActive = bloomBundle != null && bloomBundle.settings.IsEnabledAndSupported(context);

            var ldBundle = GetBundle<LensDistortion>();
            bool ldActive = ldBundle != null && ldBundle.settings.IsEnabledAndSupported(context);

            var caBundle = GetBundle<ChromaticAberration>();
            bool caActive = caBundle != null && caBundle.settings.IsEnabledAndSupported(context);

            var vigBundle = GetBundle<Vignette>();
            bool vigActive = vigBundle != null && vigBundle.settings.IsEnabledAndSupported(context);

            var grainBundle = GetBundle<Grain>();
            bool grainActive = grainBundle != null && grainBundle.settings.IsEnabledAndSupported(context);

            var cgBundle = GetBundle<ColorGrading>();
            bool cgActive = cgBundle != null && cgBundle.settings.IsEnabledAndSupported(context);

            bool anyUberEffect = aeActive || bloomActive || ldActive || caActive || vigActive || grainActive || cgActive;
            bool anyPreUber = hasBeforeStack || taaActive || smaaActive || mbActive || dofActive || aeActive;
            bool anyEffect = anyPreUber || anyUberEffect || hasAfterStack || fxaaActive || finalBlitToCameraTarget
                || debugLayer.debugOverlay != DebugOverlay.None || debugLayer.HasActiveMonitors(context);

            bool sourceIsCameraTarget = currentSource == BuiltinRenderTextureType.CameraTarget;
            if (!anyEffect)
            {
                if (!sameSourceAndDest)
                {
                    if (sourceIsCameraTarget)
                        BlitCopyStd(context, currentSource, finalDestination, stopNaNPropagation);
                    else
                        cmd.BlitFullscreenTriangle(currentSource, finalDestination);
                }
                m_SettingsUpdateNeeded = true;
                return;
            }

            int currentTempId = -1;

            // Ensure currentSource is a readable temporary texture when source == destination
            // or when reading from BuiltinRenderTextureType.CameraTarget (screen cameras
            // require BuiltinBlit rather than SetGlobalTexture + BlitFullscreenTriangle).
            if (sameSourceAndDest || sourceIsCameraTarget)
            {
                int copyId = AcquireTempTarget(context);
                BlitCopyStd(context, currentSource, copyId, stopNaNPropagation);
                currentSource = copyId;
                currentTempId = copyId;
            }

            // 1. Custom BeforeStack
            if (hasBeforeStack)
            {
                int dstId = AcquireTempTarget(context);
                context.source = currentSource;
                context.destination = dstId;
                RenderList(sortedBundles[PostProcessEvent.BeforeStack], context, "BeforeStack");
                ReleaseTempTarget(cmd, currentTempId);
                currentSource = dstId;
                currentTempId = dstId;
            }

            // 2. Anti-aliasing (TAA / SMAA)
            if (taaActive)
            {
                int dstId = AcquireTempTarget(context);
                context.source = currentSource;
                context.destination = dstId;
                temporalAntialiasing.Render(context);
                ReleaseTempTarget(cmd, currentTempId);
                currentSource = dstId;
                currentTempId = dstId;
            }
            else if (smaaActive)
            {
                int dstId = AcquireTempTarget(context);
                context.source = currentSource;
                context.destination = dstId;
                subpixelMorphologicalAntialiasing.Render(context);
                ReleaseTempTarget(cmd, currentTempId);
                currentSource = dstId;
                currentTempId = dstId;
            }

            // 3. MotionBlur
            if (mbActive)
            {
                int dstId = AcquireTempTarget(context);
                context.source = currentSource;
                context.destination = dstId;
                mbBundle.renderer.RenderOrLog(context);
                ReleaseTempTarget(cmd, currentTempId);
                currentSource = dstId;
                currentTempId = dstId;
            }

            // 4. DepthOfField
            if (dofActive)
            {
                int dstId = AcquireTempTarget(context);
                context.source = currentSource;
                context.destination = dstId;
                dofBundle.renderer.RenderOrLog(context);
                ReleaseTempTarget(cmd, currentTempId);
                currentSource = dstId;
                currentTempId = dstId;
            }

            // 5. AutoExposure (computes log histogram & exposure texture)
            context.autoExposureTexture = RuntimeUtilities.whiteTexture;
            context.autoExposure = null;
            if (aeActive)
            {
                context.source = currentSource;
                aeBundle.renderer.RenderOrLog(context);
                context.autoExposure = aeBundle.CastSettings<AutoExposure>();
            }
            else if (debugLayer.lightMeter.IsRequestedAndSupported(context))
            {
                context.source = currentSource;
                m_LogHistogram.Generate(context);
            }

            // 6. Uber Pass (Bloom + LensDistortion + ChromaticAberration + Vignette + Grain + ColorGrading)
            bool needsFinalPass = fxaaActive || finalBlitToCameraTarget;
            bool uberWritesFinal = anyUberEffect && !hasAfterStack && !needsFinalPass && !debugLayer.HasActiveMonitors(context);

            if (anyUberEffect)
            {
                var uberSheet = context.propertySheets.Get(context.resources.shaders.uber);
                uberSheet.ClearKeywords();
                uberSheet.properties.Clear();
                context.uberSheet = uberSheet;
                context.source = currentSource;

                uberSheet.properties.SetTexture(ShaderIDs.AutoExposureTex, context.autoExposureTexture);

                if (bloomActive) bloomBundle.renderer.RenderOrLog(context);
                if (ldActive) ldBundle.renderer.RenderOrLog(context);
                if (caActive) caBundle.renderer.RenderOrLog(context);
                if (vigActive) vigBundle.renderer.RenderOrLog(context);
                if (grainActive) grainBundle.renderer.RenderOrLog(context);
                if (cgActive && !breakBeforeColorGrading) cgBundle.renderer.RenderOrLog(context);

                if (uberWritesFinal)
                {
                    uberSheet.EnableKeyword("FINALPASS");
                    dithering.Render(context);
                    cmd.BlitFullscreenTriangle(currentSource, finalDestination, uberSheet, 0);
                    ReleaseTempTarget(cmd, currentTempId);
                    currentSource = finalDestination;
                    currentTempId = -1;
                }
                else
                {
                    int uberDst = AcquireTempTarget(context);
                    cmd.BlitFullscreenTriangle(currentSource, uberDst, uberSheet, 0);
                    ReleaseTempTarget(cmd, currentTempId);
                    currentSource = uberDst;
                    currentTempId = uberDst;
                }

                if (context.bloomBufferNameID != -1)
                {
                    cmd.ReleaseTemporaryRT(context.bloomBufferNameID);
                    context.bloomBufferNameID = -1;
                }
                context.uberSheet = null;
            }

            // 7. Custom AfterStack
            if (hasAfterStack)
            {
                bool afterWritesFinal = !needsFinalPass && !debugLayer.HasActiveMonitors(context);
                RenderTargetIdentifier afterDst = afterWritesFinal ? finalDestination : (RenderTargetIdentifier)AcquireTempTarget(context);
                context.source = currentSource;
                context.destination = afterDst;
                RenderList(sortedBundles[PostProcessEvent.AfterStack], context, "AfterStack");
                currentSource = afterDst;
            }

            // 8. Final Pass (FXAA + Dithering + final blit)
            if (currentSource != finalDestination)
            {
                if (fxaaActive && context.resources.shaders.finalPass != null)
                {
                    var finalSheet = context.propertySheets.Get(context.resources.shaders.finalPass);
                    finalSheet.ClearKeywords();
                    finalSheet.properties.Clear();
                    finalSheet.EnableKeyword(fastApproximateAntialiasing.fastMode ? "FXAA_LOW" : "FXAA");
                    finalSheet.EnableKeyword(fastApproximateAntialiasing.keepAlpha ? "FXAA_KEEP_ALPHA" : "FXAA_NO_ALPHA");
                    dithering.Render(context, finalSheet);

                    if (finalBlitToCameraTarget)
                    {
                        int finalTemp = AcquireTempTarget(context);
                        cmd.BlitFullscreenTriangle(currentSource, finalTemp, finalSheet, 0);
                        BlitCopyStd(context, finalTemp, finalDestination, false);
                    }
                    else
                    {
                        cmd.BlitFullscreenTriangle(currentSource, finalDestination, finalSheet, 0);
                    }
                }
                else if (finalBlitToCameraTarget)
                {
                    BlitCopyStd(context, currentSource, finalDestination, false);
                }
                else
                {
                    cmd.BlitFullscreenTriangle(currentSource, finalDestination);
                }
            }

            // 9. Debug overlays & monitors
            context.source = finalDestination;
            context.destination = finalDestination;
            debugLayer.RenderSpecialOverlays(context);
            debugLayer.RenderMonitors(context);
            debugLayer.EndFrame();

            // Release all temporary RTs acquired during this frame
            for (int i = m_ActiveTempTargets.Count - 1; i >= 0; i--)
                cmd.ReleaseTemporaryRT(m_ActiveTempTargets[i]);
            m_ActiveTempTargets.Clear();

            m_SettingsUpdateNeeded = true;
        }

        Material GetCopyStdMaterial(PostProcessRenderContext context)
        {
            if (context != null && context.propertySheets != null && context.resources != null && context.resources.shaders != null && context.resources.shaders.copyStd != null)
                return context.propertySheets.Get(context.resources.shaders.copyStd).material;
            return RuntimeUtilities.copyStdMaterial;
        }

        void BlitCopyStd(PostProcessRenderContext context, RenderTargetIdentifier source, RenderTargetIdentifier destination, bool killNaN)
        {
            var cmd = context.command;
            var copyMat = GetCopyStdMaterial(context);
            if (copyMat != null)
            {
                int pass = killNaN && copyMat.passCount > 1 ? 1 : 0;
                if (pass == 1)
                    m_NaNKilled = true;
                cmd.BuiltinBlit(source, destination, copyMat, pass);
            }
            else
            {
                cmd.BuiltinBlit(source, destination);
            }
        }

        int AcquireTempTarget(PostProcessRenderContext context)
        {
            int id = m_TargetPool.Get();
            context.GetScreenSpaceTemporaryRT(context.command, id, 0, context.sourceFormat);
            m_ActiveTempTargets.Add(id);
            return id;
        }

        void ReleaseTempTarget(CommandBuffer cmd, int id)
        {
            if (id == -1)
                return;
            for (int i = m_ActiveTempTargets.Count - 1; i >= 0; i--)
            {
                if (m_ActiveTempTargets[i] == id)
                {
                    cmd.ReleaseTemporaryRT(id);
                    m_ActiveTempTargets.RemoveAt(i);
                    return;
                }
            }
        }

        void RenderList(List<SerializedBundleRef> list, PostProcessRenderContext context, string marker)
        {
            var cmd = context.command;
            cmd.BeginSample(marker);

            m_ActiveEffects.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                var bundle = list[i].bundle;
                if (bundle == null)
                    continue;
                if (context.isSceneView && !bundle.attribute.allowInSceneView)
                    continue;
                if (bundle.settings.IsEnabledAndSupported(context))
                    m_ActiveEffects.Add(bundle.renderer);
            }

            int count = m_ActiveEffects.Count;
            if (count == 1)
            {
                m_ActiveEffects[0].RenderOrLog(context);
            }
            else if (count > 1)
            {
                var src = context.source;
                var finalDst = context.destination;
                for (int i = 0; i < count; i++)
                {
                    bool isLast = (i == count - 1);
                    RenderTargetIdentifier dst = isLast ? finalDst : (RenderTargetIdentifier)AcquireTempTarget(context);
                    context.source = src;
                    context.destination = dst;
                    m_ActiveEffects[i].RenderOrLog(context);
                    src = dst;
                }
            }

            m_ActiveEffects.Clear();
            cmd.EndSample(marker);
        }

        public PostProcessBundle GetBundle<T>() where T : PostProcessEffectSettings
        {
            return GetBundle(typeof(T));
        }

        public PostProcessBundle GetBundle(Type settingsType)
        {
            if (m_Bundles != null && m_Bundles.TryGetValue(settingsType, out var bundle))
                return bundle;
            return null;
        }

        public T GetSettings<T>() where T : PostProcessEffectSettings
        {
            var bundle = GetBundle<T>();
            return bundle != null ? bundle.CastSettings<T>() : null;
        }

        public void BakeMSVOMap(CommandBuffer cmd, Camera camera, RenderTargetIdentifier destination, RenderTargetIdentifier? depthMap, bool invert, bool isMSAA = false)
        {
            var bundle = GetBundle<AmbientOcclusion>();
            if (bundle == null)
                return;
            var renderer = bundle.CastRenderer<AmbientOcclusionRenderer>();
            if (renderer != null)
                renderer.GetMultiScaleVO().GenerateAOMap(cmd, camera, destination, depthMap, invert, isMSAA);
        }
    }
}
