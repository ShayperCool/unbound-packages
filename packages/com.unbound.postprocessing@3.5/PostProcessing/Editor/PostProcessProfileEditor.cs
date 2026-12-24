using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    [CustomEditor(typeof(PostProcessProfile))]
    sealed class PostProcessProfileEditor : Editor
    {
        EffectListEditor m_EffectList;

        void OnEnable()
        {
            m_EffectList = new EffectListEditor(this);
            if (target is PostProcessProfile profile)
                m_EffectList.Init(profile, serializedObject);
        }

        void OnDisable()
        {
            m_EffectList?.Clear();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            m_EffectList?.OnGUI();
            serializedObject.ApplyModifiedProperties();
        }
    }
}
