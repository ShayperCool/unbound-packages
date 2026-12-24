using System;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.U2D;

namespace UnityEngine.AddressableAssets
{
    public interface IKeyEvaluator
    {
        object RuntimeKey { get; }
        bool RuntimeKeyIsValid();
    }

    [Serializable]
    public class AssetLabelReference : IKeyEvaluator
    {
        [FormerlySerializedAs("m_labelString")]
        [SerializeField]
        private string m_LabelString;

        public string labelString
        {
            get => m_LabelString;
            set => m_LabelString = value;
        }

        public object RuntimeKey
        {
            get
            {
                if (m_LabelString == null)
                    m_LabelString = string.Empty;
                return m_LabelString;
            }
        }

        public bool RuntimeKeyIsValid()
        {
            return !string.IsNullOrEmpty(m_LabelString);
        }

        public override int GetHashCode()
        {
            return m_LabelString != null ? m_LabelString.GetHashCode() : 0;
        }
    }

    [Serializable]
    public class AssetReference : IKeyEvaluator
    {
        [FormerlySerializedAs("m_assetGUID")]
        [SerializeField]
        protected internal string m_AssetGUID = "";

        [SerializeField]
        private string m_SubObjectName;

        [SerializeField]
        private string m_SubObjectType = null;

        [SerializeField]
        private string m_SubObjectGUID = "";

        [SerializeField]
        private bool m_EditorAssetChanged;

        [NonSerialized]
        private AsyncOperationHandle m_Operation;

        [NonSerialized]
        private UnityEngine.Object m_CachedAsset;

        public AssetReference()
        {
            m_AssetGUID = string.Empty;
        }

        public AssetReference(string guid)
        {
            m_AssetGUID = guid ?? string.Empty;
        }

        public AsyncOperationHandle OperationHandle
        {
            get => m_Operation;
            internal set => m_Operation = value;
        }

        protected internal UnityEngine.Object CachedAsset
        {
            get => m_CachedAsset;
            set => m_CachedAsset = value;
        }

        protected internal virtual Type DerivedClassType => typeof(UnityEngine.Object);

        public virtual object RuntimeKey
        {
            get
            {
                if (m_AssetGUID == null)
                    m_AssetGUID = string.Empty;
                if (!string.IsNullOrEmpty(m_SubObjectName))
                    return $"{m_AssetGUID}[{m_SubObjectName}]";
                return m_AssetGUID;
            }
        }

        public virtual string AssetGUID => m_AssetGUID ?? string.Empty;

        public virtual string SubObjectName
        {
            get => m_SubObjectName;
            set => m_SubObjectName = value;
        }

        internal virtual Type SubObjectType
        {
            get
            {
                if (!string.IsNullOrEmpty(m_SubObjectName) && !string.IsNullOrEmpty(m_SubObjectType))
                {
                    try
                    {
                        return Type.GetType(m_SubObjectType);
                    }
                    catch
                    {
                        return null;
                    }
                }
                return null;
            }
        }

        public virtual string SubObjectGUID
        {
            get => m_SubObjectGUID;
            set => m_SubObjectGUID = value;
        }

        public bool IsDone => m_Operation.IsDone;

        public virtual UnityEngine.Object Asset
        {
            get
            {
                if (!m_Operation.IsValid())
                    return null;
                return m_Operation.Result as UnityEngine.Object;
            }
        }

        public virtual UnityEngine.Object editorAsset
        {
            get
            {
#if UNITY_EDITOR
                if (m_CachedAsset == null && !string.IsNullOrEmpty(m_AssetGUID))
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(m_AssetGUID);
                    if (!string.IsNullOrEmpty(path))
                        m_CachedAsset = UnityEditor.AssetDatabase.LoadMainAssetAtPath(path);
                }
                return m_CachedAsset;
#else
                return null;
#endif
            }
        }

        public bool IsValid()
        {
            return m_Operation.IsValid();
        }

        public virtual bool RuntimeKeyIsValid()
        {
            string guid = m_AssetGUID;
            if (string.IsNullOrEmpty(guid))
                return false;
            return IsValidGuidZeroAlloc(guid);
        }

        private static bool IsValidGuidZeroAlloc(string s)
        {
            int len = s.Length;
            if (len == 32)
            {
                for (int i = 0; i < 32; i++)
                {
                    if (!IsHexChar(s[i]))
                        return false;
                }
                return true;
            }
            if (len == 36 && s[8] == '-' && s[13] == '-' && s[18] == '-' && s[23] == '-')
            {
                for (int i = 0; i < 36; i++)
                {
                    if (i == 8 || i == 13 || i == 18 || i == 23)
                        continue;
                    if (!IsHexChar(s[i]))
                        return false;
                }
                return true;
            }
            return Guid.TryParse(s.AsSpan(), out _);
        }

        private static bool IsHexChar(char c)
        {
            return (c >= '0' && c <= '9')
                || (c >= 'a' && c <= 'f')
                || (c >= 'A' && c <= 'F');
        }

        public virtual AsyncOperationHandle<TObject> LoadAssetAsync<TObject>()
        {
            AsyncOperationHandle<TObject> result;
            if (m_Operation.IsValid())
            {
                Addressables.LogError($"Attempting to load AssetReference that has already been loaded. Handle is exposed through getter OperationHandle");
                return Addressables.ResourceManager.CreateCompletedOperationWithException<TObject>(
                    default,
                    new InvalidOperationException("Attempting to load AssetReference that has already been loaded."));
            }

            result = Addressables.LoadAssetAsync<TObject>(RuntimeKey);
            m_Operation = result;
            return result;
        }

        public virtual AsyncOperationHandle<SceneInstance> LoadSceneAsync(LoadSceneMode loadMode = LoadSceneMode.Single, bool activateOnLoad = true, int priority = 100)
        {
            if (m_Operation.IsValid())
            {
                Addressables.LogError("Attempting to load AssetReference Scene that has already been loaded.");
                return Addressables.ResourceManager.CreateCompletedOperationWithException<SceneInstance>(
                    default,
                    new InvalidOperationException("Attempting to load AssetReference Scene that has already been loaded."));
            }
            var result = Addressables.LoadSceneAsync(RuntimeKey, loadMode, activateOnLoad, priority);
            m_Operation = result;
            return result;
        }

        public virtual AsyncOperationHandle<SceneInstance> UnLoadScene()
        {
            var handle = Addressables.UnloadSceneAsync(m_Operation, true);
            m_Operation = default;
            return handle;
        }

        public virtual AsyncOperationHandle<GameObject> InstantiateAsync(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            return Addressables.InstantiateAsync(RuntimeKey, position, rotation, parent, true);
        }

        public virtual AsyncOperationHandle<GameObject> InstantiateAsync(Transform parent = null, bool instantiateInWorldSpace = false)
        {
            return Addressables.InstantiateAsync(RuntimeKey, parent, instantiateInWorldSpace, true);
        }

        public virtual void ReleaseAsset()
        {
            if (!m_Operation.IsValid())
                return;
            Addressables.Release(m_Operation);
            m_Operation = default;
        }

        public virtual void ReleaseInstance(GameObject obj)
        {
            Addressables.ReleaseInstance(obj);
        }

        public virtual bool ValidateAsset(UnityEngine.Object obj)
        {
            return true;
        }

        public virtual bool ValidateAsset(string path)
        {
            return true;
        }

        public virtual bool SetEditorAsset(UnityEngine.Object value)
        {
#if UNITY_EDITOR
            if (value == null)
            {
                m_CachedAsset = null;
                m_AssetGUID = string.Empty;
                m_SubObjectName = null;
                m_SubObjectType = null;
                m_SubObjectGUID = string.Empty;
                m_EditorAssetChanged = true;
                return true;
            }
            if (!ValidateAsset(value))
                return false;
            string path = UnityEditor.AssetDatabase.GetAssetPath(value);
            if (string.IsNullOrEmpty(path))
                return false;
            m_AssetGUID = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            m_CachedAsset = value;
            m_SubObjectName = null;
            m_SubObjectType = null;
            m_EditorAssetChanged = true;
            return true;
#else
            return false;
#endif
        }

        public virtual bool SetEditorSubObject(UnityEngine.Object value)
        {
#if UNITY_EDITOR
            if (value == null)
            {
                m_SubObjectName = null;
                m_SubObjectType = null;
                m_SubObjectGUID = string.Empty;
                return true;
            }
            m_SubObjectName = value.name;
            m_SubObjectType = value.GetType().AssemblyQualifiedName;
            return true;
#else
            return false;
#endif
        }

        public override string ToString()
        {
            return $"[{m_AssetGUID}]";
        }
    }

    [Serializable]
    public class AssetReferenceT<TObject> : AssetReference where TObject : UnityEngine.Object
    {
        public AssetReferenceT(string guid) : base(guid) { }

        protected internal override Type DerivedClassType => typeof(TObject);

        public new TObject editorAsset => base.editorAsset as TObject;

        public virtual AsyncOperationHandle<TObject> LoadAssetAsync()
        {
            return LoadAssetAsync<TObject>();
        }

        public override bool ValidateAsset(UnityEngine.Object obj)
        {
            if (obj == null)
                return false;
            var type = obj.GetType();
            return typeof(TObject).IsAssignableFrom(type);
        }

        public override bool ValidateAsset(string mainAssetPath)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(mainAssetPath))
                return false;
            var type = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(mainAssetPath);
            return type != null && typeof(TObject).IsAssignableFrom(type);
#else
            return false;
#endif
        }
    }

    [Serializable]
    public class AssetReferenceGameObject : AssetReferenceT<GameObject>
    {
        public AssetReferenceGameObject(string guid) : base(guid) { }
    }

    [Serializable]
    public class AssetReferenceSprite : AssetReferenceT<Sprite>
    {
        public AssetReferenceSprite(string guid) : base(guid) { }

        public new UnityEngine.Object editorAsset => base.editorAsset;

        public override bool ValidateAsset(string path)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(path))
                return false;
            var type = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(path);
            return type != null && (typeof(Sprite).IsAssignableFrom(type) || typeof(Texture2D).IsAssignableFrom(type));
#else
            return false;
#endif
        }
    }

    [Serializable]
    public class AssetReferenceAtlasedSprite : AssetReferenceT<Sprite>
    {
        public AssetReferenceAtlasedSprite(string guid) : base(guid) { }

        public new SpriteAtlas editorAsset => ((AssetReference)this).editorAsset as SpriteAtlas;

        public override bool ValidateAsset(UnityEngine.Object obj)
        {
            return obj is SpriteAtlas;
        }

        public override bool ValidateAsset(string path)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(path))
                return false;
            var type = UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(path);
            return type != null && typeof(SpriteAtlas).IsAssignableFrom(type);
#else
            return false;
#endif
        }
    }

    [Serializable]
    public class AssetReferenceTexture : AssetReferenceT<Texture>
    {
        public AssetReferenceTexture(string guid) : base(guid) { }
    }

    [Serializable]
    public class AssetReferenceTexture2D : AssetReferenceT<Texture2D>
    {
        public AssetReferenceTexture2D(string guid) : base(guid) { }
    }

    [Serializable]
    public class AssetReferenceTexture3D : AssetReferenceT<Texture3D>
    {
        public AssetReferenceTexture3D(string guid) : base(guid) { }
    }
}
