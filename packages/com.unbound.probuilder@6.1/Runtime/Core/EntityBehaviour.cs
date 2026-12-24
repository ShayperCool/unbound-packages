using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine.ProBuilder
{
    internal abstract class EntityBehaviour : MonoBehaviour
    {
        [Tooltip("Allow ProBuilder to automatically hide and show this object when entering or exiting play mode.")]
        public bool manageVisibility = true;

        protected virtual void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (Application.isPlaying)
                OnEnterPlayMode();
        }

        protected virtual void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public abstract void Initialize();
        public abstract void OnEnterPlayMode();
        public abstract void OnSceneLoaded(Scene scene, LoadSceneMode mode);

        protected void SetMaterial(Material material)
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr != null)
                mr.sharedMaterial = material;
        }
    }
}
