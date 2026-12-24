using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.Playables;

namespace DocCodeExamples
{
    [RequireComponent(typeof(RigBuilder))]
    public class CustomPlayableGraphEvaluator : MonoBehaviour
    {
        private PlayableGraph m_Graph;
        private RigBuilder m_RigBuilder;

        private void OnEnable()
        {
            m_RigBuilder = GetComponent<RigBuilder>();
            if (m_RigBuilder != null)
            {
                m_Graph = PlayableGraph.Create(name + "_CustomGraph");
                m_RigBuilder.Build(m_Graph);
            }
        }

        private void Update()
        {
            if (m_RigBuilder != null && m_Graph.IsValid())
            {
                m_RigBuilder.SyncLayers();
                m_Graph.Evaluate(Time.deltaTime);
            }
        }

        private void OnDisable()
        {
            if (m_RigBuilder != null)
                m_RigBuilder.Clear();
            if (m_Graph.IsValid())
                m_Graph.Destroy();
        }
    }
}
