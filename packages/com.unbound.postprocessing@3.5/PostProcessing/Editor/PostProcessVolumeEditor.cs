using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    [CustomEditor(typeof(PostProcessVolume))]
    sealed class PostProcessVolumeEditor : BaseEditor<PostProcessVolume>
    {
        EffectListEditor m_EffectList;

        void OnEnable()
        {
            m_EffectList = new EffectListEditor(this);
            if (m_Target != null && m_Target.sharedProfile != null)
                m_EffectList.Init(m_Target.sharedProfile, new SerializedObject(m_Target.sharedProfile));
        }

        void OnDisable()
        {
            m_EffectList?.Clear();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();
            if (m_EffectList != null && m_EffectList.asset != null)
                m_EffectList.OnGUI();
        }
    }
}
