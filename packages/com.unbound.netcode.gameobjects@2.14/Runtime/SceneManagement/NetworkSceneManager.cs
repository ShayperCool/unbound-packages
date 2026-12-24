using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unity.Netcode
{
    public enum SceneEventType : byte
    {
        Load = 0,
        Unload = 1,
        Synchronize = 2,
        ReSynchronize = 3,
        LoadEventCompleted = 4,
        UnloadEventCompleted = 5,
        LoadComplete = 6,
        UnloadComplete = 7,
        SynchronizeComplete = 8,
        ActiveSceneChanged = 9,
        ObjectSceneChanged = 10,
    }

    public enum SceneEventProgressStatus
    {
        None = 0,
        Started = 1,
        SceneNotLoaded = 2,
        SceneEventInProgress = 3,
        InvalidSceneName = 4,
        SceneFailedVerification = 5,
        InternalNetcodeError = 6,
        SceneManagementNotEnabled = 7,
        ServerOnlyAction = 8,
        SessionOwnerOnlyAction = 9,
    }

    public class SceneEvent
    {
        public AsyncOperation AsyncOperation;
        public ulong ClientId;
        public List<ulong> ClientsThatCompleted;
        public List<ulong> ClientsThatTimedOut;
        public LoadSceneMode LoadSceneMode;
        public Scene Scene;
        public SceneEventType SceneEventType;
        public string SceneName;
        public string ScenePath;

        public SceneEvent() { }
    }

    [Serializable]
    public class NetworkSceneManager : IDisposable
    {
        public enum MapTypes
        {
            ServerToClient = 0,
            ClientToServer = 1,
        }

        public struct SceneMap : INetworkSerializable
        {
            public int LocalHandle;
            public MapTypes MapType;
            public int MappedLocalHandle;
            public Scene Scene;
            public string SceneName;
            public bool ScenePresent;
            public int ServerHandle;

            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            {
                int mapTypeInt = (int)MapType;
                serializer.SerializeValue(ref LocalHandle);
                serializer.SerializeValue(ref mapTypeInt);
                serializer.SerializeValue(ref MappedLocalHandle);
                serializer.SerializeValue(ref SceneName);
                serializer.SerializeValue(ref ScenePresent);
                serializer.SerializeValue(ref ServerHandle);
                if (serializer.IsReader) MapType = (MapTypes)mapTypeInt;
            }
        }

        public delegate void SceneEventDelegate(SceneEvent sceneEvent);
        public delegate void OnLoadDelegateHandler(ulong clientId, string sceneName, LoadSceneMode loadSceneMode, AsyncOperation asyncOperation);
        public delegate void OnLoadCompleteDelegateHandler(ulong clientId, string sceneName, LoadSceneMode loadSceneMode);
        public delegate void OnUnloadDelegateHandler(ulong clientId, string sceneName, AsyncOperation asyncOperation);
        public delegate void OnUnloadCompleteDelegateHandler(ulong clientId, string sceneName);
        public delegate void OnEventCompletedDelegateHandler(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut);
        public delegate void OnSynchronizeDelegateHandler(ulong clientId);
        public delegate void OnSynchronizeCompleteDelegateHandler(ulong clientId);
        public delegate bool VerifySceneBeforeLoadingDelegateHandler(int sceneIndex, string sceneName, LoadSceneMode loadSceneMode);
        public delegate bool VerifySceneBeforeUnloadingDelegateHandler(Scene scene);

        [SerializeField]
        public bool PostSynchronizationSceneUnloading;

        [NonSerialized]
        public VerifySceneBeforeLoadingDelegateHandler VerifySceneBeforeLoading;

        [NonSerialized]
        public VerifySceneBeforeUnloadingDelegateHandler VerifySceneBeforeUnloading;

        private readonly NetworkManager m_NetworkManager;
        private LoadSceneMode m_ClientSynchronizationMode = LoadSceneMode.Single;
        private readonly List<Scene> m_SynchronizedScenes = new List<Scene>();
        private bool m_ValidationWarningsDisabled;

        public bool ActiveSceneSynchronizationEnabled { get; set; }
        public LoadSceneMode ClientSynchronizationMode => m_ClientSynchronizationMode;

        public event SceneEventDelegate OnSceneEvent;
        public event OnLoadDelegateHandler OnLoad;
        public event OnLoadCompleteDelegateHandler OnLoadComplete;
        public event OnEventCompletedDelegateHandler OnLoadEventCompleted;
        public event OnUnloadDelegateHandler OnUnload;
        public event OnUnloadCompleteDelegateHandler OnUnloadComplete;
        public event OnEventCompletedDelegateHandler OnUnloadEventCompleted;
        public event OnSynchronizeDelegateHandler OnSynchronize;
        public event OnSynchronizeCompleteDelegateHandler OnSynchronizeComplete;

        internal NetworkSceneManager(NetworkManager networkManager)
        {
            m_NetworkManager = networkManager;
        }

        public void SetClientSynchronizationMode(LoadSceneMode mode)
        {
            m_ClientSynchronizationMode = mode;
        }

        public void DisableValidationWarnings(bool disabled)
        {
            m_ValidationWarningsDisabled = disabled;
        }

        public List<Scene> GetSynchronizedScenes()
        {
            var result = new List<Scene>(m_SynchronizedScenes);
            if (result.Count == 0 && UnityEngine.SceneManagement.SceneManager.sceneCount > 0)
            {
                result.Add(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            return result;
        }

        public List<SceneMap> GetSceneMapping(MapTypes mapType)
        {
            var list = new List<SceneMap>();
            int count = UnityEngine.SceneManagement.SceneManager.sceneCount;
            for (int i = 0; i < count; i++)
            {
                var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                list.Add(new SceneMap
                {
                    LocalHandle = sc.handle,
                    MappedLocalHandle = sc.handle,
                    ServerHandle = sc.handle,
                    MapType = mapType,
                    Scene = sc,
                    SceneName = sc.name,
                    ScenePresent = sc.isLoaded,
                });
            }
            return list;
        }

        public SceneEventProgressStatus LoadScene(string sceneName, LoadSceneMode loadSceneMode)
        {
            if (m_NetworkManager == null || m_NetworkManager.NetworkConfig == null || !m_NetworkManager.NetworkConfig.EnableSceneManagement)
            {
                return SceneEventProgressStatus.SceneManagementNotEnabled;
            }
            if (!m_NetworkManager.IsServer)
            {
                return m_NetworkManager.DistributedAuthorityMode
                    ? SceneEventProgressStatus.SessionOwnerOnlyAction
                    : SceneEventProgressStatus.ServerOnlyAction;
            }
            if (string.IsNullOrEmpty(sceneName))
            {
                return SceneEventProgressStatus.InvalidSceneName;
            }
            if (VerifySceneBeforeLoading != null && !VerifySceneBeforeLoading(-1, sceneName, loadSceneMode))
            {
                return SceneEventProgressStatus.SceneFailedVerification;
            }

            var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, loadSceneMode);
            if (op == null)
            {
                return SceneEventProgressStatus.InvalidSceneName;
            }

            ulong localId = m_NetworkManager.LocalClientId;
            OnLoad?.Invoke(localId, sceneName, loadSceneMode, op);
            OnSceneEvent?.Invoke(new SceneEvent
            {
                SceneEventType = SceneEventType.Load,
                ClientId = localId,
                SceneName = sceneName,
                LoadSceneMode = loadSceneMode,
                AsyncOperation = op,
            });

            op.completed += _ =>
            {
                var loadedScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(sceneName);
                if (loadedScene.IsValid() && !m_SynchronizedScenes.Contains(loadedScene))
                {
                    m_SynchronizedScenes.Add(loadedScene);
                }
                OnLoadComplete?.Invoke(localId, sceneName, loadSceneMode);
                OnSceneEvent?.Invoke(new SceneEvent
                {
                    SceneEventType = SceneEventType.LoadComplete,
                    ClientId = localId,
                    SceneName = sceneName,
                    LoadSceneMode = loadSceneMode,
                    Scene = loadedScene,
                });
                var completed = new List<ulong>(m_NetworkManager.ConnectedClientsIds);
                var timedOut = new List<ulong>();
                OnLoadEventCompleted?.Invoke(sceneName, loadSceneMode, completed, timedOut);
                OnSceneEvent?.Invoke(new SceneEvent
                {
                    SceneEventType = SceneEventType.LoadEventCompleted,
                    ClientId = localId,
                    SceneName = sceneName,
                    LoadSceneMode = loadSceneMode,
                    Scene = loadedScene,
                    ClientsThatCompleted = completed,
                    ClientsThatTimedOut = timedOut,
                });
            };

            m_NetworkManager.BroadcastSceneLoad(sceneName, loadSceneMode);
            return SceneEventProgressStatus.Started;
        }

        public SceneEventProgressStatus UnloadScene(Scene scene)
        {
            if (m_NetworkManager == null || m_NetworkManager.NetworkConfig == null || !m_NetworkManager.NetworkConfig.EnableSceneManagement)
            {
                return SceneEventProgressStatus.SceneManagementNotEnabled;
            }
            if (!m_NetworkManager.IsServer)
            {
                return SceneEventProgressStatus.ServerOnlyAction;
            }
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return SceneEventProgressStatus.SceneNotLoaded;
            }
            if (VerifySceneBeforeUnloading != null && !VerifySceneBeforeUnloading(scene))
            {
                return SceneEventProgressStatus.SceneFailedVerification;
            }

            string name = scene.name;
            var op = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
            if (op == null)
            {
                return SceneEventProgressStatus.InternalNetcodeError;
            }

            ulong localId = m_NetworkManager.LocalClientId;
            OnUnload?.Invoke(localId, name, op);
            OnSceneEvent?.Invoke(new SceneEvent
            {
                SceneEventType = SceneEventType.Unload,
                ClientId = localId,
                SceneName = name,
                Scene = scene,
                AsyncOperation = op,
            });

            op.completed += _ =>
            {
                m_SynchronizedScenes.Remove(scene);
                OnUnloadComplete?.Invoke(localId, name);
                var completed = new List<ulong>(m_NetworkManager.ConnectedClientsIds);
                var timedOut = new List<ulong>();
                OnUnloadEventCompleted?.Invoke(name, LoadSceneMode.Additive, completed, timedOut);
            };

            return SceneEventProgressStatus.Started;
        }

        internal void NotifySynchronizeClient(ulong clientId)
        {
            OnSynchronize?.Invoke(clientId);
            OnSceneEvent?.Invoke(new SceneEvent
            {
                SceneEventType = SceneEventType.Synchronize,
                ClientId = clientId,
            });
            OnSynchronizeComplete?.Invoke(clientId);
            OnSceneEvent?.Invoke(new SceneEvent
            {
                SceneEventType = SceneEventType.SynchronizeComplete,
                ClientId = clientId,
            });
        }

        internal void HandleRemoteSceneLoad(string sceneName, LoadSceneMode mode)
        {
            if (VerifySceneBeforeLoading != null && !VerifySceneBeforeLoading(-1, sceneName, mode)) return;
            var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, mode);
            if (op == null) return;
            ulong localId = m_NetworkManager.LocalClientId;
            OnLoad?.Invoke(localId, sceneName, mode, op);
            op.completed += _ =>
            {
                OnLoadComplete?.Invoke(localId, sceneName, mode);
            };
        }

        public void Dispose()
        {
            m_SynchronizedScenes.Clear();
            OnSceneEvent = null;
            OnLoad = null;
            OnLoadComplete = null;
            OnLoadEventCompleted = null;
            OnUnload = null;
            OnUnloadComplete = null;
            OnUnloadEventCompleted = null;
            OnSynchronize = null;
            OnSynchronizeComplete = null;
        }
    }
}
