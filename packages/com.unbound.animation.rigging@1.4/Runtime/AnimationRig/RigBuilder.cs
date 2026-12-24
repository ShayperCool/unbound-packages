using System.Collections.Generic;
using UnityEngine.Playables;

namespace UnityEngine.Animations.Rigging
{
    [AddComponentMenu("Animation Rigging/Setup/Rig Builder")]
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    [RequireComponent(typeof(Animator))]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/RiggingWorkflow.html#rig-builder-component")]
    public class RigBuilder : MonoBehaviour, IAnimationWindowPreview, IRigEffectorHolder
    {
        public delegate void OnAddRigBuilderCallback(RigBuilder rigBuilder);
        public delegate void OnRemoveRigBuilderCallback(RigBuilder rigBuilder);

        public static OnAddRigBuilderCallback onAddRigBuilder;
        public static OnRemoveRigBuilderCallback onRemoveRigBuilder;

        [SerializeField]
        private List<RigLayer> m_RigLayers = new List<RigLayer>();

        [SerializeField]
        private List<RigEffectorData> m_Effectors = new List<RigEffectorData>();

        private PlayableGraph m_Graph;
        private IRigLayer[] m_RuntimeRigLayers;
        private readonly SyncSceneToStreamLayer m_SyncSceneToStreamLayer = new SyncSceneToStreamLayer();
        private bool m_IsInPreview;

        public PlayableGraph graph => m_Graph;

        public List<RigLayer> layers
        {
            get
            {
                if (m_RigLayers == null)
                    m_RigLayers = new List<RigLayer>();
                return m_RigLayers;
            }
            set => m_RigLayers = value;
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
                Build();

            onAddRigBuilder?.Invoke(this);
        }

        private void Update()
        {
            if (m_Graph.IsValid())
                SyncLayers();
        }

        private void OnDisable()
        {
            if (Application.isPlaying)
                Clear();

            onRemoveRigBuilder?.Invoke(this);
        }

        private void OnDestroy()
        {
            m_IsInPreview = false;
            Clear();
        }

        public bool Build()
        {
            if (m_IsInPreview)
                return false;

            Clear();

            Animator animator = GetComponent<Animator>();
            if (animator == null || layers.Count == 0)
                return false;

            m_RuntimeRigLayers = SnapshotLayers();
            m_Graph = PlayableGraph.Create(animator.gameObject.transform.name + "_Rigs");
            m_Graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

            try
            {
                var chains = RigBuilderUtils.BuildPlayableChains(animator, m_RuntimeRigLayers, m_SyncSceneToStreamLayer, m_Graph);
                if (!RigBuilderUtils.BuildPlayableOutputs(animator, m_Graph, chains))
                {
                    Clear();
                    return false;
                }
            }
            catch
            {
                Clear();
                throw;
            }

            m_Graph.Play();
            return true;
        }

        public bool Build(PlayableGraph graph)
        {
            if (m_IsInPreview || !graph.IsValid())
                return false;

            Clear();

            Animator animator = GetComponent<Animator>();
            if (animator == null || layers.Count == 0)
                return false;

            m_RuntimeRigLayers = SnapshotLayers();
            try
            {
                var chains = RigBuilderUtils.BuildPlayableChains(animator, m_RuntimeRigLayers, m_SyncSceneToStreamLayer, graph);
                if (!RigBuilderUtils.BuildPlayableOutputs(animator, graph, chains))
                {
                    Clear();
                    return false;
                }
            }
            catch
            {
                Clear();
                throw;
            }

            return true;
        }

        public void SyncLayers()
        {
            if (m_RuntimeRigLayers == null)
                return;

            m_SyncSceneToStreamLayer.Update(m_RuntimeRigLayers);

            for (int i = 0; i < m_RuntimeRigLayers.Length; i++)
            {
                IRigLayer layer = m_RuntimeRigLayers[i];
                if (layer != null && layer.IsValid() && layer.active)
                    layer.Update();
            }
        }

        public void Evaluate(float deltaTime)
        {
            if (!m_Graph.IsValid())
                return;

            SyncLayers();
            m_Graph.Evaluate(deltaTime);
        }

        public void Clear()
        {
            if (m_IsInPreview)
                return;

            if (m_Graph.IsValid())
                m_Graph.Destroy();
            m_Graph = default;

            if (m_RuntimeRigLayers != null)
            {
                for (int i = 0; i < m_RuntimeRigLayers.Length; i++)
                    m_RuntimeRigLayers[i]?.Reset();
                m_RuntimeRigLayers = null;
            }

            m_SyncSceneToStreamLayer.Reset();
        }

        public void StartPreview()
        {
            m_IsInPreview = true;
            if (!enabled)
                return;

            Animator animator = GetComponent<Animator>();
            if (animator == null)
                return;

            if (m_RuntimeRigLayers == null)
                m_RuntimeRigLayers = SnapshotLayers();

            for (int i = 0; i < m_RuntimeRigLayers.Length; i++)
                m_RuntimeRigLayers[i]?.Initialize(animator);
        }

        public Playable BuildPreviewGraph(PlayableGraph graph, Playable inputPlayable)
        {
            if (!enabled || !graph.IsValid())
                return inputPlayable;

            if (m_RuntimeRigLayers == null)
                StartPreview();

            Animator animator = GetComponent<Animator>();
            if (animator == null || m_RuntimeRigLayers == null || m_RuntimeRigLayers.Length == 0)
                return inputPlayable;

            var chains = RigBuilderUtils.BuildPlayableChains(animator, m_RuntimeRigLayers, m_SyncSceneToStreamLayer, graph);
            for (int i = 0; i < chains.Length; i++)
            {
                RigBuilderUtils.PlayableChain chain = chains[i];
                if (!chain.IsValid())
                    continue;

                chain.playables[0].AddInput(inputPlayable, 0, 1f);
                inputPlayable = chain.playables[chain.playables.Length - 1];
            }

            return inputPlayable;
        }

        public void UpdatePreviewGraph(PlayableGraph graph)
        {
            if (enabled && graph.IsValid() && m_RuntimeRigLayers != null)
                SyncLayers();
        }

        public void StopPreview()
        {
            m_IsInPreview = false;
            if (enabled && !Application.isPlaying)
                Clear();
        }

        private IRigLayer[] SnapshotLayers()
        {
            var src = layers;
            var arr = new IRigLayer[src.Count];
            for (int i = 0; i < src.Count; i++)
                arr[i] = src[i];
            return arr;
        }

#if UNITY_EDITOR
        public IEnumerable<RigEffectorData> effectors
        {
            get
            {
                if (m_Effectors == null)
                    m_Effectors = new List<RigEffectorData>();
                return m_Effectors;
            }
        }

        public void AddEffector(Transform transform, RigEffectorData.Style style)
        {
            if (transform == null)
                return;
            if (m_Effectors == null)
                m_Effectors = new List<RigEffectorData>();

            for (int i = 0; i < m_Effectors.Count; i++)
            {
                if (m_Effectors[i].transform == transform)
                {
                    m_Effectors[i].Initialize(transform, style);
                    return;
                }
            }

            var data = new RigEffectorData();
            data.Initialize(transform, style);
            m_Effectors.Add(data);
        }

        public void RemoveEffector(Transform transform)
        {
            if (m_Effectors == null)
                return;

            for (int i = m_Effectors.Count - 1; i >= 0; i--)
            {
                if (m_Effectors[i].transform == transform)
                    m_Effectors.RemoveAt(i);
            }
        }

        public bool ContainsEffector(Transform transform)
        {
            if (m_Effectors == null)
                return false;

            for (int i = 0; i < m_Effectors.Count; i++)
            {
                if (m_Effectors[i].transform == transform)
                    return true;
            }
            return false;
        }
#endif
    }
}
