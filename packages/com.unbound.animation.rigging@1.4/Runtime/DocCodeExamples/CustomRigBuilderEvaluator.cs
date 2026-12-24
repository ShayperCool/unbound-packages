using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace DocCodeExamples
{
    [RequireComponent(typeof(RigBuilder))]
    public class CustomRigBuilderEvaluator : MonoBehaviour
    {
        private RigBuilder m_RigBuilder;

        private void OnEnable()
        {
            m_RigBuilder = GetComponent<RigBuilder>();
            if (m_RigBuilder != null)
                m_RigBuilder.Build();
        }

        private void Update()
        {
            if (m_RigBuilder != null)
                m_RigBuilder.Evaluate(Time.deltaTime);
        }

        private void OnDisable()
        {
            if (m_RigBuilder != null)
                m_RigBuilder.Clear();
        }
    }
}
