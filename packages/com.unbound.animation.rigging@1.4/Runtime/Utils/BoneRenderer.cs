using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UnityEngine.Animations.Rigging
{
    [AddComponentMenu("Animation Rigging/Setup/Bone Renderer")]
    [ExecuteInEditMode]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.4/manual/RiggingWorkflow.html#bone-renderer-component")]
    public class BoneRenderer : MonoBehaviour
    {
        public enum BoneShape
        {
            Line = 0,
            Pyramid = 1,
            Box = 2
        }

        public BoneShape boneShape = BoneShape.Pyramid;
        public bool drawBones = true;
        public bool drawTripods = false;

        [Range(0.01f, 5f)]
        public float boneSize = 1f;

        [Range(0.01f, 5f)]
        public float tripodSize = 1f;

        public Color boneColor = new Color(0f, 0f, 1f, 0.5f);

        [SerializeField]
        private Transform[] m_Transforms;

        public Transform[] transforms
        {
            get => m_Transforms;
#if UNITY_EDITOR
            set
            {
                m_Transforms = value;
                ExtractBones();
            }
#endif
        }

#if UNITY_EDITOR
        public struct TransformPair
        {
            public Transform first;
            public Transform second;
        }

        public delegate void OnAddBoneRendererCallback(BoneRenderer boneRenderer);
        public delegate void OnRemoveBoneRendererCallback(BoneRenderer boneRenderer);

        public static OnAddBoneRendererCallback onAddBoneRenderer;
        public static OnRemoveBoneRendererCallback onRemoveBoneRenderer;

        private TransformPair[] m_Bones;
        private Transform[] m_Tips;

        public TransformPair[] bones => m_Bones;
        public Transform[] tips => m_Tips;

        private void OnEnable()
        {
            ExtractBones();
            onAddBoneRenderer?.Invoke(this);
        }

        private void OnDisable()
        {
            onRemoveBoneRenderer?.Invoke(this);
        }

        public void Invalidate()
        {
            ExtractBones();
        }

        public void Reset()
        {
            ClearBones();
        }

        public void ClearBones()
        {
            m_Bones = null;
            m_Tips = null;
        }

        public void ExtractBones()
        {
            if (m_Transforms == null || m_Transforms.Length == 0)
            {
                ClearBones();
                return;
            }

            var transformsHashSet = new HashSet<Transform>();
            for (int i = 0; i < m_Transforms.Length; i++)
            {
                Transform t = m_Transforms[i];
                if (t != null)
                    transformsHashSet.Add(t);
            }

            var bonesList = new List<TransformPair>(m_Transforms.Length);
            var tipsList = new List<Transform>(m_Transforms.Length);

            var visibilityManager = SceneVisibilityManager.instance;
            for (int i = 0; i < m_Transforms.Length; i++)
            {
                Transform t = m_Transforms[i];
                if (t == null)
                    continue;
                if (visibilityManager != null && visibilityManager.IsHidden(t.gameObject))
                    continue;

                bool hasValidChild = false;
                int childCount = t.childCount;
                for (int c = 0; c < childCount; c++)
                {
                    Transform child = t.GetChild(c);
                    if (child == null || !transformsHashSet.Contains(child))
                        continue;
                    if (visibilityManager != null && visibilityManager.IsHidden(child.gameObject))
                        continue;

                    bonesList.Add(new TransformPair { first = t, second = child });
                    hasValidChild = true;
                }

                if (!hasValidChild)
                    tipsList.Add(t);
            }

            m_Bones = bonesList.ToArray();
            m_Tips = tipsList.ToArray();
        }
#endif
    }
}
