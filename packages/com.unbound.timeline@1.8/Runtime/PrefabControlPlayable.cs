// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using UnityEngine.Playables;

namespace UnityEngine.Timeline
{
    public class PrefabControlPlayable : PlayableBehaviour
    {
        private GameObject m_Instance;

        public GameObject prefabInstance => m_Instance;

        public static ScriptPlayable<PrefabControlPlayable> Create(
            PlayableGraph graph,
            GameObject prefabGameObject,
            Transform parentTransform)
        {
            if (prefabGameObject == null)
                return ScriptPlayable<PrefabControlPlayable>.Null;

            var playable = ScriptPlayable<PrefabControlPlayable>.Create(graph);
            playable.GetBehaviour().Initialize(prefabGameObject, parentTransform);
            return playable;
        }

        public GameObject Initialize(GameObject prefabGameObject, Transform parentTransform)
        {
            if (prefabGameObject == null)
                throw new System.ArgumentNullException(nameof(prefabGameObject));

            if (m_Instance == null)
            {
                m_Instance = Object.Instantiate(prefabGameObject, parentTransform, false);
                m_Instance.name = prefabGameObject.name + " [Timeline]";
                m_Instance.SetActive(false);
                SetHideFlagsRecursive(m_Instance);
            }
            return m_Instance;
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (m_Instance != null)
            {
                var inst = m_Instance;
                m_Instance = null;
                inst.SetActive(false);
                inst.transform.SetParent(null, false);
                if (Application.isPlaying)
                    Object.Destroy(inst);
                else
                    Object.DestroyImmediate(inst);
            }
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            if (m_Instance != null && !m_Instance.activeSelf)
                m_Instance.SetActive(true);
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            if (m_Instance != null && playable.GetGraph().IsPlaying())
            {
                if (m_Instance.activeSelf)
                    m_Instance.SetActive(false);
            }
        }

        private static void SetHideFlagsRecursive(GameObject go)
        {
            if (go == null)
                return;
            go.hideFlags |= HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            Transform tr = go.transform;
            int childCount = tr.childCount;
            for (int i = 0; i < childCount; i++)
                SetHideFlagsRecursive(tr.GetChild(i).gameObject);
        }
    }
}
